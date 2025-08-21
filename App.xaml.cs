using System.Windows;
using MahjongRecorder.Services;
using MahjongRecorder.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace MahjongRecorder
{
    public partial class App : Application
    {
        private ServiceProvider _serviceProvider;

        public App()
        {
            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();
        }

        private void ConfigureServices(ServiceCollection services)
        {
            // 注册服务
            services.AddSingleton<IDataService, DataService>();
            
            // 注册ViewModels
            services.AddTransient<MainViewModel>();
            
            // 注册Views
            services.AddTransient<Views.MainWindow>();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var mainWindow = _serviceProvider.GetService<Views.MainWindow>();
            if (mainWindow != null)
            {
                mainWindow.DataContext = _serviceProvider.GetService<MainViewModel>();
                mainWindow.Show();
            }
        }
    }
}
