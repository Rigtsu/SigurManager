using Microsoft.Extensions.DependencyInjection;
using SigurManager.Models.Authorization;
using SigurManager.Services;
using System.Windows;

namespace SigurManager
{
    public partial class LoginWindow : Window
    {
        private readonly AuthService _authService;
        private readonly WindowsCredentialStore _credentialStore;
        private readonly IServiceProvider _serviceProvider;

        public LoginWindow(AuthService authService, IServiceProvider serviceProvider, WindowsCredentialStore credentialStore)
        {
            InitializeComponent();
            _authService = authService;
            _serviceProvider = serviceProvider;
            _credentialStore = credentialStore;

            try
            {
                var credentials = _credentialStore.Read();
                if (credentials is not null)
                {
                    UsernameTextBox.Text = credentials.Value.Username;
                    PasswordBox.Password = credentials.Value.Password;
                    RememberCredentialsCheckBox.IsChecked = true;
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                MessageBox.Show(this, $"Не удалось загрузить сохранённые данные: {ex.Message}", "Запомнить логин и пароль", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            RememberCredentialsCheckBox.Unchecked += RememberCredentialsCheckBox_Unchecked;
        }

        private void ApplicationSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new LoginSettingsWindow(
                _serviceProvider.GetRequiredService<UserPreferencesStore>(),
                _credentialStore,
                _serviceProvider.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()) { Owner = this };
            window.ShowDialog();

            if (window.CredentialsDeleted)
            {
                RememberCredentialsCheckBox.IsChecked = false;
                UsernameTextBox.Clear();
                PasswordBox.Clear();
                VisiblePasswordTextBox.Clear();
                ShowPasswordCheckBox.IsChecked = false;
            }
        }

        private void RememberCredentialsCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            try
            {
                _credentialStore.Delete();
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                MessageBox.Show(this, $"Не удалось удалить сохранённые данные: {ex.Message}", "Запомнить логин и пароль", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;

            MaximizeGlyph.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        private void ShowPasswordCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            VisiblePasswordTextBox.Text = PasswordBox.Password;
            PasswordBox.Visibility = Visibility.Collapsed;
            VisiblePasswordTextBox.Visibility = Visibility.Visible;
        }

        private void ShowPasswordCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            PasswordBox.Password = VisiblePasswordTextBox.Text;
            VisiblePasswordTextBox.Clear();
            VisiblePasswordTextBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Visible;
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text.Trim();
            string password = ShowPasswordCheckBox.IsChecked == true ? VisiblePasswordTextBox.Text : PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show(this, "Введите имя пользователя и пароль.", "Проверка авторизации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            LoginButton.IsEnabled = false;

            try
            {
                await _authService.AuthenticateAsync(new AuthRequest
                {
                    Username = username,
                    Password = password
                });
                if (RememberCredentialsCheckBox.IsChecked == true)
                {
                    try
                    {
                        _credentialStore.Write(username, password);
                    }
                    catch (System.ComponentModel.Win32Exception ex)
                    {
                        MessageBox.Show(this, $"Не удалось сохранить данные: {ex.Message}", "Запомнить логин и пароль", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                MessageBox.Show(this, "Тестовый токен получен и установлен.", "Проверка авторизации", MessageBoxButton.OK, MessageBoxImage.Information);
                ReportsWindow reportsWindow = _serviceProvider.GetRequiredService<ReportsWindow>();
                Application.Current.MainWindow = reportsWindow;
                reportsWindow.Show();
                Close();
            }
            catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                MessageBox.Show(this, "Неправильный логин или пароль.", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Ошибка авторизации: {ex.Message}", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                PasswordBox.Clear();
                VisiblePasswordTextBox.Clear();
                ShowPasswordCheckBox.IsChecked = false;
                LoginButton.IsEnabled = true;
            }
        }
    }
}
