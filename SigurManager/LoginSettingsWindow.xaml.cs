using Microsoft.Extensions.Configuration;
using SigurManager.Services;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.IO;
using System.Windows;

namespace SigurManager
{
    public partial class LoginSettingsWindow : Window
    {
        private readonly UserPreferencesStore _preferences;
        private readonly WindowsCredentialStore _credentials;
        private readonly string _currentServer;
        public bool CredentialsDeleted { get; private set; }

        public LoginSettingsWindow(UserPreferencesStore preferences, WindowsCredentialStore credentials, IConfiguration configuration)
        {
            InitializeComponent();
            MaximizedWindowBounds.Attach(this);
            _preferences = preferences;
            _credentials = credentials;
            _currentServer = configuration["ApiSettings:BaseUrl"] ?? string.Empty;
            ServerUrlTextBox.Text = preferences.Settings.ServerUrl ?? _currentServer;
            UpdateSavedLogin();
        }

        private void UpdateSavedLogin()
        {
            try
            {
                string? username = _credentials.Read()?.Username;
                SavedLoginTextBlock.Text = string.IsNullOrEmpty(username) ? "Сохранённого логина для текущего сервера нет." : "Сохранённый логин: " + username;
            }
            catch (Win32Exception ex)
            {
                SavedLoginTextBlock.Text = "Не удалось прочитать данные: " + ex.Message;
            }
        }

        private void DeleteCredentialsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _credentials.Delete();
                CredentialsDeleted = true;
                UpdateSavedLogin();
            }
            catch (Win32Exception ex)
            {
                AppDialog.Show(this, ex.Message, "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void SaveAndRestartButton_Click(object sender, RoutedEventArgs e)
        {
            string server = ServerUrlTextBox.Text.Trim();
            if (!Uri.TryCreate(server, UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                AppDialog.Show(this, "Введите корректный HTTP или HTTPS адрес без учётных данных.", "Адрес сервера", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _preferences.Settings.ServerUrl = server;
                _preferences.Save();
                RestartApplication();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
            {
                AppDialog.Show(this, "Не удалось сохранить настройки или перезапустить приложение: " + ex.Message, "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private static void RestartApplication()
        {
            string executable = Environment.ProcessPath ?? throw new InvalidOperationException("Не удалось определить путь приложения.");
            var startInfo = new ProcessStartInfo(executable)
            {
                UseShellExecute = false,
                WorkingDirectory = AppContext.BaseDirectory
            };
            if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
                startInfo.ArgumentList.Add(Assembly.GetEntryAssembly()?.Location
                    ?? throw new InvalidOperationException("Не удалось определить путь приложения."));

            _ = Process.Start(startInfo) ?? throw new InvalidOperationException("Не удалось запустить приложение.");
            Application.Current.Shutdown();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            if (MaximizeGlyph is not null)
                MaximizeGlyph.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        }


        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
