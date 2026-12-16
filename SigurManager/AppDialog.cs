using System.Windows;

namespace SigurManager
{
    internal static class AppDialog
    {
        internal static MessageBoxResult Show(string message, string title, MessageBoxButton buttons,
            MessageBoxImage image, MessageBoxResult defaultResult = MessageBoxResult.None)
            => Show(null, message, title, buttons, image, defaultResult);

        internal static MessageBoxResult Show(Window? owner, string message, string title,
            MessageBoxButton buttons, MessageBoxImage image, MessageBoxResult defaultResult = MessageBoxResult.None)
        {
            var dialog = new AppDialogWindow(message, title, buttons, image, defaultResult);
            if (owner?.IsVisible == true)
            {
                dialog.Owner = owner;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            dialog.ShowDialog();
            return dialog.Result;
        }
    }
}
