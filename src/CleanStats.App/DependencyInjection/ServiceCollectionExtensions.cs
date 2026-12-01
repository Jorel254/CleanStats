using CleanStats.Core;
using CleanStats.Core.Contracts;
using CleanStats.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using System.IO;

namespace CleanStats.App.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
       public static IServiceCollection AddCleanStats(
       this IServiceCollection services)
        {
            services.AddSingleton<IFileClassifier, FileClassifier>();
            services.AddTransient<IFileScanner, FileScanner>();
            services.AddSingleton<IScanCoordinator, ScanCoordinator>();
            services.AddTransient<IFileCleaner, RecycleBinFileCleaner>();
            services.AddTransient<MainWindow>();
            services.AddLogging(logging =>
            {
                logging.ClearProviders();

                logging.AddDebug();

                logging.SetMinimumLevel(LogLevel.Information);

                logging.AddSerilog(
                    new LoggerConfiguration()
                        .MinimumLevel.Information()
                        .WriteTo.File(
                            path: Path.Combine(
                                Environment.GetFolderPath(
                                    Environment.SpecialFolder.LocalApplicationData),
                                "CleanStats",
                                "Logs",
                                "cleanstats-.log"),
                            rollingInterval: RollingInterval.Day,
                            retainedFileCountLimit: 14,
                            fileSizeLimitBytes: 10 * 1024 * 1024,
                            rollOnFileSizeLimit: true,
                            outputTemplate:
                                "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} - {Message:lj}{NewLine}{Exception}")
                        .CreateLogger(),
                    dispose: true);
            });
            return services;
        }

    }
}
