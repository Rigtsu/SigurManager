using Microsoft.Win32;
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
        private ReportType _selectedReportType = ReportType.Personnel;

        public ReportsWindow(EmployeeService employeeService)
        {
            InitializeComponent();
            _employeeService = employeeService;

            PersonnelReportRadioButton.Checked += ReportTypeRadioButton_Checked;
            FleetReportRadioButton.Checked += ReportTypeRadioButton_Checked;
            WorkDisciplineReportRadioButton.Checked += ReportTypeRadioButton_Checked;

            FolderPathTextBox.Text = _reportFolders.GetValueOrDefault(_selectedReportType) ?? string.Empty;
            PersonnelOptionsPanel.Visibility = Visibility.Visible;
            FolderPathTextBox.TextChanged += FolderPathTextBox_TextChanged;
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
                MessageBox.Show(this, "Этот тип отчета пока не реализован.", "Отчет", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string folderPath = FolderPathTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
            {
                MessageBox.Show(this, "Укажите существующую папку для сохранения отчета.", "Папка не выбрана", MessageBoxButton.OK, MessageBoxImage.Warning);
                FolderPathTextBox.Focus();
                return;
            }

            Button? reportButton = sender as Button;
            if (reportButton is not null)
                reportButton.IsEnabled = false;

            try
            {
                bool showDepartmentHierarchy = DepartmentHierarchyCheckBox.IsChecked == true;
                bool shortenNames = ShortenNameCheckBox.IsChecked == true;
                bool includeDescription = IncludeDescriptionCheckBox.IsChecked == true;
                List<Employee> employees = await _employeeService.GetEmployeesAsync();
                Dictionary<long, string> operatorsByEmployeeId = await _employeeService.GetEmployeeCreationOperatorsAsync();
                Dictionary<long, string>? departmentPaths = showDepartmentHierarchy
                    ? await _employeeService.GetDepartmentPathsAsync()
                    : null;
                string fileName = $"Список персонала_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                string filePath = Path.Combine(folderPath, fileName);

                CreatePersonnelReport(
                    employees,
                    operatorsByEmployeeId,
                    shortenNames,
                    includeDescription,
                    departmentPaths,
                    filePath);

                MessageBox.Show(this, $"Отчет сохранен:\n{filePath}", "Отчет готов", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                MessageBox.Show(this,
                    "Ошибка 404. Сервер не нашёл запрошенный ресурс. Проверьте адрес API и наличие маршрутов сотрудников, аудита и отделов.",
                    "Ресурс не найден", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Не удалось сформировать отчет: {ex.Message}", "Ошибка отчета", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (reportButton is not null)
                    reportButton.IsEnabled = true;
            }
        }

        private static void CreatePersonnelReport(
            IReadOnlyCollection<Employee> employees,
            IReadOnlyDictionary<long, string> operatorsByEmployeeId,
            bool shortenNames,
            bool includeDescription,
            IReadOnlyDictionary<long, string>? departmentPaths,
            string filePath)
        {
            List<string> headers =
            [
                "Тип записи", "Имя", "Отдел", "Должность/модель", "Таб. №", "Режим",
                "Номер пропуска", "Тип пропуска", "Время выдачи", "Срок действия", "Номер телефона", "Оператор"
            ];
            if (includeDescription)
                headers.Add("Примечание");

            using var workbook = new XLWorkbook();
            IXLWorksheet worksheet = workbook.Worksheets.Add("Список персонала");
            worksheet.Style.Font.FontName = "Arial Cyr";
            worksheet.Style.Font.FontSize = 10;

            worksheet.Cell("A1").Value = "Список персонала";
            worksheet.Range("A1:L1").Merge();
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
            worksheet.Cell("C3").Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
            worksheet.Cell("C3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            worksheet.Cell("C3").Style.Border.SetTopBorder(XLBorderStyleValues.Medium)
            .Border.SetRightBorder(XLBorderStyleValues.Medium)
            .Border.SetBottomBorder(XLBorderStyleValues.Medium);


            for (int column = 1; column <= headers.Count; column++)
            {
                IXLCell cell = worksheet.Cell(5, column);
                cell.Value = headers[column - 1];
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                cell.Style.Font.Bold = true;
                cell.Style.Alignment.WrapText = true;
                worksheet.Column(column).Width = 23;
                worksheet.Cell(5, column).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Cell(5, column).Style.Border.SetTopBorder(XLBorderStyleValues.Medium)
                .Border.SetRightBorder(XLBorderStyleValues.Thin)
                .Border.SetBottomBorder(XLBorderStyleValues.Medium);
            }

            int row = 6;
            foreach (Employee employee in employees)
            {
                Identifiers? identifier = employee.Identifiers?.FirstOrDefault();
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
                worksheet.Cell(row, 7).Value = identifier?.FormattedValue ?? identifier?.Value;
                worksheet.Cell(row, 8).Value = identifier?.Type ?? identifier?.Format;
                if (identifier?.StartTime is DateTimeOffset startTime)
                {
                    worksheet.Cell(row, 9).Value = startTime.LocalDateTime;
                    worksheet.Cell(row, 9).Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
                }
                if (identifier?.ExpirationTime is DateTimeOffset expirationTime)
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
                if (includeDescription)
                    worksheet.Cell(row, 13).Value = employee.Description;
                row++;
            }
            worksheet.SheetView.FreezeRows(5);
            worksheet.Range(5, 1, Math.Max(5, row - 1), headers.Count);
            workbook.SaveAs(filePath);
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





