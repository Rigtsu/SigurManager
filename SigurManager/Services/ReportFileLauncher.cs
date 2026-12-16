using System.Diagnostics;
using System.IO;
using System.Windows;

namespace SigurManager.Services
{
    internal static class ReportFileLauncher
    {
        internal static void Open(Window owner, string path)
        {
            try
            {
                if (!File.Exists(path))
                    throw new FileNotFoundException("Файл отчёта не найден.", path);
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "Не удалось открыть отчёт: " + ex.Message, "Открытие отчёта", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
