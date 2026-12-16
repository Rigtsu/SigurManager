using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace SigurManager.Services
{
    internal static class ExcelReportDeletion
    {
        internal static void OpenAndDeleteAfterClose(Window owner, string path, Action onDeleted)
        {
            string fullPath = Path.GetFullPath(path);
            var dispatcher = owner.Dispatcher;
            var thread = new Thread(() =>
            {
                object? excel = null;
                object? books = null;
                object? workbook = null;
                try
                {
                    if (!File.Exists(fullPath) || !string.Equals(Path.GetExtension(fullPath), ".xlsx", StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Файл отчёта Excel не найден.");

                    Type excelType = Type.GetTypeFromProgID("Excel.Application", throwOnError: true)!;
                    excel = Activator.CreateInstance(excelType) ?? throw new InvalidOperationException("Не удалось запустить Excel.");
                    dynamic app = excel;
                    app.Visible = true;
                    books = app.Workbooks;
                    dynamic bookCollection = books;
                    workbook = bookCollection.Open(fullPath);
                    IntPtr identity = Marshal.GetIUnknownForObject(workbook);
                    try
                    {
                        while (IsWorkbookOpen(books, identity))
                            Thread.Sleep(1000);
                    }
                    finally
                    {
                        Marshal.Release(identity);
                    }

                    // Не закрываем Excel, если пользователь открыл в нём другие книги.
                    if ((int)bookCollection.Count == 0)
                        app.Quit();

                    // Не удаляем файл, пока он занят другим приложением.
                    using (new FileStream(fullPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                    File.Delete(fullPath);
                    dispatcher.BeginInvoke(onDeleted);
                }
                catch (Exception ex)
                {
                    if (!dispatcher.HasShutdownStarted)
                        dispatcher.BeginInvoke(new Action(() => AppDialog.Show(owner.IsVisible ? owner : null,
                            "Отчёт оставлен на диске. Не удалось завершить отслеживание или удаление: " + ex.Message,
                            "Удаление отчёта", MessageBoxButton.OK, MessageBoxImage.Warning)));
                }
                finally
                {
                    Release(workbook);
                    Release(books);
                    Release(excel);
                }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        private static bool IsWorkbookOpen(object books, IntPtr identity)
        {
            try
            {
                return ContainsWorkbook(books, identity);
            }
            catch (COMException ex) when (ex.HResult == unchecked((int)0x80010001) ||
                                          ex.HResult == unchecked((int)0x8001010A) ||
                                          ex.HResult == unchecked((int)0x800AC472))
            {
                // Excel занят, повторим проверку позже.
                return true;
            }
            catch (COMException ex) when (ex.HResult == unchecked((int)0x80010108) ||
                                          ex.HResult == unchecked((int)0x800706BA))
            {
                // Экземпляр Excel закрыт.
                return false;
            }
        }
        private static bool ContainsWorkbook(object books, IntPtr identity)
        {
            dynamic collection = books;
            int count = collection.Count;
            for (int i = 1; i <= count; i++)
            {
                object item = collection.Item[i];
                try
                {
                    IntPtr current = Marshal.GetIUnknownForObject(item);
                    try
                    {
                        if (current == identity)
                            return true;
                    }
                    finally { Marshal.Release(current); }
                }
                finally { Release(item); }
            }
            return false;
        }

        private static void Release(object? value)
        {
            if (value is not null && Marshal.IsComObject(value))
                Marshal.ReleaseComObject(value);
        }
    }
}
