using System;
using System.Windows;
using MahjongRecorder.ViewModels;

namespace MahjongRecorder.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            
            // 订阅烟花事件
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.ZhangHaoWon += OnZhangHaoWon;
            }
        }
        
        private void OnZhangHaoWon()
        {
            // 播放系统提示音增加效果
            System.Media.SystemSounds.Exclamation.Play();
            
            // 显示烟花控件并开始播放动画
            FireworksControl.Visibility = Visibility.Visible;
            FireworksControl.StartFireworks();
            
            // 5秒后隐藏烟花控件 - 延长庆祝时间
            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = System.TimeSpan.FromSeconds(5)
            };
            
            timer.Tick += (sender, e) =>
            {
                FireworksControl.ClearFireworks();
                FireworksControl.Visibility = Visibility.Collapsed;
                timer.Stop();
            };
            
            timer.Start();
        }
        
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            
            // 确保DataContext已经设置后再订阅事件
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.ZhangHaoWon += OnZhangHaoWon;
            }
        }
    }
}
