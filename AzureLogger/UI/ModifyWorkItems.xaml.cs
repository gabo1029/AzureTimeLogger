using System.Diagnostics;
using System.Windows;
using AzureLogger.Logics;
using AzureLogger.Models;
using Timer = System.Timers.Timer;

namespace AzureLogger.UI
{
    public partial class ModifyWorkItems : Window
    {
        private Stopwatch _stopwatch;
        private Timer _timer;
        public WorkItemEntity SelectedWorkItem { get; private set; }

        public ModifyWorkItems(WorkItemEntity selectedWorkItem)
        {
            InitializeComponent();
            Activate();
            SelectedWorkItem = selectedWorkItem;
            var asd = 0;

            _stopwatch = new Stopwatch();
            _timer = new Timer(1000);
            _timer.Elapsed += Timer_Elapsed;

            LoadWorkItemDetails(SelectedWorkItem);
        }

        private void LoadWorkItemDetails(WorkItemEntity selectedWorkItem)
        {
            WorkItemIdTextBlock.Text = $"ID: {selectedWorkItem.id}";
            WorkItemTitleTextBlock.Text = $"Title: {selectedWorkItem.fields.SystemTitle}";
            WorkItemAssignedToTextBlock.Text = $"Assigned To: {(selectedWorkItem.fields.AssignedTo != null ? selectedWorkItem.fields.AssignedTo.displayName : "")}";
        }

        private void Timer_Elapsed(object sender, EventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                StopwatchTextBlock.Text = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss");
            });
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            _stopwatch.Start();
            _timer.Start();
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            
            _stopwatch.Stop();
            _timer.Stop();

            SaveElapsedTimeToAzureDevOps(_stopwatch.Elapsed);

            _stopwatch = new Stopwatch();
            StopwatchTextBlock.Text = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss");
        }

        private void SaveElapsedTimeToAzureDevOps(TimeSpan elapsedTime)
        {
            var elapsedTimeInHour = Math.Round(elapsedTime.TotalHours, 2);
            if (SelectedWorkItem.fields.CustomEstimatedWork > 0)
            {
                if (SelectedWorkItem.fields.CustomEstimatedWork > SelectedWorkItem.fields.CompletedWork)
                {
                    SelectedWorkItem.fields.MicrosoftVSTSSchedulingRemainingWork = SelectedWorkItem.fields.CustomEstimatedWork - SelectedWorkItem.fields.CompletedWork;
                }
                else
                {
                    SelectedWorkItem.fields.MicrosoftVSTSSchedulingRemainingWork = 0;
                }

                if (SelectedWorkItem.fields.MicrosoftVSTSSchedulingRemainingWork - elapsedTimeInHour < 0)
                {
                    SelectedWorkItem.fields.MicrosoftVSTSSchedulingRemainingWork = 0;
                }
                else
                {
                    SelectedWorkItem.fields.MicrosoftVSTSSchedulingRemainingWork -= elapsedTimeInHour;
                }
            }
            SelectedWorkItem.fields.CompletedWork += elapsedTimeInHour;
            var azureDevOpsManager = new AzureDevOpsManager();
            azureDevOpsManager.UpdateWorkItem(SelectedWorkItem);
        }
    }
}
