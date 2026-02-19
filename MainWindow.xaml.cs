using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace YasarPad
{
    public partial class MainWindow : Window
    {
        private readonly YasarDocument _doc = new();
        public string? CurrentPath { get => _doc.Path; }
        private FileSystemWatcher? _watcher;
        private DateTime _suppressWatcherUntil = DateTime.MinValue;
        private DateTime _lastLoadedWriteTimeUtc = DateTime.MinValue;

        // Custom commands for zoom
        public static readonly RoutedUICommand ZoomInCommand = new("ZoomIn", nameof(ZoomInCommand), typeof(MainWindow));
        public static readonly RoutedUICommand ZoomOutCommand = new("ZoomOut", nameof(ZoomOutCommand), typeof(MainWindow));
        public static readonly RoutedUICommand ZoomResetCommand = new("ZoomReset", nameof(ZoomResetCommand), typeof(MainWindow));

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _doc;
            UpdateTitle();
            // Command bindings for common shortcuts
            CommandBindings.Add(new CommandBinding(ApplicationCommands.New, (s, e) => New_Click(s, new RoutedEventArgs())));
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Open, (s, e) => Open_Click(s, new RoutedEventArgs())));
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, (s, e) => Save_Click(s, new RoutedEventArgs())));
            CommandBindings.Add(new CommandBinding(ApplicationCommands.SaveAs, (s, e) => SaveAs_Click(s, new RoutedEventArgs())));
            InputBindings.Add(new KeyBinding(ApplicationCommands.SaveAs, new KeyGesture(Key.S, ModifierKeys.Control | ModifierKeys.Shift)));
            // Zoom shortcuts + command bindings
            CommandBindings.Add(new CommandBinding(ZoomInCommand, (s, e) => ZoomIn_Click(s, new RoutedEventArgs())));
            CommandBindings.Add(new CommandBinding(ZoomOutCommand, (s, e) => ZoomOut_Click(s, new RoutedEventArgs())));
            CommandBindings.Add(new CommandBinding(ZoomResetCommand, (s, e) => ZoomReset_Click(s, new RoutedEventArgs())));
            InputBindings.Add(new KeyBinding(ZoomInCommand, new KeyGesture(Key.OemPlus, ModifierKeys.Control)));
            InputBindings.Add(new KeyBinding(ZoomOutCommand, new KeyGesture(Key.OemMinus, ModifierKeys.Control)));
            InputBindings.Add(new KeyBinding(ZoomResetCommand, new KeyGesture(Key.D0, ModifierKeys.Control)));
            UpdateCaretStatus();

            // Default theme menu checks
            UpdateThemeChecks(((App)Application.Current).CurrentTheme);
            WordWrapMenuItem.IsChecked = Editor.TextWrapping == System.Windows.TextWrapping.Wrap;

            // Sync toolbar theme selector
            var currentTheme = ((App)Application.Current).CurrentTheme;
            if (ThemeSelector != null)
            {
                ThemeSelector.SelectedIndex = currentTheme switch
                {
                    App.Theme.Light => 0,
                    App.Theme.Dark => 1,
                    App.Theme.Sakura => 2,
                    _ => 0
                };
            }

            // Apply persisted settings
            var settings = ((App)Application.Current).Settings;
            Editor.FontSize = settings.FontSize <= 0 ? 14 : settings.FontSize;
            Editor.TextWrapping = settings.WordWrap ? System.Windows.TextWrapping.Wrap : System.Windows.TextWrapping.NoWrap;
            WordWrapMenuItem.IsChecked = settings.WordWrap;
            TryApplyWindowPlacement(settings);
            RebuildRecentFilesMenu(settings.RecentFiles);
        }

        private void UpdateTitle()
        {
            var star = _doc.IsDirty ? "*" : "";
            Title = $"{(_doc.Path is null ? "Untitled.yasar" : System.IO.Path.GetFileName(_doc.Path))}{star} - YasarPad";
        }

        public void LoadDocument(string path)
        {
            try
            {
                var text = File.ReadAllText(path);
                _doc.Load(path, text);
                Editor.Text = text;
                StatusText.Text = $"Opened {path}";
                UpdateTitle();
                UpdateCaretStatus();

                // Track external changes
                _lastLoadedWriteTimeUtc = File.GetLastWriteTimeUtc(path);
                SetupWatcher(path);
                // Update recent
                var settings = ((App)Application.Current).Settings;
                settings.TouchRecent(path);
                RebuildRecentFilesMenu(settings.RecentFiles);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Failed to open file:\n{ex.Message}", "Open Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool PromptSaveIfDirty()
        {
            if (!_doc.IsDirty) return true;
            var result = MessageBox.Show(this,
                "You have unsaved changes. Save now?",
                "Unsaved changes",
                MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Cancel) return false;
            if (result == MessageBoxResult.Yes) return SaveCore(promptForPath: _doc.Path is null);
            return true;
        }

        private bool SaveCore(bool promptForPath)
        {
            string? path = _doc.Path;

            if (promptForPath || string.IsNullOrWhiteSpace(path))
            {
                var sfd = new SaveFileDialog
                {
                    Filter = "Yasar files (*.yasar)|*.yasar|All files (*.*)|*.*",
                    DefaultExt = ".yasar",
                    AddExtension = true,
                    OverwritePrompt = true,
                    FileName = _doc.Path is null ? "Untitled.yasar" : System.IO.Path.GetFileName(_doc.Path)
                };
                if (sfd.ShowDialog(this) != true) return false;
                path = sfd.FileName;
            }

            try
            {
                File.WriteAllText(path!, Editor.Text);
                _doc.MarkSaved(path!);
                StatusText.Text = $"Saved {path}";
                UpdateTitle();
                UpdateCaretStatus();
                _suppressWatcherUntil = DateTime.UtcNow.AddSeconds(1);
                _lastLoadedWriteTimeUtc = File.GetLastWriteTimeUtc(path!);
                var settings = ((App)Application.Current).Settings;
                settings.TouchRecent(path!);
                RebuildRecentFilesMenu(settings.RecentFiles);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Failed to save file:\n{ex.Message}", "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void New_Click(object sender, RoutedEventArgs e)
        {
            if (!PromptSaveIfDirty()) return;
            _doc.Reset();
            Editor.Clear();
            StatusText.Text = "New document";
            UpdateTitle();
            UpdateCaretStatus();
        }

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            if (!PromptSaveIfDirty()) return;

            var ofd = new OpenFileDialog
            {
                Filter = "Yasar files (*.yasar)|*.yasar|All files (*.*)|*.*",
                Multiselect = false
            };
            if (ofd.ShowDialog(this) == true)
            {
                LoadDocument(ofd.FileName);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e) => SaveCore(promptForPath: _doc.Path is null);

        private void SaveAs_Click(object sender, RoutedEventArgs e) => SaveCore(promptForPath: true);

        private void Exit_Click(object sender, RoutedEventArgs e) => Close();

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(this,
            "YasarPad\nCrafted by Yasar — for thinkers who type faster than they talk.\nBuilt different.","About YasarPad",
            MessageBoxButton.OK,MessageBoxImage.Information);
        }

        private void Editor_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            // Mark dirty when text changes compared to last saved content
            _doc.UpdateContent(Editor.Text);
            UpdateTitle();
            UpdateCaretStatus();
        }

        private void Editor_SelectionChanged(object sender, RoutedEventArgs e)
        {
            UpdateCaretStatus();
        }

        private void UpdateCaretStatus()
        {
            if (CaretStatus == null || Editor == null) return;
            int caret = Editor.CaretIndex;
            int line = Editor.GetLineIndexFromCharacterIndex(caret);
            int lineStart = Editor.GetCharacterIndexFromLineIndex(line);
            int col = caret - lineStart;
            int chars = Editor.Text?.Length ?? 0;
            CaretStatus.Text = $"Ln {line + 1}, Col {col + 1} | Chars {chars} | {Editor.FontSize:0}pt";
        }

        private void WordWrapMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Editor.TextWrapping = WordWrapMenuItem.IsChecked ? System.Windows.TextWrapping.Wrap : System.Windows.TextWrapping.NoWrap;
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e) => SetZoom(Editor.FontSize + 1);
        private void ZoomOut_Click(object sender, RoutedEventArgs e) => SetZoom(Editor.FontSize - 1);
        private void ZoomReset_Click(object sender, RoutedEventArgs e) => SetZoom(14);

        private void SetZoom(double size)
        {
            if (size < 10) size = 10;
            if (size > 28) size = 28;
            Editor.FontSize = size;
            UpdateCaretStatus();
        }

        private void AccentColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not System.Windows.Controls.MenuItem mi) return;
            var tag = mi.Tag as string;
            if (string.IsNullOrWhiteSpace(tag)) return;
            try
            {
                var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(tag)!;
                ((App)Application.Current).SetAccent(color);

                // Persist accent choice
                ((App)Application.Current).Settings.Accent = tag;

                // Uncheck siblings (visual feedback)
                if (mi.Parent is System.Windows.Controls.MenuItem parent)
                {
                    foreach (var item in parent.Items)
                    {
                        if (item is System.Windows.Controls.MenuItem m) m.IsChecked = false;
                    }
                }
                mi.IsChecked = true;
            }
            catch { /* ignore invalid colors */ }
        }

        private void OpenContainingFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_doc.Path != null && File.Exists(_doc.Path))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"/select,\"{_doc.Path}\"",
                        UseShellExecute = true
                    });
                }
                else if (_doc.Path != null && Directory.Exists(System.IO.Path.GetDirectoryName(_doc.Path)!))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = System.IO.Path.GetDirectoryName(_doc.Path)!,
                        UseShellExecute = true
                    });
                }
                else
                {
                    MessageBox.Show(this, "No file to locate yet.", "Open Containing Folder", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Failed to open folder:\n{ex.Message}", "Open Containing Folder", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ThemeSelector_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (ThemeSelector?.SelectedItem is System.Windows.Controls.ComboBoxItem item)
            {
                var value = item.Content as string;
                if (string.Equals(value, "Light", StringComparison.OrdinalIgnoreCase)) SetTheme(App.Theme.Light);
                else if (string.Equals(value, "Dark", StringComparison.OrdinalIgnoreCase)) SetTheme(App.Theme.Dark);
                else if (string.Equals(value, "Sakura", StringComparison.OrdinalIgnoreCase)) SetTheme(App.Theme.Sakura);
            }
        }

        private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!PromptSaveIfDirty()) { e.Cancel = true; return; }
            PersistSettings();
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
            if (files.Length > 0)
            {
                if (!PromptSaveIfDirty()) return;
                LoadDocument(files[0]);
            }
        }

        private void LightThemeMenuItem_Click(object sender, RoutedEventArgs e) => SetTheme(App.Theme.Light);

        private void DarkThemeMenuItem_Click(object sender, RoutedEventArgs e) => SetTheme(App.Theme.Dark);

        private void SakuraThemeMenuItem_Click(object sender, RoutedEventArgs e) => SetTheme(App.Theme.Sakura);

        private void SetTheme(App.Theme theme)
        {
            ((App)Application.Current).ApplyTheme(theme);
            ((App)Application.Current).Settings.Theme = theme.ToString();
            UpdateThemeChecks(theme);
        }

        private void UpdateThemeChecks(App.Theme theme)
        {
            if (LightThemeMenuItem != null) LightThemeMenuItem.IsChecked = theme == App.Theme.Light;
            if (DarkThemeMenuItem != null) DarkThemeMenuItem.IsChecked = theme == App.Theme.Dark;
            if (SakuraThemeMenuItem != null) SakuraThemeMenuItem.IsChecked = theme == App.Theme.Sakura;
            if (ThemeSelector != null)
            {
                ThemeSelector.SelectedIndex = theme switch
                {
                    App.Theme.Light => 0,
                    App.Theme.Dark => 1,
                    App.Theme.Sakura => 2,
                    _ => 0
                };
            }
        }

        private void SetupWatcher(string path)
        {
            try
            {
                _watcher?.Dispose();
                _watcher = new FileSystemWatcher(System.IO.Path.GetDirectoryName(path)!, System.IO.Path.GetFileName(path))
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                    EnableRaisingEvents = true,
                    IncludeSubdirectories = false
                };
                _watcher.Changed += Watcher_Changed;
                _watcher.Renamed += Watcher_Renamed;
                _watcher.Deleted += Watcher_Deleted;
            }
            catch { }
        }

        private void Watcher_Deleted(object sender, FileSystemEventArgs e)
        {
            Dispatcher.Invoke(() => { StatusText.Text = "File deleted on disk"; });
        }

        private void Watcher_Renamed(object sender, RenamedEventArgs e)
        {
            Dispatcher.Invoke(() => { StatusText.Text = "File renamed on disk"; });
        }

        private void Watcher_Changed(object sender, FileSystemEventArgs e)
        {
            if (DateTime.UtcNow < _suppressWatcherUntil) return;
            try
            {
                var onDisk = File.GetLastWriteTimeUtc(e.FullPath);
                if (onDisk == _lastLoadedWriteTimeUtc) return;
            }
            catch { return; }

            Dispatcher.Invoke(() =>
            {
                if (_doc.IsDirty)
                {
                    StatusText.Text = "File changed on disk (unsaved changes present)";
                    return;
                }
                var res = MessageBox.Show(this, "The file was modified on disk. Reload?", "File Changed", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes && _doc.Path != null)
                {
                    LoadDocument(_doc.Path);
                }
            });
        }

        private void PersistSettings()
        {
            var app = (App)Application.Current;
            var s = app.Settings;
            s.WordWrap = Editor.TextWrapping == System.Windows.TextWrapping.Wrap;
            s.FontSize = Editor.FontSize;
            s.IsMaximized = WindowState == WindowState.Maximized;
            if (!s.IsMaximized)
            {
                s.WindowWidth = Width;
                s.WindowHeight = Height;
                s.WindowLeft = Left;
                s.WindowTop = Top;
            }
            s.Save();
        }

        private void TryApplyWindowPlacement(Settings s)
        {
            try
            {
                if (s.WindowWidth.HasValue) Width = s.WindowWidth.Value;
                if (s.WindowHeight.HasValue) Height = s.WindowHeight.Value;
                if (s.WindowLeft.HasValue) Left = s.WindowLeft.Value;
                if (s.WindowTop.HasValue) Top = s.WindowTop.Value;
                if (s.IsMaximized) WindowState = WindowState.Maximized;
            }
            catch { }
        }

        private void RebuildRecentFilesMenu(IReadOnlyList<string> recent)
        {
            RecentFilesMenu.Items.Clear();
            if (recent.Count == 0)
            {
                var empty = new System.Windows.Controls.MenuItem { Header = "(None)", IsEnabled = false };
                RecentFilesMenu.Items.Add(empty);
                return;
            }
            foreach (var file in recent)
            {
                var mi = new System.Windows.Controls.MenuItem { Header = file, Tag = file };
                mi.Click += (s, e) =>
                {
                    if (!PromptSaveIfDirty()) return;
                    if (File.Exists(file)) LoadDocument(file);
                    else MessageBox.Show(this, "File not found:\n" + file, "Open Recent", MessageBoxButton.OK, MessageBoxImage.Warning);
                };
                RecentFilesMenu.Items.Add(mi);
            }
        }
    }
}
