using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WpfApp6.Helpers;
using WpfApp6.Models;

namespace WpfApp6.ViewModels
{
    /// <summary>
    /// 主 ViewModel - 管理所有业务逻辑
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged
    {
        // ----- 轴系统 -----
        private AxisData[] _axes;
        private AxisOption _selectedAxisItem;
        private string _targetPosition = "100.000";
        private double _speedPercent = 50;
        private string _currentPositionDisplay = "0.000 mm";
        private string _xPosDisplay = "X: 0.000";
        private string _yPosDisplay = "Y: 0.000";
        private string _zPosDisplay = "Z: 0.000";
        private string _axisXLedColor = "Gray";
        private string _axisYLedColor = "Gray";
        private string _axisZLedColor = "Gray";

        // ----- 视觉系统 -----
        private bool _isContinuousCapture;
        private string _captureBtnText = "🔄 连续采集";
        private string _captureInfoText = "等待拍照...";
        private string _detectResultText = "---";
        private SolidColorBrush _detectResultColor = Brushes.Gray;
        private string _centerXDisplay = "0.000";
        private string _centerYDisplay = "0.000";
        private int _totalDetectCount;
        private int _okCount;
        private int _ngCount;
        private string _visionStatus = "相机未连接";

        // ----- 系统状态 -----
        private DateTime _startTime;
        private string _uptimeDisplay = "00:00:00";
        private string _commStatus = "已连接";
        private string _currentCmd = "空闲";
        private string _runMode = "手动";
        private string _axisStatusText = "静止";
        private string _statusText = "系统就绪";
        private string _statusLedColor = "Gray";
        private string _currentTime;

        // ----- 自动运行 -----
        private bool _isAutoRunning;
        private int _loopCount;
        private string _cycleTimeDisplay = "--- ms";
        private DateTime _lastCycleTime;

        // ----- 日志 -----
        private ObservableCollection<LogEntry> _logEntries = new ObservableCollection<LogEntry>();
        private const int MaxLogCount = 200;

        // ----- 定时器 -----
        private DispatcherTimer _updateTimer;
        private DispatcherTimer _autoTimer;

        // ----- 随机数 -----
        private Random _rand = new Random();

        // ----- 事件回调（View 层注册，用于更新Canvas图像）-----
        public event Action<double, double, bool> OnCaptureUpdated;

        public MainViewModel()
        {
            InitializeAxes();
            InitializeTimers();
            InitializeCommands();

            // 启动日志
            AddLog("[系统] 上位机系统启动完成 (MVVM)");
            AddLog("[运控] 4轴运动控制模块加载成功");
            AddLog("[视觉] 视觉检测模块加载成功");
            AddLog("[系统] 等待操作指令...");
        }

        // ================================================================
        // 初始化
        // ================================================================

        private void InitializeAxes()
        {
            _axes = new AxisData[4];
            string[] names = { "X", "Y", "Z", "R" };
            for (int i = 0; i < 4; i++)
            {
                _axes[i] = new AxisData { Index = i, Name = names[i], Position = 0, Homed = false, Moving = false };
            }

            AxisOptions = new ObservableCollection<AxisOption>
            {
                new AxisOption { Index = 0, DisplayName = "X 轴 (直线)", ShortName = "X" },
                new AxisOption { Index = 1, DisplayName = "Y 轴 (直线)", ShortName = "Y" },
                new AxisOption { Index = 2, DisplayName = "Z 轴 (直线)", ShortName = "Z" },
                new AxisOption { Index = 3, DisplayName = "R 轴 (旋转)", ShortName = "R" }
            };
            _selectedAxisItem = AxisOptions[0];
        }

        private void InitializeTimers()
        {
            _startTime = DateTime.Now;
            _lastCycleTime = DateTime.Now;

            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromMilliseconds(100);
            _updateTimer.Tick += OnUpdateTimerTick;
            _updateTimer.Start();

            _autoTimer = new DispatcherTimer();
            _autoTimer.Interval = TimeSpan.FromMilliseconds(500);
            _autoTimer.Tick += OnAutoTimerTick;

            CurrentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private void InitializeCommands()
        {
            HomeCommand = new RelayCommand(DoHome);
            MoveAbsCommand = new RelayCommand(DoMoveAbs);
            MoveRelCommand = new RelayCommand(DoMoveRel);
            StopCommand = new RelayCommand(DoStop);
            CaptureCommand = new RelayCommand(DoCapture);
            ToggleCaptureCommand = new RelayCommand(DoToggleCapture);
            StopCaptureCommand = new RelayCommand(DoStopCapture);
            StartAutoCommand = new RelayCommand(DoStartAuto);
            StopAutoCommand = new RelayCommand(DoStopAuto);
            ClearLogCommand = new RelayCommand(DoClearLog);
        }

        // ================================================================
        // 属性
        // ================================================================

        // ---- 轴选项 ----
        public ObservableCollection<AxisOption> AxisOptions { get; private set; }

        public AxisOption SelectedAxisItem
        {
            get => _selectedAxisItem;
            set { _selectedAxisItem = value; OnPropertyChanged(); }
        }

        public string TargetPosition
        {
            get => _targetPosition;
            set { _targetPosition = value; OnPropertyChanged(); }
        }

        public double SpeedPercent
        {
            get => _speedPercent;
            set { _speedPercent = value; OnPropertyChanged(); OnPropertyChanged(nameof(SpeedPercentDisplay)); }
        }

        public string SpeedPercentDisplay => $"{_speedPercent:F0}%";

        public string CurrentPositionDisplay
        {
            get => _currentPositionDisplay;
            set { _currentPositionDisplay = value; OnPropertyChanged(); }
        }

        public string XPosDisplay
        {
            get => _xPosDisplay;
            set { _xPosDisplay = value; OnPropertyChanged(); }
        }

        public string YPosDisplay
        {
            get => _yPosDisplay;
            set { _yPosDisplay = value; OnPropertyChanged(); }
        }

        public string ZPosDisplay
        {
            get => _zPosDisplay;
            set { _zPosDisplay = value; OnPropertyChanged(); }
        }

        public string AxisXLedColor
        {
            get => _axisXLedColor;
            set { _axisXLedColor = value; OnPropertyChanged(); }
        }

        public string AxisYLedColor
        {
            get => _axisYLedColor;
            set { _axisYLedColor = value; OnPropertyChanged(); }
        }

        public string AxisZLedColor
        {
            get => _axisZLedColor;
            set { _axisZLedColor = value; OnPropertyChanged(); }
        }

        // ---- 视觉 ----
        public string CaptureBtnText
        {
            get => _captureBtnText;
            set { _captureBtnText = value; OnPropertyChanged(); }
        }

        public string CaptureInfoText
        {
            get => _captureInfoText;
            set { _captureInfoText = value; OnPropertyChanged(); }
        }

        public string DetectResultText
        {
            get => _detectResultText;
            set { _detectResultText = value; OnPropertyChanged(); }
        }

        public SolidColorBrush DetectResultColor
        {
            get => _detectResultColor;
            set { _detectResultColor = value; OnPropertyChanged(); }
        }

        public string CenterXDisplay
        {
            get => _centerXDisplay;
            set { _centerXDisplay = value; OnPropertyChanged(); }
        }

        public string CenterYDisplay
        {
            get => _centerYDisplay;
            set { _centerYDisplay = value; OnPropertyChanged(); }
        }

        public int TotalDetectCount
        {
            get => _totalDetectCount;
            set { _totalDetectCount = value; OnPropertyChanged(); }
        }

        public int OkCount
        {
            get => _okCount;
            set { _okCount = value; OnPropertyChanged(); }
        }

        public int NgCount
        {
            get => _ngCount;
            set { _ngCount = value; OnPropertyChanged(); }
        }

        public string VisionStatus
        {
            get => _visionStatus;
            set { _visionStatus = value; OnPropertyChanged(); }
        }

        // ---- 系统状态 ----
        public string UptimeDisplay
        {
            get => _uptimeDisplay;
            set { _uptimeDisplay = value; OnPropertyChanged(); }
        }

        public string CommStatus
        {
            get => _commStatus;
            set { _commStatus = value; OnPropertyChanged(); }
        }

        public string CurrentCmd
        {
            get => _currentCmd;
            set { _currentCmd = value; OnPropertyChanged(); }
        }

        public string RunMode
        {
            get => _runMode;
            set { _runMode = value; OnPropertyChanged(); }
        }

        public string AxisStatusText
        {
            get => _axisStatusText;
            set { _axisStatusText = value; OnPropertyChanged(); }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(); }
        }

        public string StatusLedColor
        {
            get => _statusLedColor;
            set { _statusLedColor = value; OnPropertyChanged(); }
        }

        public string CurrentTime
        {
            get => _currentTime;
            set { _currentTime = value; OnPropertyChanged(); }
        }

        // ---- 自动运行 ----
        public int LoopCount
        {
            get => _loopCount;
            set { _loopCount = value; OnPropertyChanged(); }
        }

        public string CycleTimeDisplay
        {
            get => _cycleTimeDisplay;
            set { _cycleTimeDisplay = value; OnPropertyChanged(); }
        }

        // ---- 日志 ----
        public ObservableCollection<LogEntry> LogEntries
        {
            get => _logEntries;
            set { _logEntries = value; OnPropertyChanged(); }
        }

        // ================================================================
        // 命令
        // ================================================================

        public ICommand HomeCommand { get; private set; }
        public ICommand MoveAbsCommand { get; private set; }
        public ICommand MoveRelCommand { get; private set; }
        public ICommand StopCommand { get; private set; }
        public ICommand CaptureCommand { get; private set; }
        public ICommand ToggleCaptureCommand { get; private set; }
        public ICommand StopCaptureCommand { get; private set; }
        public ICommand StartAutoCommand { get; private set; }
        public ICommand StopAutoCommand { get; private set; }
        public ICommand ClearLogCommand { get; private set; }

        // ================================================================
        // 定时器逻辑
        // ================================================================

        private void OnUpdateTimerTick(object sender, EventArgs e)
        {
            // 更新时间
            CurrentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var elapsed = DateTime.Now - _startTime;
            UptimeDisplay = $"{elapsed.Hours:D2}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";

            // 更新轴位置
            for (int i = 0; i < 4; i++)
            {
                UpdateAxisMotion(i);
            }
            UpdatePositionDisplay();
            UpdateAxisLedColors();

            // 连续采集
            if (_isContinuousCapture)
            {
                SimulateCapture();
            }
        }

        private void OnAutoTimerTick(object sender, EventArgs e)
        {
            if (!_isAutoRunning) return;

            LoopCount = _loopCount + 1;
            _loopCount = LoopCount;

            // 轮流驱动各个轴
            int idx = _loopCount % 3;
            if (!_axes[idx].Moving && _axes[idx].Homed)
            {
                double target = (_loopCount % 5) * 40;
                _axes[idx].TargetPosition = target;
                _axes[idx].Moving = true;
                TargetPosition = target.ToString("F3");
                CurrentCmd = $"自动步进-{_axes[idx].Name}";
            }

            AddLog($"[自动] 🔄 循环 #{_loopCount} 执行中...");
        }

        // ================================================================
        // 运动控制逻辑
        // ================================================================

        private void UpdateAxisMotion(int idx)
        {
            var axis = _axes[idx];
            if (!axis.Moving) return;

            double target = axis.TargetPosition;
            double current = axis.Position;
            double speed = _speedPercent * 0.5;

            if (Math.Abs(target - current) < 0.1)
            {
                axis.Position = target;
                axis.Moving = false;
                if (!_axes.Any(a => a.Moving))
                {
                    AddLog($"[运控] {axis.Name}轴运动到位: {target:F3} mm");
                    AxisStatusText = "静止";
                }
                return;
            }

            double step = Math.Min(speed * 0.2, Math.Abs(target - current) * 0.3);
            axis.Position += (target > current) ? step : -step;
            AxisStatusText = "运动中";
        }

        private void UpdatePositionDisplay()
        {
            int idx = _selectedAxisItem?.Index ?? 0;
            CurrentPositionDisplay = $"{_axes[idx].Position:F3} mm";
            XPosDisplay = $"X: {_axes[0].Position:F3}";
            YPosDisplay = $"Y: {_axes[1].Position:F3}";
            ZPosDisplay = $"Z: {_axes[2].Position:F3}";
        }

        private void UpdateAxisLedColors()
        {
            AxisXLedColor = GetLedColor(0);
            AxisYLedColor = GetLedColor(1);
            AxisZLedColor = GetLedColor(2);
        }

        private string GetLedColor(int idx)
        {
            if (_axes[idx].Moving) return "LimeGreen";
            if (_axes[idx].Homed) return "Green";
            return "Gray";
        }

        // ---- 命令实现 ----

        private void DoHome(object obj)
        {
            int idx = _selectedAxisItem?.Index ?? 0;
            if (_axes[idx].Moving)
            {
                AddLog($"[运控] ⚠ {_axes[idx].Name}轴正在运动，请先停止");
                return;
            }
            _axes[idx].Position = 0;
            _axes[idx].Homed = true;
            CurrentCmd = "回零";
            AddLog($"[运控] {_axes[idx].Name}轴回零完成 ✓");
        }

        private void DoMoveAbs(object obj)
        {
            int idx = _selectedAxisItem?.Index ?? 0;
            if (!_axes[idx].Homed)
            {
                AddLog($"[运控] ⚠ {_axes[idx].Name}轴未回零，请先回零");
                return;
            }
            if (_axes[idx].Moving)
            {
                AddLog($"[运控] ⚠ {_axes[idx].Name}轴正在运动中");
                return;
            }
            if (!double.TryParse(_targetPosition, out double target))
            {
                AddLog("[运控] ⚠ 请输入有效的位置数值");
                return;
            }
            _axes[idx].TargetPosition = target;
            _axes[idx].Moving = true;
            CurrentCmd = "绝对运动";
            AddLog($"[运控] {_axes[idx].Name}轴开始绝对运动 -> {target:F3} mm");
        }

        private void DoMoveRel(object obj)
        {
            int idx = _selectedAxisItem?.Index ?? 0;
            if (!_axes[idx].Homed)
            {
                AddLog($"[运控] ⚠ {_axes[idx].Name}轴未回零，请先回零");
                return;
            }
            if (_axes[idx].Moving)
            {
                AddLog($"[运控] ⚠ {_axes[idx].Name}轴正在运动中");
                return;
            }
            if (!double.TryParse(_targetPosition, out double delta))
            {
                AddLog("[运控] ⚠ 请输入有效的位置数值");
                return;
            }
            double target = _axes[idx].Position + delta;
            _axes[idx].TargetPosition = target;
            _axes[idx].Moving = true;
            CurrentCmd = "相对运动";
            AddLog($"[运控] {_axes[idx].Name}轴开始相对运动 ({delta:F3:+0.000;-0.000}) -> {target:F3} mm");
        }

        private void DoStop(object obj)
        {
            foreach (var axis in _axes) axis.Moving = false;
            CurrentCmd = "急停";
            AxisStatusText = "急停";
            StatusLedColor = "Red";
            StatusText = "⚠ 紧急停止!";
            AddLog("[运控] ⛔ 紧急停止！所有轴已停止");

            if (_isContinuousCapture)
            {
                _isContinuousCapture = false;
                CaptureBtnText = "🔄 连续采集";
                VisionStatus = "相机已停止";
            }
            if (_isAutoRunning)
            {
                _isAutoRunning = false;
                _autoTimer.Stop();
            }

            // 3秒自动恢复
            Task.Delay(3000).ContinueWith(_ =>
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    StatusLedColor = "Green";
                    StatusText = "系统就绪";
                    CurrentCmd = "空闲";
                    AxisStatusText = "静止";
                });
            });
        }

        // ================================================================
        // 视觉检测逻辑
        // ================================================================

        private void DoCapture(object obj)
        {
            SimulateCapture();
            AddLog("[视觉] 📸 单次拍照完成");
        }

        private void DoToggleCapture(object obj)
        {
            _isContinuousCapture = !_isContinuousCapture;
            if (_isContinuousCapture)
            {
                AddLog("[视觉] 🔄 开始连续采集");
                VisionStatus = "连续采集中...";
                CaptureBtnText = "🔄 连续采集中...";
            }
            else
            {
                AddLog("[视觉] ⏹ 停止连续采集");
                VisionStatus = "相机已停止";
                CaptureBtnText = "🔄 连续采集";
            }
        }

        private void DoStopCapture(object obj)
        {
            if (_isContinuousCapture)
            {
                _isContinuousCapture = false;
                AddLog("[视觉] ⏹ 停止连续采集");
                VisionStatus = "相机已停止";
                CaptureBtnText = "🔄 连续采集";
            }
        }

        private void SimulateCapture()
        {
            double offsetX = (_rand.NextDouble() - 0.5) * 40;
            double offsetY = (_rand.NextDouble() - 0.5) * 40;
            double centerX = 200 + offsetX;
            double centerY = 110 + offsetY;
            bool isOk = _rand.NextDouble() < 0.9;

            TotalDetectCount++;
            if (isOk) OkCount++;
            else NgCount++;

            DetectResultText = isOk ? "✓ OK" : "✗ NG";
            DetectResultColor = isOk ? Brushes.Green : Brushes.Red;
            CenterXDisplay = $"{centerX:F1}";
            CenterYDisplay = $"{centerY:F1}";
            CaptureInfoText = $"采集时间: {DateTime.Now:HH:mm:ss.fff}";

            // 触发 View 层更新Canvas
            OnCaptureUpdated?.Invoke(centerX, centerY, isOk);

            // 自动模式联动
            if (_isAutoRunning)
            {
                if (isOk)
                {
                    AddLog($"[视觉] ✅ 检测OK - 中心({centerX:F1}, {centerY:F1})");
                    int axisIdx = _selectedAxisItem?.Index ?? 0;
                    if (!_axes[axisIdx].Moving)
                    {
                        double nextPos = _axes[axisIdx].Position + 10;
                        if (nextPos < 200)
                        {
                            _axes[axisIdx].TargetPosition = nextPos;
                            _axes[axisIdx].Moving = true;
                        }
                    }
                }
                else
                {
                    AddLog($"[视觉] ❌ 检测NG - 中心({centerX:F1}, {centerY:F1})");
                }

                var now = DateTime.Now;
                var cycle = now - _lastCycleTime;
                _lastCycleTime = now;
                CycleTimeDisplay = $"{(int)cycle.TotalMilliseconds} ms";
            }
        }

        // ================================================================
        // 自动运行逻辑
        // ================================================================

        private void DoStartAuto(object obj)
        {
            if (_isAutoRunning) return;

            _isAutoRunning = true;
            _loopCount = 0;
            LoopCount = 0;
            StatusLedColor = "Green";
            StatusText = "▶ 自动运行中";
            RunMode = "自动";

            foreach (var axis in _axes)
            {
                axis.Position = 0;
                axis.Homed = true;
            }
            AddLog("[自动] ▶ 启动自动运行流程");
            AddLog("[自动] 所有轴已回零");

            _isContinuousCapture = true;
            VisionStatus = "自动检测中...";
            CaptureBtnText = "🔄 自动模式";

            _autoTimer.Start();
            _lastCycleTime = DateTime.Now;
            AddLog("[自动] 自动运行已启动");
        }

        private void DoStopAuto(object obj)
        {
            if (!_isAutoRunning) return;

            _isAutoRunning = false;
            _autoTimer.Stop();
            _isContinuousCapture = false;
            VisionStatus = "相机已停止";
            CaptureBtnText = "🔄 连续采集";
            StatusLedColor = "Gray";
            StatusText = "系统就绪";
            RunMode = "手动";
            CurrentCmd = "空闲";

            AddLog($"[自动] ⏹ 自动运行停止，共完成 {_loopCount} 个循环");
        }

        // ================================================================
        // 日志系统
        // ================================================================

        private void AddLog(string message)
        {
            var entry = new LogEntry
            {
                Timestamp = DateTime.Now.ToString("HH:mm:ss.fff"),
                Message = message
            };

            _logEntries.Add(entry);
            if (_logEntries.Count > MaxLogCount)
            {
                _logEntries.RemoveAt(0);
            }

            // 通知 UI 更新进度条宽度（日志量占200条的比例）
            double ratio = Math.Min(1.0, (double)_logEntries.Count / MaxLogCount);
            OnLogProgressUpdated?.Invoke(ratio);
        }

        /// <summary>
        /// 日志进度更新事件（View层绑定进度条宽度）
        /// </summary>
        public event Action<double> OnLogProgressUpdated;

        private void DoClearLog(object obj)
        {
            _logEntries.Clear();
            AddLog("[系统] 日志已清空");
        }

        // ================================================================
        // 清理
        // ================================================================

        public void Shutdown()
        {
            _updateTimer?.Stop();
            _autoTimer?.Stop();
            AddLog("[系统] 上位机关闭");
        }

        // ================================================================
        // INotifyPropertyChanged
        // ================================================================

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
