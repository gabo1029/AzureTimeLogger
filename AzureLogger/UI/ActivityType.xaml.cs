using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using AzureLogger.Logics;
using AzureLogger.Models;
using static AzureLogger.Logics.EventAggregatorClass;

namespace AzureLogger.UI
{
    public partial class ActivityWindow
    {
        private ObservableCollection<PbiModel> _sprintData;

        public ActivityWindow()
        {
            InitializeComponent();
            ActivityTypeDD.ItemsSource = new List<string> {"Grouped", "Ungrouped"};
            if ((string)ActivityTypeDD.SelectedValue == null)
            {
                ActivityTypeDD.SelectedItem = "Grouped";
            }

            LoadWorkItemsAsync();
            EventAggregator.SquadChanged += OnSquadChanged;
        }

        private void OnSquadChanged(object? sender, SquadChangedEventArgs e)
        {
            LoadWorkItemsAsync();
        }

        private async void LoadWorkItemsAsync()
        {
            var azureDevOpsManager = new AzureDevOpsManager();
            _sprintData = new ObservableCollection<PbiModel>();

            ProgressBar.Visibility = Visibility.Visible;
            ProgressBar.IsIndeterminate = true;

            if ((string)ActivityTypeDD.SelectedItem == "Grouped")
            {
                _sprintData = await Task.Run(() => azureDevOpsManager.GetSprintDataAsync(
                                  azureDevOpsManager.GetGroupedPbisAndBugsAsync));
            }
            else if (((string)ActivityTypeDD.SelectedItem == "Ungrouped"))
            {
                _sprintData = await Task.Run(() => azureDevOpsManager.GetSprintDataAsync(
                                  azureDevOpsManager.GetUngroupedPbisAndBugsAsync));
            }

            IOrderedEnumerable<PbiModel> sprintData = _sprintData.OrderByDescending(x => x.Title);
            DataContext = new MainViewModel() { PBIs = new ObservableCollection<PbiModel>(sprintData) };

            ProgressBar.IsIndeterminate = false;
            ProgressBar.Visibility = Visibility.Collapsed;

        }

        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            LoadWorkItemsAsync();
        }

        private void ActivityTypeDD_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadWorkItemsAsync();
        }
    }
}
