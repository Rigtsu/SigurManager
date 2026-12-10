using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SigurManager.Services;
using System.Configuration;
using System.Data;
using System.Windows;


namespace SigurManager
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private IHost? _host;
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                _host = Host.CreateDefaultBuilder()
                    .ConfigureAppConfiguration((context, config) =>
                    {
                        config.AddJsonFile(
                            "appsettings.local.json",
                            optional: true,
                            reloadOnChange: true);
                    })
                    .ConfigureLogging(logging =>
                    {
                        logging.ClearProviders();
                        logging.AddDebug();
                    })
                    .ConfigureServices((context, services) =>
                    {
                        IConfiguration configuration = context.Configuration;
                        services.AddSingleton<AuthTokenProvider>();

                        services.AddHttpClient<ApiService>(client =>
                        {
                            string? baseUrl = configuration["ApiSettings:BaseUrl"];

                            if (string.IsNullOrWhiteSpace(baseUrl))
                                throw new InvalidOperationException("Base URL is not configured in appsettings.json");

                            client.BaseAddress = new Uri(baseUrl);
                        });

                        services.AddTransient<AuthService>();
                        services.AddTransient<EmployeeService>();
                        services.AddTransient<ReportsWindow>();
                    }).Build();

                await _host.StartAsync();


                MainWindow mainWindow = ActivatorUtilities.CreateInstance<MainWindow>(_host.Services);
                mainWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.ToString(),
                    "Ошибка запуска приложения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            if (_host != null)
            {
                await _host.StopAsync();
                _host.Dispose();
            }
            base.OnExit(e);
        }

    }
}

