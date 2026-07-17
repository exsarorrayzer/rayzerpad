using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RayzerPad.Models
{
    public class TabInfo : INotifyPropertyChanged
    {
        private string _filePath = string.Empty;
        private string _displayTitle = "Untitled";
        private bool _isModified;
        private string _content = string.Empty;
        private int _caretIndex;
        private int _selectionStart;
        private int _selectionLength;
        private double _scrollTop;
        private double _scrollLeft;
        private bool _isSelected;

        public int Id { get; set; }

        public string FilePath
        {
            get => _filePath;
            set
            {
                _filePath = value;
                DisplayTitle = string.IsNullOrEmpty(value) ? "Untitled" : System.IO.Path.GetFileName(value);
                OnPropertyChanged();
            }
        }

        public string DisplayTitle
        {
            get => _isModified ? $"● {_displayTitle}" : _displayTitle;
            set { _displayTitle = value; OnPropertyChanged(); }
        }

        public string RawTitle => _displayTitle;

        public bool IsModified
        {
            get => _isModified;
            set { _isModified = value; OnPropertyChanged(); OnPropertyChanged(nameof(DisplayTitle)); }
        }

        public string Content
        {
            get => _content;
            set => _content = value;
        }

        public int CaretIndex
        {
            get => _caretIndex;
            set => _caretIndex = value;
        }

        public int SelectionStart
        {
            get => _selectionStart;
            set => _selectionStart = value;
        }

        public int SelectionLength
        {
            get => _selectionLength;
            set => _selectionLength = value;
        }

        public double ScrollTop
        {
            get => _scrollTop;
            set => _scrollTop = value;
        }

        public double ScrollLeft
        {
            get => _scrollLeft;
            set => _scrollLeft = value;
        }

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
