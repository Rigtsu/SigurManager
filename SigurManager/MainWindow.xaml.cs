using SigurManager.Models.Authorization;
using SigurManager.Services;
using System.Windows;

namespace SigurManager
{
    public partial class MainWindow : Window
    {
        private readonly AuthService _authService;

        public MainWindow(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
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
        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text.Trim();
            string password = PasswordBox.Password;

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
                MessageBox.Show(this, "Тестовый токен получен и установлен.", "Проверка авторизации", MessageBoxButton.OK, MessageBoxImage.Information);
                ReportsWindow reportsWindow = new();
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
                LoginButton.IsEnabled = true;
            }
        }
    }
}






