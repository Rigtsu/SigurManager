using Microsoft.Win32;
using Microsoft.Extensions.DependencyInjection;
using SigurManager.Models.Employees;
using SigurManager.Services;
using ClosedXML.Excel;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;

namespace SigurManager
{
    public partial class ReportsWindow : Window
    {
        private enum ReportType
        {
            Personnel,
            Fleet,
            WorkDiscipline
        }

        private readonly Dictionary<ReportType, string?> _reportFolders = new();
        private readonly EmployeeService _employeeService;
        private readonly IServiceProvider _serviceProvider;
        private readonly UserPreferencesStore _preferences;
        private ReportType _selectedReportType = ReportType.Personnel;
        private HashSet<long>? _selectedEmployeeIds;

        public ReportsWindow(EmployeeService employeeService, UserPreferencesStore preferences, IServiceProvider serviceProvider)
        {
            InitializeComponent();
            MaximizedWindowBounds.Attach(this);
            LayoutUpdated += UpdateMinimumContentWidth;
            _employeeService = employeeService;
            _serviceProvider = serviceProvider;
            _preferences = preferences;
            if (preferences.Settings.RememberReportOptions)
            {
                foreach (var folder in preferences.Settings.ReportFolders)
                    if (Enum.TryParse(folder.Key, out ReportType type))
                        _reportFolders[type] = folder.Value;
                ShortenNameCheckBox.IsChecked = preferences.Settings.ShortenNames;
                IncludeDescriptionCheckBox.IsChecked = preferences.Settings.IncludeDescription;
                IncludeAccessPointsCheckBox.IsChecked = preferences.Settings.IncludeAccessPoints;
                DepartmentHierarchyCheckBox.IsChecked = preferences.Settings.DepartmentHierarchy;
            }
            Closing += (_, _) => SaveReportOptions();

            PersonnelReportRadioButton.Checked += ReportTypeRadioButton_Checked;
            FleetReportRadioButton.Checked += ReportTypeRadioButton_Checked;
            WorkDisciplineReportRadioButton.Checked += ReportTypeRadioButton_Checked;

            FolderPathTextBox.Text = _reportFolders.GetValueOrDefault(_selectedReportType) ?? string.Empty;
            PersonnelOptionsPanel.Visibility = Visibility.Visible;
            FolderPathTextBox.TextChanged += FolderPathTextBox_TextChanged;
        }

        private void UpdateMinimumContentWidth(object? sender, EventArgs e)
        {
            if (ReportTypePanel is null || ReportParametersPanel is null || GetReportButton is null)
                return;

            // Auto-колонки измеряют панели по содержимому. DesiredSize включает их отступы.
            double leftWidth = Math.Max(ReportTypePanel.DesiredSize.Width, GetReportButton.DesiredSize.Width);
            double rightWidth = Math.Max(ReportParametersPanel.DesiredSize.Width, ReportProgressPanel.DesiredSize.Width);
            if (leftWidth <= 0 || rightWidth <= 0)
                return;

            const double borderWidth = 2;
            double minimumWidth = Math.Ceiling(leftWidth + rightWidth + borderWidth);
            if (Math.Abs(MinWidth - minimumWidth) > 0.5)
                MinWidth = minimumWidth;
        }
        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new ReportsSettingsWindow(_preferences) { Owner = this };
            window.ShowDialog();
        }

