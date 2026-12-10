using Microsoft.Win32;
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
        private ReportType _selectedReportType = ReportType.Personnel;

        public ReportsWindow()
        {
            InitializeComponent();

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





