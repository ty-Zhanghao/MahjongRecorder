using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace MahjongRecorder.Views
{
    public partial class FireworksControl : UserControl
    {
        private readonly Random _random = new Random();
        private readonly List<Ellipse> _activeParticles = new List<Ellipse>();
        private readonly List<Storyboard> _activeAnimations = new List<Storyboard>();

        public FireworksControl()
        {
            InitializeComponent();
            
            // 性能优化设置
            this.UseLayoutRounding = true;
            this.SnapsToDevicePixels = true;
            
            // 启用硬件加速
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
        }

        public void StartFireworks()
        {
            // 清除之前的烟花
            ClearFireworks();
            
            // 设置半透明黑色背景突出烟花效果
            FireworksCanvas.Background = new SolidColorBrush(Color.FromArgb(80, 0, 0, 0));
            
            // 启用GPU加速
            RenderOptions.SetBitmapScalingMode(FireworksCanvas, BitmapScalingMode.HighQuality);
            RenderOptions.SetCachingHint(FireworksCanvas, CachingHint.Cache);
            
            // 开始播放烟花动画 - 优化频率
            var timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(150) // 适中的频率避免卡顿
            };
            
            int explosionCount = 0;
            
            timer.Tick += (sender, e) =>
            {
                // 减少同时创建的烟花数量避免卡顿
                for (int i = 0; i < 2; i++)
                {
                    CreateFireworkExplosion();
                }
                
                explosionCount++;
                if (explosionCount > 25) // 适当减少总数
                {
                    timer.Stop();
                }
            };
            
            timer.Start();
        }

        private void CreateFireworkExplosion()
        {
            // 随机爆炸中心位置
            double centerX = _random.NextDouble() * FireworksCanvas.ActualWidth;
            double centerY = _random.NextDouble() * FireworksCanvas.ActualHeight;
            
            // 随机颜色
            Color[] colors = { Colors.Red, Colors.Blue, Colors.Green, Colors.Yellow, Colors.Purple, Colors.Orange, Colors.Pink, Colors.Cyan, Colors.Gold, Colors.Lime };
            Color explosionColor = colors[_random.Next(colors.Length)];
            
            // 优化粒子数量，减少卡顿
            int particleCount = _random.Next(8, 15); // 减少粒子数量提升性能
            
            for (int i = 0; i < particleCount; i++)
            {
                CreateParticle(centerX, centerY, explosionColor, i * 8); // 减少延迟间隔
            }
        }

        private void CreateParticle(double centerX, double centerY, Color color, double delay)
        {
            // 创建优化的粒子
            var particle = new Ellipse
            {
                Width = _random.Next(6, 12), // 稍微减小尺寸提升性能
                Height = _random.Next(6, 12),
                Fill = new SolidColorBrush(color),
                Opacity = 1.0,
                // 简化特效，减少GPU负载
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = color,
                    BlurRadius = 6, // 减少模糊半径
                    ShadowDepth = 0,
                    Opacity = 0.6
                },
                // 启用缓存提升性能
                CacheMode = new BitmapCache()
            };
            
            // 设置初始位置在爆炸中心
            Canvas.SetLeft(particle, centerX);
            Canvas.SetTop(particle, centerY);
            
            FireworksCanvas.Children.Add(particle);
            _activeParticles.Add(particle);
            
            // 随机爆炸方向和距离
            double angle = _random.NextDouble() * 2 * Math.PI;
            double distance = _random.Next(60, 120); // 适中的爆炸范围
            double endX = centerX + Math.Cos(angle) * distance;
            double endY = centerY + Math.Sin(angle) * distance;
            
            // 创建优化的动画
            var storyboard = new Storyboard();
            storyboard.BeginTime = TimeSpan.FromMilliseconds(delay);
            
            // 透明度动画 - 优化时长
            var opacityAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromSeconds(2.5), // 稍微缩短时间
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(opacityAnimation, particle);
            Storyboard.SetTargetProperty(opacityAnimation, new PropertyPath(Ellipse.OpacityProperty));
            
            // 简化缩放动画
            var scaleAnimation = new DoubleAnimation
            {
                From = 0.3,
                To = 1.8, // 适中的缩放
                Duration = TimeSpan.FromSeconds(2.5),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(scaleAnimation, particle);
            Storyboard.SetTargetProperty(scaleAnimation, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
            
            var scaleYAnimation = new DoubleAnimation
            {
                From = 0.3,
                To = 1.8,
                Duration = TimeSpan.FromSeconds(2.5),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(scaleYAnimation, particle);
            Storyboard.SetTargetProperty(scaleYAnimation, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));
            
            // 移动动画 - 优化物理效果
            var moveXAnimation = new DoubleAnimation
            {
                From = centerX,
                To = endX,
                Duration = TimeSpan.FromSeconds(2.5),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(moveXAnimation, particle);
            Storyboard.SetTargetProperty(moveXAnimation, new PropertyPath(Canvas.LeftProperty));
            
            var moveYAnimation = new DoubleAnimation
            {
                From = centerY,
                To = endY + 30, // 减少重力效果
                Duration = TimeSpan.FromSeconds(2.5),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(moveYAnimation, particle);
            Storyboard.SetTargetProperty(moveYAnimation, new PropertyPath(Canvas.TopProperty));
            
            // 简化旋转动画
            var rotateAnimation = new DoubleAnimation
            {
                From = 0,
                To = 360, // 减少到一圈
                Duration = TimeSpan.FromSeconds(2.5)
                // 不使用缓动函数，保持线性动画
            };
            Storyboard.SetTarget(rotateAnimation, particle);
            Storyboard.SetTargetProperty(rotateAnimation, new PropertyPath("(UIElement.RenderTransform).(RotateTransform.Angle)"));
            
            // 添加变换组合
            var transformGroup = new TransformGroup();
            transformGroup.Children.Add(new ScaleTransform());
            transformGroup.Children.Add(new RotateTransform());
            particle.RenderTransform = transformGroup;
            
            // 添加动画到故事板
            storyboard.Children.Add(opacityAnimation);
            storyboard.Children.Add(scaleAnimation);
            storyboard.Children.Add(scaleYAnimation);
            storyboard.Children.Add(moveXAnimation);
            storyboard.Children.Add(moveYAnimation);
            storyboard.Children.Add(rotateAnimation);
            
            // 动画完成后清理
            storyboard.Completed += (sender, e) =>
            {
                FireworksCanvas.Children.Remove(particle);
                _activeParticles.Remove(particle);
                _activeAnimations.Remove(storyboard);
            };
            
            _activeAnimations.Add(storyboard);
            
            // 限制同时存在的粒子数量，避免性能问题
            if (_activeParticles.Count < 80)
            {
                storyboard.Begin();
            }
            else
            {
                // 如果粒子太多，直接清理
                FireworksCanvas.Children.Remove(particle);
                _activeParticles.Remove(particle);
            }
        }

        private void CreateFirework()
        {
            // 随机位置
            double x = _random.NextDouble() * FireworksCanvas.ActualWidth;
            double y = _random.NextDouble() * FireworksCanvas.ActualHeight;
            
            // 随机颜色
            Color[] colors = { Colors.Red, Colors.Blue, Colors.Green, Colors.Yellow, Colors.Purple, Colors.Orange, Colors.Pink, Colors.Cyan };
            Color randomColor = colors[_random.Next(colors.Length)];
            
            // 创建烟花粒子
            var particle = new Ellipse
            {
                Width = _random.Next(3, 8),
                Height = _random.Next(3, 8),
                Fill = new SolidColorBrush(randomColor),
                Opacity = 1.0
            };
            
            // 设置初始位置
            Canvas.SetLeft(particle, x);
            Canvas.SetTop(particle, y);
            
            FireworksCanvas.Children.Add(particle);
            _activeParticles.Add(particle);
            
            // 创建动画
            var storyboard = new Storyboard();
            
            // 透明度动画
            var opacityAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromSeconds(2)
            };
            Storyboard.SetTarget(opacityAnimation, particle);
            Storyboard.SetTargetProperty(opacityAnimation, new PropertyPath(Ellipse.OpacityProperty));
            
            // 缩放动画
            var scaleAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 3.0,
                Duration = TimeSpan.FromSeconds(2)
            };
            Storyboard.SetTarget(scaleAnimation, particle);
            Storyboard.SetTargetProperty(scaleAnimation, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
            
            var scaleYAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 3.0,
                Duration = TimeSpan.FromSeconds(2)
            };
            Storyboard.SetTarget(scaleYAnimation, particle);
            Storyboard.SetTargetProperty(scaleYAnimation, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));
            
            // 移动动画
            var moveXAnimation = new DoubleAnimation
            {
                From = x,
                To = x + (_random.NextDouble() - 0.5) * 100,
                Duration = TimeSpan.FromSeconds(2)
            };
            Storyboard.SetTarget(moveXAnimation, particle);
            Storyboard.SetTargetProperty(moveXAnimation, new PropertyPath(Canvas.LeftProperty));
            
            var moveYAnimation = new DoubleAnimation
            {
                From = y,
                To = y + (_random.NextDouble() - 0.5) * 100,
                Duration = TimeSpan.FromSeconds(2)
            };
            Storyboard.SetTarget(moveYAnimation, particle);
            Storyboard.SetTargetProperty(moveYAnimation, new PropertyPath(Canvas.TopProperty));
            
            // 添加变换
            particle.RenderTransform = new ScaleTransform();
            
            // 添加动画到故事板
            storyboard.Children.Add(opacityAnimation);
            storyboard.Children.Add(scaleAnimation);
            storyboard.Children.Add(scaleYAnimation);
            storyboard.Children.Add(moveXAnimation);
            storyboard.Children.Add(moveYAnimation);
            
            // 动画完成后清理
            storyboard.Completed += (sender, e) =>
            {
                FireworksCanvas.Children.Remove(particle);
                _activeParticles.Remove(particle);
                _activeAnimations.Remove(storyboard);
            };
            
            _activeAnimations.Add(storyboard);
            storyboard.Begin();
        }

        public void ClearFireworks()
        {
            // 停止所有动画
            foreach (var animation in _activeAnimations)
            {
                animation.Stop();
            }
            _activeAnimations.Clear();
            
            // 清除所有粒子
            foreach (var particle in _activeParticles)
            {
                FireworksCanvas.Children.Remove(particle);
            }
            _activeParticles.Clear();
            
            // 恢复透明背景
            FireworksCanvas.Background = new SolidColorBrush(Colors.Transparent);
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            // 当控件大小改变时，确保烟花在正确范围内
        }
    }
}
