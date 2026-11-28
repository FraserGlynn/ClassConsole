using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using ClassConsole.Services.Settings;
using ClassConsole.ViewModels;
using ClassConsole.Views;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System;
using System.Threading.Tasks;

namespace ClassConsole
{
    public partial class App : Application
    {
        private static readonly ILogger _logger = Log.ForContext<App>();

        private ServiceProvider? _serviceProvider;

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            RegisterUnhandledExceptionHandlers();

            ServiceCollection services = new();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new MainWindow
                {
                    DataContext = _serviceProvider.GetRequiredService<MainViewModel>()
                };
                desktop.Exit += Desktop_Exit;
            }

            base.OnFrameworkInitializationCompleted();
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            if (OperatingSystem.IsWindows())
            {
                services.AddSingleton<ISecretStore, WindowsCredentialSecretStore>();
            }
            else
            {
                services.AddSingleton<ISecretStore, UnsupportedSecretStore>();
            }

            services.AddSingleton<ISettingsService, SettingsService>();

            services.AddSingleton<MainViewModel>();
        }

        private void Desktop_Exit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
        {
            _serviceProvider?.Dispose();
        }

        private static void RegisterUnhandledExceptionHandlers()
        {
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
            Dispatcher.UIThread.UnhandledException += Dispatcher_UnhandledException;
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            _logger.Fatal(e.ExceptionObject as Exception, "Unhandled error");
            Log.CloseAndFlush();
        }

        private static void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            _logger.Error(e.Exception, "Unobserved error in a background task");
            e.SetObserved();
        }

        private static void Dispatcher_UnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            // Logged here, but left unhandled so the app still closes rather than carrying on in an unknown state
            _logger.Fatal(e.Exception, "Unhandled error on the UI thread");
        }
    }
}
