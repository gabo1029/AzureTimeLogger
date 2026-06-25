using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using AzureLogger.Helpers;
using AzureLogger.Logics;
using AzureLogger.Models;
using Microsoft.Win32;

// SaveFileDialog eléréséhez

namespace AzureLogger.UI
{
    public partial class ExportActivity : Window
    {
        private ObservableCollection<PbiModel> _sprintData;
        private List<AzureDevOpsManager.SprintDataForExcel> _excelData;
        public ObservableCollection<string> Items { get; set; }
        public ObservableCollection<string> Years { get; set; }
        public ObservableCollection<string> Squads { get; set; }


        public ExportActivity()
        {
            InitializeComponent();
            Items = new ObservableCollection<string>
            {
                "Q1",
                "Q2",
                "Q3",
                "Q4",
            };
            Years = new ObservableCollection<string>
            {
                 "2023",
                 "2024",
                 "2025",
                 "2026",
            };
            Squads = new ObservableCollection<string>();
            LoadSquads();
            SetLastSelectedSquad();
            SetLastSelectedYear();
            DataContext = this;
        }

        private void LoadSquads()
        {
            Squads.Add("Toolshed Squad");
            Squads.Add("Beetle Squad");
            Squads.Add("Mechanical Squad");
            Squads.Add("DevOps Squad");
            Squads.Add("Frontend Squad");
            Squads.Add("Document - Platform Squad");
            Squads.Add("Process Squad");
            Squads.Add("Substation Squad");
            Squads.Add("Civil Squad");
        }

        private async void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selectedQuarters = quarterCB.SelectedItems.Cast<string>().ToList();
                
                if (quarterCB.SelectedItems.Count == 0 || YearsCB.SelectedItem == null || SquadSelectorCb.SelectedItem == null)
                {
                    MessageBox.Show("Please fill the fields to generate the report.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var selectedYear = YearsCB.SelectedItem.ToString();

                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Excel Files (*.xlsx)|*.xlsx",
                    DefaultExt = ".xlsx",
                    FileName = "SprintReport.xlsx",
                    Title = "Select location to save the Excel report"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    progressBar.Visibility = Visibility.Visible;
                    progressBar.IsIndeterminate = true;
                    submitBtn.IsEnabled = false;
                    await LoadWorkItemsAsync(selectedQuarters, selectedYear);

                    var quarterlyData = new Dictionary<string, List<GenerateExcel.SprintData>>();

                    foreach (var item in selectedQuarters)
                    {
                        quarterlyData.Add(item, GenerateExcel.GetSprintDataForQuarter(item, _excelData));
                    }

                    await Task.Run(() => GenerateExcel.GenerateExcelReportWithTaskTypeSummaries(saveFileDialog.FileName, quarterlyData));

                    progressBar.Visibility = Visibility.Collapsed;
                    submitBtn.IsEnabled = true;

                    MessageBox.Show($"Excel report generated successfully at:\n{saveFileDialog.FileName}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                progressBar.Visibility = Visibility.Collapsed;

                MessageBox.Show($"An error occurred while generating the report:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadWorkItemsAsync(List<string> selectedItems, string selectedYear)
        {
            var azureDevOpsManager = new AzureDevOpsManager();
            _sprintData = new ObservableCollection<PbiModel>();

            var xd = await Task.Run(() => azureDevOpsManager.GetSprintDataForExcelGenAsync(
                         selectedItems,
                         selectedYear,
                         azureDevOpsManager.GetPbisAndBugsForExcelGenAsync));
            _excelData = xd;
        }

        private void SquadSelectorCb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SquadSelectorCb.SelectedItem is string selectedSquad)
            {
                Properties.Settings.Default.SelectedSquadForExcelGen = selectedSquad;
                Properties.Settings.Default.Save();
            }
        }

        private void YearsCB_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (YearsCB.SelectedItem is string selectedYear)
            {
                Properties.Settings.Default.SelectedYearForExcelGen = selectedYear;
                Properties.Settings.Default.Save();
            }
        }

        private void SetLastSelectedSquad()
        {
            var lastSelectedSquad = Properties.Settings.Default.SelectedSquadForExcelGen;
            if (!string.IsNullOrEmpty(lastSelectedSquad) && Squads.Contains(lastSelectedSquad))
            {
                SquadSelectorCb.SelectedItem = lastSelectedSquad;
            }
        }

        private void SetLastSelectedYear()
        {
            var lastSelectedYear = Properties.Settings.Default.SelectedYearForExcelGen;
            if (!string.IsNullOrEmpty(lastSelectedYear))
            {
                YearsCB.SelectedItem = lastSelectedYear;
            }
        }
    }
}
