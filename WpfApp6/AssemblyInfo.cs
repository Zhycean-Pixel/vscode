using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WpfApp6
{
    // ====================================================================
    // Model 层 —— 数据模型，不包含任何UI逻辑
    // ====================================================================

    /// <summary>
    /// 日志条目模型
    /// </summary>
    public class LogEntry
    {
        public string Timestamp { get; set; }
        public string Message { get; set; }
        public string FullText => $"[{Timestamp}] {Message}";
    }

    /// <summary>
    /// 轴选项模型（用于ComboBox绑定）
    /// </summary>
    public class AxisOption
    {
        public int Index { get; set; }
        public string DisplayName { get; set; }
        public string ShortName { get; set; }
    }

    /// <summary>
    /// 轴数据模型 —— 实现 INotifyPropertyChanged，可被UI绑定
    /// </summary>
    public class AxisData : INotifyPropertyChanged
    {
        private double _position;
        private bool _homed;
        private bool _moving;
        private double _targetPosition;

        public int Index { get; set; }
        public string Name { get; set; }

        public double Position
        {
            get => _position;
            set { _position = value; OnPropertyChanged(); }
        }
        public bool Homed
        {
            get => _homed;
            set { _homed = value; OnPropertyChanged(); }
        }
        public bool Moving
        {
            get => _moving;
            set { _moving = value; OnPropertyChanged(); }
        }
        public double TargetPosition
        {
            get => _targetPosition;
            set { _targetPosition = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

