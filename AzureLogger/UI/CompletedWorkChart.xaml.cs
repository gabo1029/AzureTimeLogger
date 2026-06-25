using System.Windows;
using AzureLogger.Logics;
using AzureLogger.Models;
using System.Windows.Controls;
using System.Windows.Media;
using OxyPlot.Series;
using OxyPlot;
using static System.Windows.HorizontalAlignment;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using VerticalAlignment = System.Windows.VerticalAlignment;
using static AzureLogger.Logics.EventAggregatorClass;

namespace AzureLogger.UI
{
    public partial class CompletedWorkChart : Window
    {
        private Grid _loadingGrid;
        private SprintEntity _sprintEntity;
        public CompletedWorkChart()
        {
            InitializeComponent();
            ShowLoadingScreen();
            Activate();
            LoadDataForSquad();
            EventAggregator.SquadChanged += OnSquadChanged;
        }

        private void OnSquadChanged(object? sender, SquadChangedEventArgs e)
        {
            LoadDataForSquad();
        }

        private void LoadDataForSquad()
        {
            var azureDevOpsManager = new AzureDevOpsManager();
            Task.Run(async () =>
            {
                _sprintEntity = await azureDevOpsManager.GetSprintDataWithWorkItemsAsync(MethodControl.CompletedWorkChart);
                Dispatcher.Invoke(() =>
                {
                    LoadPieChartData();
                    HideLoadingScreen();
                });
            });
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            EventAggregator.SquadChanged -= OnSquadChanged;
        }

        private void ShowLoadingScreen()
        {
            _loadingGrid = new Grid
            {
                Background = new SolidColorBrush(Colors.Gray) { Opacity = 0.5 },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            var loadingText = new TextBlock
            {
                Text = "Loading...",
                Foreground = new SolidColorBrush(Colors.White),
                FontSize = 24,
                HorizontalAlignment = Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _loadingGrid.Children.Add(loadingText);
            MainGrid.Children.Add(_loadingGrid);
        }

        private void HideLoadingScreen()
        {
            if (_loadingGrid != null)
            {
                MainGrid.Children.Remove(_loadingGrid);
            }
        }

        private void LoadPieChartData()
        {
            var model = new PlotModel { Title = "Completed Work" };
            var pieSeries = new PieSeries
            {
                StrokeThickness = 2.0,
                InsideLabelPosition = 0.5,
                AngleSpan = 360,
                StartAngle = 0,
                OutsideLabelFormat = "{0}h : {1}",
                InsideLabelFormat = null,
                FontSize = 12,
                TextColor = OxyColors.Black,
                Diameter = 0.9,
                InnerDiameter = 0.0,
            };

            if (_sprintEntity != null)
            {
                foreach (var dict in _sprintEntity.SprintLoggedHours)
                {
                    if (dict.Value > 0)
                    {
                        pieSeries.Slices.Add(new PieSlice(dict.Key, Math.Round(dict.Value, 2))
                        {
                            IsExploded = false
                        });
                    }
                }
            }

            model.Series.Add(pieSeries);
            PieChart.Model = model;
        }
    }
}
