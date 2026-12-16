using SigurManager.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.IO;

namespace SigurManager
{
    public partial class ReportsSettingsWindow : Window
    {
        private readonly UserPreferencesStore _preferences;

        public ReportsSettingsWindow(UserPreferencesStore preferences)
        {
            InitializeComponent();
            MaximizedWindowBounds.Attach(this);
            _preferences = preferences;
            OpenReportCheckBox.IsChecked = preferences.Settings.OpenReportAfterSave;
            DeleteAfterCloseCheckBox.IsChecked = preferences.Settings.OpenReportAfterSave && preferences.Settings.DeleteReportAfterClose;
            RememberOptionsCheckBox.IsChecked = preferences.Settings.RememberReportOptions;
            HistoryListBox.ItemsSource = preferences.Settings.ReportHistory;
        }

        private void OpenReportCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (DeleteAfterCloseCheckBox is not null && OpenReportCheckBox.IsChecked != true)
                DeleteAfterCloseCheckBox.IsChecked = false;
        }
        private void DeleteAfterCloseCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            if (OpenReportCheckBox is not null)
                OpenReportCheckBox.IsChecked = true;
        }
        private void OpenHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            if (HistoryListBox.SelectedItem is ReportHistoryEntry entry)
                OpenHistoryEntry(entry);
            else
                AppDialog.Show(this, "Выберите отчёт в истории.", "История", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void HistoryListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(HistoryListBox, source) is ListBoxItem item &&
                item.Content is ReportHistoryEntry entry)
            {
                OpenHistoryEntry(entry);
                e.Handled = true;
            }
        }

        private void OpenHistoryEntry(ReportHistoryEntry entry)
        {
            if (IsReportMissing(entry.FilePath))
            {
                _preferences.Settings.ReportHistory.Remove(entry);
                RefreshAndSaveHistory();
                AppDialog.Show(this, "Файл не найден. Запись удалена из истории.", "История", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            ReportFileLauncher.Open(this, entry.FilePath);
        }

        private void RefreshHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            _preferences.Settings.ReportHistory.RemoveAll(entry => IsReportMissing(entry.FilePath));
            RefreshAndSaveHistory();
        }

        private void DeleteSelectedHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = HistoryListBox.SelectedItems.Cast<ReportHistoryEntry>().ToList();
            if (selected.Count == 0)
            {
                AppDialog.Show(this, "Выберите записи для удаления.", "История", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            DeleteHistoryEntries(selected, false);
        }

        private void DeleteAllHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteHistoryEntries(_preferences.Settings.ReportHistory.ToList(), true);
        }

        private void DeleteHistoryEntries(IReadOnlyCollection<ReportHistoryEntry> entries, bool deleteAll)
        {
            if (entries.Count == 0)
                return;

            bool deleteFiles = DeleteFilesCheckBox.IsChecked == true;
            if (deleteFiles || deleteAll)
            {
                string message = deleteFiles
                    ? "Удалить записи и соответствующие файлы Excel с диска? Файлы будут удалены без перемещения в корзину."
                    : "Удалить все записи истории? Файлы Excel останутся на диске.";
                if (AppDialog.Show(this, message, "Удаление отчётов", MessageBoxButton.YesNo,
                    MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                    return;
            }

            int failures = 0;
            foreach (ReportHistoryEntry entry in entries)
            {
                if (deleteFiles)
                {
                    try
                    {
                        if (!string.Equals(Path.GetExtension(entry.FilePath), ".xlsx", StringComparison.OrdinalIgnoreCase))
                            throw new IOException("Ожидался файл Excel с расширением .xlsx.");
                        File.Delete(entry.FilePath);
                    }
                    catch (DirectoryNotFoundException)
                    {
                        // Файл уже отсутствует.
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                    {
                        failures++;
                        continue;
                    }
                }

                _preferences.Settings.ReportHistory.Remove(entry);
            }

            RefreshAndSaveHistory();
            if (failures > 0)
                AppDialog.Show(this, "Не удалось удалить файлов: " + failures + ". Эти записи оставлены в истории.",
                    "Удаление отчётов", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private static bool IsReportMissing(string path)
        {
            try
            {
                File.GetAttributes(path);
                return false;
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        }

        private void RefreshAndSaveHistory()
        {
            HistoryListBox.Items.Refresh();
            try
            {
                _preferences.Save();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppDialog.Show(this, "Не удалось сохранить историю: " + ex.Message, "История", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var settings = _preferences.Settings;
            settings.OpenReportAfterSave = OpenReportCheckBox.IsChecked == true;
            settings.DeleteReportAfterClose = settings.OpenReportAfterSave && DeleteAfterCloseCheckBox.IsChecked == true;
            settings.RememberReportOptions = RememberOptionsCheckBox.IsChecked == true;
            if (!settings.RememberReportOptions)
            {
                settings.ReportFolders.Clear();
                settings.ShortenNames = false;
                settings.IncludeDescription = false;
                settings.IncludeAccessPoints = false;
                settings.DepartmentHierarchy = false;
            }
            try
            {
                _preferences.Save();
                DialogResult = true;
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            {
                AppDialog.Show(this, "Не удалось сохранить настройки: " + ex.Message, "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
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
