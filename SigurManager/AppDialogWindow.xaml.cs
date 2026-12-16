using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SigurManager
{
    public partial class AppDialogWindow : Window
    {
        private MessageBoxResult _result = MessageBoxResult.Cancel;

        internal AppDialogWindow(string message, string title, MessageBoxButton buttons,
            MessageBoxImage image, MessageBoxResult defaultResult)
        {
            InitializeComponent();
            Title = title;
            TitleText.Text = title;
            MessageText.Text = message;
            (string symbol, string color) = image switch
            {
                MessageBoxImage.Error => ("×", "#C62828"),
                MessageBoxImage.Warning => ("!", "#B85B00"),
                MessageBoxImage.Question => ("?", "#3564A8"),
                _ => ("i", "#3564A8")
            };
            IconText.Text = symbol;
            IconCircle.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

            _result = buttons == MessageBoxButton.YesNo ? MessageBoxResult.No :
                buttons == MessageBoxButton.OK ? MessageBoxResult.OK : MessageBoxResult.Cancel;

            if (defaultResult == MessageBoxResult.None)
                defaultResult = buttons == MessageBoxButton.YesNo || buttons == MessageBoxButton.YesNoCancel
                    ? MessageBoxResult.Yes : MessageBoxResult.OK;

            switch (buttons)
            {
                case MessageBoxButton.YesNo:
                    AddButton("Да", MessageBoxResult.Yes, defaultResult);
                    AddButton("Нет", MessageBoxResult.No, defaultResult);
                    break;
                case MessageBoxButton.YesNoCancel:
                    AddButton("Да", MessageBoxResult.Yes, defaultResult);
                    AddButton("Нет", MessageBoxResult.No, defaultResult);
                    AddButton("Отмена", MessageBoxResult.Cancel, defaultResult);
                    break;
                case MessageBoxButton.OKCancel:
                    AddButton("ОК", MessageBoxResult.OK, defaultResult);
                    AddButton("Отмена", MessageBoxResult.Cancel, defaultResult);
                    break;
                default:
                    AddButton("ОК", MessageBoxResult.OK, defaultResult);
                    break;
            }
        }

        internal MessageBoxResult Result => _result;

        private void AddButton(string label, MessageBoxResult result, MessageBoxResult defaultResult)
        {
            var button = new Button
            {
                Content = label,
                MinWidth = 80,
                Height = 32,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = result == defaultResult
            };
            button.Click += (_, _) => { _result = result; Close(); };
            ButtonsPanel.Children.Add(button);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
            base.OnPreviewKeyDown(e);
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
