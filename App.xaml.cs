using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace YasarPad
{
    public partial class App : Application
    {
        public enum Theme { Light, Dark, Sakura }
        public Theme CurrentTheme { get; private set; } = Theme.Light;
        public Settings Settings { get; private set; } = new Settings();

        public void ApplyTheme(Theme theme)
        {
            Uri src = theme switch
            {
                Theme.Dark => new Uri("Themes/Dark.xaml", UriKind.Relative),
                Theme.Sakura => new Uri("Themes/Sakura.xaml", UriKind.Relative),
                _ => new Uri("Themes/Light.xaml", UriKind.Relative)
            };

            var dict = new ResourceDictionary { Source = src };

            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(dict);
            CurrentTheme = theme;
        }

        public void SetAccent(System.Windows.Media.Color color)
        {
            Resources["App.AccentBrush"] = new System.Windows.Media.SolidColorBrush(color);
        }

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // Load settings and apply theme + accent early
            Settings = Settings.Load();
            ApplyTheme(ParseTheme(Settings.Theme));
            try
            {
                var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(Settings.Accent)!;
                SetAccent(color);
            }
            catch { }

            var main = new MainWindow();
            MainWindow = main;

            // If launched by double-clicking a .yasar file or via shell "open"
            string? argPath = e.Args?.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(argPath) && File.Exists(argPath))
            {
                main.LoadDocument(argPath);
            }

            main.Show();
        }

        private static Theme ParseTheme(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return Theme.Light;
            if (s.Equals("dark", StringComparison.OrdinalIgnoreCase)) return Theme.Dark;
            if (s.Equals("sakura", StringComparison.OrdinalIgnoreCase)) return Theme.Sakura;
            return Theme.Light;
        }
    }
}