        private void SaveReportOptions()
        {
            var settings = _preferences.Settings;
            if (!settings.RememberReportOptions)
                return;
            settings.ReportFolders = _reportFolders
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Value))
                .ToDictionary(pair => pair.Key.ToString(), pair => pair.Value!);
            settings.ShortenNames = ShortenNameCheckBox.IsChecked == true;
            settings.IncludeDescription = IncludeDescriptionCheckBox.IsChecked == true;
            settings.IncludeAccessPoints = IncludeAccessPointsCheckBox.IsChecked == true;
            settings.DepartmentHierarchy = DepartmentHierarchyCheckBox.IsChecked == true;
            try
            {
                _preferences.Save();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppDialog.Show(this, "Не удалось сохранить параметры: " + ex.Message, "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ReportTypeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is not RadioButton radioButton ||
                !Enum.TryParse(radioButton.Tag?.ToString(), out ReportType reportType))
            {
                return;
            }

            _selectedReportType = reportType;
            FolderPathTextBox.Text = _reportFolders.GetValueOrDefault(_selectedReportType) ?? string.Empty;
            PersonnelOptionsPanel.Visibility = _selectedReportType == ReportType.Personnel
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private async void SelectPersonnelButton_Click(object sender, RoutedEventArgs e)
        {
            SelectPersonnelButton.IsEnabled = false;
            try
            {
                var departments = await _employeeService.GetDepartmentsAsync();
                var employees = await _employeeService.GetEmployeesAsync();
                var window = new PersonnelSelectionWindow(departments, employees, _selectedEmployeeIds) { Owner = this };
                if (window.ShowDialog() == true)
                {
                    _selectedEmployeeIds = window.SelectedEmployeeIds;
                    SelectPersonnelButton.ToolTip = $"Выбрано сотрудников: {_selectedEmployeeIds.Count}";
                }
            }
            catch (Exception ex)
            {
                AppDialog.Show(this, "Не удалось загрузить персонал: " + ex.Message,
                    "Выбор персонала", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SelectPersonnelButton.IsEnabled = true;
            }
        }
        private void FolderPathTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _reportFolders[_selectedReportType] = FolderPathTextBox.Text;
        }
        private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Multiselect = false,
                Title = "Выберите папку для сохранения отчета"
            };

            if (dialog.ShowDialog(this) == true)
            {
                _reportFolders[_selectedReportType] = dialog.FolderName;
                FolderPathTextBox.Text = dialog.FolderName;
            }
        }

        private async void GetReportButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedReportType != ReportType.Personnel)
            {
                AppDialog.Show(this, "Этот тип отчета пока не реализован.", "Отчет", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string folderPath = FolderPathTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
            {
                AppDialog.Show(this, "Укажите существующую папку для сохранения отчета.", "Папка не выбрана", MessageBoxButton.OK, MessageBoxImage.Warning);
                FolderPathTextBox.Focus();
                return;
            }

            GetReportButton.IsEnabled = false;
            ReportProgressPanel.Visibility = Visibility.Visible;

            try
            {
                bool showDepartmentHierarchy = DepartmentHierarchyCheckBox.IsChecked == true;
                bool shortenNames = ShortenNameCheckBox.IsChecked == true;
                bool includeDescription = IncludeDescriptionCheckBox.IsChecked == true;
                bool includeAccessPoints = IncludeAccessPointsCheckBox.IsChecked == true;
                List<Employee> employees = await _employeeService.GetEmployeesAsync();
                if (_selectedEmployeeIds is not null)
                    employees = employees.Where(employee => employee.Id is long id && _selectedEmployeeIds.Contains(id)).ToList();
                if (employees.Count == 0)
                {
                    AppDialog.Show(this, "Нет выбранных сотрудников для отчёта.", "Список персонала",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                Dictionary<long, string> operatorsByEmployeeId = await _employeeService.GetEmployeeCreationOperatorsAsync();
                Dictionary<long, List<PersonnelPass>> cardsByEmployeeId;
                try
                {
                    cardsByEmployeeId = await _employeeService.GetEmployeeCardsAsync();
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
                {
                    cardsByEmployeeId = [];
                    AppDialog.Show(this, "Сервер не предоставил маршрут карт. В отчёте будут использованы доступные идентификаторы сотрудников.",
                        "Карты недоступны", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                Dictionary<long, string>? departmentPaths = showDepartmentHierarchy
                    ? await _employeeService.GetDepartmentPathsAsync()
                    : null;
                Dictionary<long, string>? accessPoints = includeAccessPoints
                    ? await _employeeService.GetEmployeeAccessPointsAsync()
                    : null;
                string fileName = $"Список персонала_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                string filePath = Path.Combine(folderPath, fileName);

                await Task.Run(() => CreatePersonnelReport(
                    employees,
                    operatorsByEmployeeId,
                    cardsByEmployeeId,
                    shortenNames,
                    includeDescription,
                    departmentPaths,
                    accessPoints,
                    filePath));

                var history = _preferences.Settings.ReportHistory;
                history.Insert(0, new ReportHistoryEntry { FilePath = filePath, CreatedAt = DateTime.Now });
                if (history.Count > 100)
                    history.RemoveRange(100, history.Count - 100);
                SaveReportOptions();
                if (!_preferences.Settings.RememberReportOptions)
                {
                    try { _preferences.Save(); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        AppDialog.Show(this, "Не удалось сохранить историю: " + ex.Message, "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                if (_preferences.Settings.OpenReportAfterSave && _preferences.Settings.DeleteReportAfterClose)
                {
                    ExcelReportDeletion.OpenAndDeleteAfterClose(this, filePath, () =>
                    {
                        history.RemoveAll(entry => string.Equals(entry.FilePath, filePath, StringComparison.OrdinalIgnoreCase));
                        try { _preferences.Save(); }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            AppDialog.Show(this, "Не удалось обновить историю: " + ex.Message, "История", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    });
                }
                else if (_preferences.Settings.OpenReportAfterSave)
                    ReportFileLauncher.Open(this, filePath);
                else
                    AppDialog.Show(this, $"Отчет сохранен:\n{filePath}", "Отчет готов", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                AppDialog.Show(this,
                    "Ошибка 404. Сервер не нашёл запрошенный ресурс. Проверьте адрес API и наличие маршрутов сотрудников, аудита и отделов.",
                    "Ресурс не найден", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                AppDialog.Show(this, $"Не удалось сформировать отчет: {ex.Message}", "Ошибка отчета", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                GetReportButton.IsEnabled = true;
                ReportProgressPanel.Visibility = Visibility.Collapsed;
            }
        }

        private static void CreatePersonnelReport(
            IReadOnlyCollection<Employee> employees,
            IReadOnlyDictionary<long, string> operatorsByEmployeeId,
            IReadOnlyDictionary<long, List<PersonnelPass>> cardsByEmployeeId,
            bool shortenNames,
            bool includeDescription,
            IReadOnlyDictionary<long, string>? departmentPaths,
            IReadOnlyDictionary<long, string>? accessPoints,
            string filePath)
        {
            List<string> headers =
            [
                "Тип записи", "Имя", "Отдел", "Должность/модель", "Таб. №", "Режим",
                "Номер пропуска", "Тип пропуска", "Время выдачи", "Срок действия", "Номер телефона", "Оператор"
            ];
            int? accessPointsColumn = accessPoints is not null ? headers.Count + 1 : null;
            if (accessPointsColumn.HasValue)
                headers.Add("Точки доступа");
            int? descriptionColumn = includeDescription ? headers.Count + 1 : null;
            if (descriptionColumn.HasValue)
                headers.Add("Примечание");

            using var workbook = new XLWorkbook();
            IXLWorksheet worksheet = workbook.Worksheets.Add("Список персонала");
            FormatReportHeader(worksheet, headers.Count);
            WriteReportColumnHeaders(worksheet, headers);

            int row = 6;
            foreach (Employee employee in employees)
            {
                Identifiers? identifier = employee.Identifiers?.FirstOrDefault();
                List<PersonnelPass> passes = employee.Id is long cardEmployeeId &&
                    cardsByEmployeeId.TryGetValue(cardEmployeeId, out var employeeCards) && employeeCards.Count > 0
                    ? employeeCards
                    : [new PersonnelPass(identifier?.FormattedValue ?? identifier?.Value,
                        identifier?.Type ?? identifier?.Format, identifier?.StartTime, identifier?.ExpirationTime)];
                foreach (PersonnelPass pass in passes)
                {
                    worksheet.Cell(row, 1).Value = "Employee";
                    worksheet.Cell(row, 2).Value = shortenNames ? ShortenEmployeeName(employee.Name) : employee.Name;
                    worksheet.Cell(row, 3).Value = employee.DepartmentId is long departmentId &&
                        departmentPaths is not null && departmentPaths.TryGetValue(departmentId, out string? departmentPath)
                        ? departmentPath
                        : employee.DepartmentName;
                    worksheet.Cell(row, 4).Value = employee.PositionName;
                    worksheet.Cell(row, 5).Value = employee.TabId;
                    worksheet.Cell(row, 6).Value = employee.IsBlocked switch
                    {
                        true => "Заблокирован",
                        false => "Активен",
                        null => employee.Status
                    };
                    worksheet.Cell(row, 7).Value = pass.Number;
                    worksheet.Cell(row, 8).Value = pass.Type;
                    if (pass.Start is DateTimeOffset startTime)
                    {
                        worksheet.Cell(row, 9).Value = startTime.LocalDateTime;
                        worksheet.Cell(row, 9).Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
                    }
                    if (pass.End is DateTimeOffset expirationTime)
                    {
                        worksheet.Cell(row, 10).Value = expirationTime.LocalDateTime;
                        worksheet.Cell(row, 10).Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
                    }
                    ContactDetails? phone = employee.ContactDetails?
                        .Where(contact => contact.Type is "SMS" or "VIBER")
                        .OrderByDescending(contact => contact.Preferable == true)
                        .FirstOrDefault();
                    worksheet.Cell(row, 11).Value = phone?.Value;
    
                    if (employee.Id is long employeeId && operatorsByEmployeeId.TryGetValue(employeeId, out string? operatorLogin))
                        worksheet.Cell(row, 12).Value = operatorLogin;
                    if (accessPointsColumn is int pointColumn && employee.Id is long pointEmployeeId &&
                        accessPoints!.TryGetValue(pointEmployeeId, out string? pointNames))
                        worksheet.Cell(row, pointColumn).Value = pointNames;
                    if (descriptionColumn is int noteColumn)
                        worksheet.Cell(row, noteColumn).Value = employee.Description;
                    row++;
                }
            }
            worksheet.SheetView.FreezeRows(5);
            worksheet.Range(5, 1, Math.Max(5, row - 1), headers.Count);
            for (int column = 1; column <= headers.Count; column++)
            {
                worksheet.Column(column).AdjustToContents(5, Math.Max(5, row - 1), 23, 255);
            }

            workbook.SaveAs(filePath);
        }

        private static void FormatReportHeader(IXLWorksheet worksheet, int columnCount)
        {
            worksheet.Style.Font.FontName = "Arial Cyr";
            worksheet.Style.Font.FontSize = 10;

            worksheet.Cell("A1").Value = "Список персонала";
            worksheet.Range(1, 1, 1, columnCount).Merge();
            worksheet.Cell("A1").Style.Font.Underline = XLFontUnderlineValues.Single;
            worksheet.Cell("A1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell("A1").Style.Font.Bold = true;
            worksheet.Cell("A1").Style.Font.FontSize = 12;

            worksheet.Cell("B3").Style.Font.Bold = true;
            worksheet.Cell("B3").Style.Font.Italic = true;
            worksheet.Cell("B3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            worksheet.Cell("B3").Style.Border.SetTopBorder(XLBorderStyleValues.Medium)
            .Border.SetRightBorder(XLBorderStyleValues.Thin)
            .Border.SetBottomBorder(XLBorderStyleValues.Medium)
            .Border.SetLeftBorder(XLBorderStyleValues.Medium);
            worksheet.Cell("B3").Value = "Дата составления:";
            worksheet.Cell("C3").Value = DateTime.Now;
            worksheet.Cell("C3").Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
            worksheet.Cell("C3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            worksheet.Cell("C3").Style.Border.SetTopBorder(XLBorderStyleValues.Medium)
            .Border.SetRightBorder(XLBorderStyleValues.Medium)
            .Border.SetBottomBorder(XLBorderStyleValues.Medium);
        }

        private static void WriteReportColumnHeaders(IXLWorksheet worksheet, IReadOnlyList<string> headers)
        {
            for (int column = 1; column <= headers.Count; column++)
            {
                IXLCell cell = worksheet.Cell(5, column);
                cell.Value = headers[column - 1];
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                cell.Style.Font.Bold = true;
                cell.Style.Alignment.WrapText = true;
                worksheet.Cell(5, column).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Cell(5, column).Style.Border.SetTopBorder(XLBorderStyleValues.Medium)
                .Border.SetRightBorder(XLBorderStyleValues.Thin)
                .Border.SetBottomBorder(XLBorderStyleValues.Medium);
            }
        }

        private static string? ShortenEmployeeName(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return fullName;

            string[] parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 1)
                return parts[0];

            string initials = string.Concat(parts.Skip(1).Select(part => $"{char.ToUpperInvariant(part[0])}."));
            return $"{parts[0]} {initials}";
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = ActivatorUtilities.CreateInstance<LoginWindow>(_serviceProvider);
            loginWindow.WindowState = WindowState == WindowState.Maximized
                ? WindowState.Maximized
                : WindowState.Normal;
            Application.Current.MainWindow = loginWindow;
            loginWindow.Show();
            Close();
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
    }
}






