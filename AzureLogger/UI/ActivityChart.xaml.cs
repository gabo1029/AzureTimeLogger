using AzureLogger.Logics;
using AzureLogger.Models;
using ScottPlot.WPF;
using System.Windows;
using System.Windows.Controls;
using static AzureLogger.Logics.EventAggregatorClass;


namespace AzureLogger.UI
{
    /// <summary>
    /// Interaction logic for ActivityChart.xaml
    /// </summary>
    public partial class ActivityChart : Window
    {
        private AzureDevOpsManager _azureDevOpsManager;
        private PersonDataCollection _personDataCollection;

        public ActivityChart()
        {
            InitializeComponent();
            _azureDevOpsManager = new AzureDevOpsManager();
            _personDataCollection = new PersonDataCollection();
            LoadDataForSquad();
            EventAggregator.SquadChanged += OnSquadChanged;
            DataContext = _personDataCollection;
        }

        private void OnSquadChanged(object? sender, SquadChangedEventArgs e)
        {
            ClearWindow();
            LoadDataForSquad();
        }

        private void ClearWindow()
        {
            ChartPanel.Children.Clear();
            _personDataCollection = new PersonDataCollection();
            DataContext = _personDataCollection;
        }

        private async void LoadDataForSquad()
        {
            ProgressBarActivity.Visibility = Visibility.Visible;
            ProgressBarActivity.IsIndeterminate = true;
            var sprintEntity = await _azureDevOpsManager.GetSprintDataWithWorkItemsAsync(MethodControl.ActivityChart);

            await Task.Run(async () =>
            {
                sprintEntity = await _azureDevOpsManager.GetSprintDataWithWorkItemsAsync(MethodControl.CompletedWorkChart);
                await Dispatcher.Invoke(async () =>
                {
                    var workByAssignee = await _azureDevOpsManager.GetHoursForActivityChartDataAsync(sprintEntity);

                    var personModels = workByAssignee.Select(kvp => CreatePersonModel(kvp.Key, kvp.Value)).ToList();

                    _personDataCollection.LoadData(personModels);

                    foreach (var personViewModel in _personDataCollection.Persons)
                    {
                        var personContainer = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10) };

                        AddChartToContainer(personContainer, personViewModel, ChartType.Completed);
                        AddChartToContainer(personContainer, personViewModel, ChartType.Estimated);
                        AddChartToContainer(personContainer, personViewModel, ChartType.Remaining);

                        ChartPanel.Children.Add(personContainer);
                    }

                    AdjustChartSizes(ActualWidth);
                });
            });

            ProgressBarActivity.Visibility = Visibility.Hidden;
            ProgressBarActivity.IsIndeterminate = false;
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            EventAggregator.SquadChanged -= OnSquadChanged;
        }

        private PersonModel CreatePersonModel(string name, Dictionary<string, Dictionary<string, double>> sprintData)
        {
            return new PersonModel
            {
                Name = name,
                CompletedIterations = CreateIterationDataList(sprintData, "Completed"),
                EstimatedIterations = CreateIterationDataList(sprintData, "Estimated"),
                RemainingIterations = CreateIterationDataList(sprintData, "Remaining")
            };
        }

        private List<IterationData> CreateIterationDataList(Dictionary<string, Dictionary<string, double>> sprintData, string workType)
        {
            return sprintData.Select(sprint => new IterationData
            {
                Iteration = sprint.Key,
                Development = GetWorkValue(sprint.Value, $"{workType}_Development"),
                Meeting = GetWorkValue(sprint.Value, $"{workType}_Meeting"),
                Engineering = GetWorkValue(sprint.Value, $"{workType}_Engineering"),
                Investigation = GetWorkValue(sprint.Value, $"{workType}_Investigation"),
                Testing = GetWorkValue(sprint.Value, $"{workType}_Testing"),
                Documentation = GetWorkValue(sprint.Value, $"{workType}_Documentation"),
                Deployment = GetWorkValue(sprint.Value, $"{workType}_Deployment"),
                Learning = GetWorkValue(sprint.Value, $"{workType}_Learning"),
                Vacation = GetWorkValue(sprint.Value, $"{workType}_Vacation")
            }).ToList();
        }

        private double GetWorkValue(Dictionary<string, double> workData, string key)
        {
            return workData.ContainsKey(key) ? workData[key] : 0;
        }

        private void AddChartToContainer(StackPanel container, PersonViewModel person, ChartType chartType)
        {
            var plot = new WpfPlot { Width = 400, Height = 300, Margin = new Thickness(5) };
            bool hasData = chartType switch
            {
                ChartType.Completed => person.GenerateChart(plot, null, null),
                ChartType.Estimated => person.GenerateChart(null, plot, null),
                ChartType.Remaining => person.GenerateChart(null, null, plot),
                _ => true
            };

            if (hasData)
            {
                plot.Refresh();
                container.Children.Add(plot);
            }
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            AdjustChartSizes(e.NewSize.Width);
        }

        private void AdjustChartSizes(double newWidth)
        {
            double containerWidth = newWidth - 40;
            double chartWidth = containerWidth / 3 - 20;

            foreach (StackPanel container in ChartPanel.Children)
            {
                container.Width = containerWidth;

                foreach (var child in container.Children)
                {
                    if (child is WpfPlot plot)
                    {
                        plot.Width = chartWidth;
                        plot.Refresh();
                    }
                }
            }
        }

        private enum ChartType
        {
            Completed,
            Estimated,
            Remaining
        }
    }
}
