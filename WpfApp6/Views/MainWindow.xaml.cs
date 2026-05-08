using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using WpfApp6.ViewModels;

namespace WpfApp6.Views
{
    /// <summary>
    /// MainWindow - 只负责界面交互，业务逻辑全部委托给 ViewModel
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainViewModel _vm;

        public MainWindow()
        {
            InitializeComponent();

            _vm = DataContext as MainViewModel;
            if (_vm != null)
            {
                // 订阅 ViewModel 的事件：更新Canvas图像
                _vm.OnCaptureUpdated += OnCaptureUpdated;

                // 订阅日志进度事件：更新进度条宽度
                _vm.OnLogProgressUpdated += OnLogProgressUpdated;
            }
        }

        /// <summary>
        /// ViewModel 通知更新视觉Canvas
        /// </summary>
        private void OnCaptureUpdated(double centerX, double centerY, bool isOk)
        {
            Dispatcher.Invoke(() =>
            {
                Canvas.SetLeft(DetectRect, centerX - 40);
                Canvas.SetTop(DetectRect, centerY - 40);
                Canvas.SetLeft(DetectCenter, centerX - 4);
                Canvas.SetTop(DetectCenter, centerY - 4);
                VisionOverlayText.Text = "";

                DetectRect.Stroke = isOk ? Brushes.LimeGreen : Brushes.Red;
            });
        }

        /// <summary>
        /// ViewModel 通知更新日志进度条
        /// </summary>
        private void OnLogProgressUpdated(double ratio)
        {
            Dispatcher.Invoke(() =>
            {
                double totalWidth = LogProgressBar.Parent is FrameworkElement parent ? parent.ActualWidth : 200;
                LogProgressBar.Width = totalWidth * ratio;
            });
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            _vm?.Shutdown();
            base.OnClosing(e);
        }
    }
}
