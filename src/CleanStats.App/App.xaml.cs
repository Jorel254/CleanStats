using CleanStats.App.DependencyInjection;
using CleanStats.Core;
using CleanStats.Core.Contracts;
using CleanStats.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
namespace CleanStats.App;

public partial class App : System.Windows.Application
{    
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);
        ServiceCollection services = new();
        services.AddCleanStats();
        _serviceProvider = services.BuildServiceProvider();
        MainWindow mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();

        base.OnExit(e);
    }
}
