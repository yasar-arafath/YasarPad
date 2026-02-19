using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace YasarPad
{
    public class YasarDocument : INotifyPropertyChanged
    {
        private string? _path;
        private string _content = "";
        private bool _isDirty;

        public string? Path
        {
            get => _path;
            private set { if (value != _path) { _path = value; OnPropertyChanged(); } }
        }

        public string Content
        {
            get => _content;
            private set { if (value != _content) { _content = value; OnPropertyChanged(); } }
        }

        public bool IsDirty
        {
            get => _isDirty;
            private set { if (value != _isDirty) { _isDirty = value; OnPropertyChanged(); } }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public void Load(string path, string content)
        {
            Path = path;
            Content = content;
            IsDirty = false;
        }

        public void MarkSaved(string path)
        {
            Path = path;
            IsDirty = false;
        }

        public void Reset()
        {
            Path = null;
            Content = "";
            IsDirty = false;
        }

        public void Touch() => IsDirty = true;

        // Called by the editor when text changes
        public void UpdateContent(string newContent)
        {
            if (newContent != Content)
            {
                Content = newContent;
                IsDirty = true;
            }
        }
    }
}
