using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using AzureLogger.Logics;
using AzureLogger.Models;
using static AzureLogger.Logics.EventAggregatorClass;

namespace AzureLogger.UI
{
    public partial class WorkItemList : Window, INotifyPropertyChanged
    {
        public SprintEntity _sprintEntity;
        private List<SprintPath> _sprintPaths;
        private WorkItemEntity _selectedWorkItem;
        private ObservableCollection<string> _years;
        private ObservableCollection<string> _iterations;
        private ObservableCollection<string> _teamMembers { get; set; }
        private bool _isCurrentIteration;
        public ObservableCollection<string> Squads { get; set; }
        public ObservableCollection<string> Quarters { get; set; }
        

        public bool IsCurrentIteration
        {
            get => _isCurrentIteration;
            set
            {
                _isCurrentIteration = value;
                OnPropertyChanged(nameof(IsCurrentIteration));
            }
        }

        public ObservableCollection<string> Years
        {
            get => _years;
            set
            {
                _years = value;
                OnPropertyChanged(nameof(Years));
            }
        }

        public ObservableCollection<string> Iterations
        {
            get => _iterations;
            set
            {
                _iterations = value;
                OnPropertyChanged(nameof(Iterations));
            }
        }

        public ObservableCollection<string> TeamMembers
        {
            get => _teamMembers;
            set
            {
                _teamMembers = value;
                OnPropertyChanged(nameof(TeamMembers));
            }
        }

        public WorkItemList()
        {
            InitializeComponent();

            Squads = new ObservableCollection<string>();
            Years = new ObservableCollection<string>();
            Quarters = new ObservableCollection<string>();
            Iterations = new ObservableCollection<string>();
            DataContext = this;
            
            LoadSquads();
            SetLastSelectedSquad();
            SetLastSelectedYear();
            SetLastSelectedQuarter();
            LoadIterations();
            SetLastSelectedIteration();
            SetLastSelectedAssignedTo();
            SetCurrentIteration();
            LoadQuarters();

            ReloadBtn.IsEnabled = SquadSelectorCb.SelectedItem != null;

            var pat = string.Empty;
            try
            {
                pat = SecureStorage.LoadPat();
            }
            catch (FileNotFoundException)
            {
                MessageBox.Show("PAT not provided. Redirecting to the settings.", "Info", MessageBoxButton.OK, MessageBoxImage.Warning);
                var tokenWindow = new TokenInputWindow();
                tokenWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred while loading the token: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            var lastSelectedSquad = Properties.Settings.Default.LastSelectedSquad;
            if (!string.IsNullOrEmpty(lastSelectedSquad))
            {
                EventAggregator.PublishSquadChanged(lastSelectedSquad);
            }
        }


        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private bool EnableComboBox(ComboBox combobox)
        {
            return combobox.SelectedItem != null;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            SetLastSelectedSquad();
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

        private void LoadQuarters()
        {
            Quarters.Add("Q1");
            Quarters.Add("Q2");
            Quarters.Add("Q3");
            Quarters.Add("Q4");
        }



        private void SetLastSelectedSquad()
        {
            var lastSelectedSquad = Properties.Settings.Default.LastSelectedSquad;
            if (!string.IsNullOrEmpty(lastSelectedSquad) && Squads.Contains(lastSelectedSquad))
            {
                SquadSelectorCb.SelectedItem = lastSelectedSquad;
                EventAggregator.PublishSquadChanged(lastSelectedSquad);
            }
        }

        private void SetLastSelectedYear()
        {
            var lastSelectedYear = Properties.Settings.Default.SelectedYear;
            if (!string.IsNullOrEmpty(lastSelectedYear))
            {
                YearSelectorCb.SelectedItem = lastSelectedYear;
                EventAggregator.PublishSquadChanged(lastSelectedYear);
            }
        }

        private void SetLastSelectedQuarter()
        {
            var lastSelectedQuarter = Properties.Settings.Default.SelectedQuarter;
            if (!string.IsNullOrEmpty(lastSelectedQuarter))
            {
                QuarterSelectorCb.SelectedItem = lastSelectedQuarter;
                EventAggregator.PublishSquadChanged(lastSelectedQuarter);
            }
        }

        private void SetLastSelectedIteration()
        {
            var lastSelectedIteration = Properties.Settings.Default.SelectedIteration;
            if (!string.IsNullOrEmpty(lastSelectedIteration))
            {
                IterationSelectorCb.SelectedItem = lastSelectedIteration;
                EventAggregator.PublishSquadChanged(lastSelectedIteration);
            }
        }

        private void SetLastSelectedAssignedTo()
        {
            var lastSelectedAssignedTo = Properties.Settings.Default.SelectedAssignedTo;
            if (!string.IsNullOrEmpty(lastSelectedAssignedTo))
            {
                AssignedToCb.SelectedItem = lastSelectedAssignedTo;
                EventAggregator.PublishSquadChanged(lastSelectedAssignedTo);
            }
        }

        private void SetCurrentIteration()
        {
            IsCurrentIteration = Properties.Settings.Default.IsCurrentIteration;
            EventAggregator.PublishSquadChanged(IsCurrentIteration ? "true" : "false");
        }

        private async void SquadSelectorCb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SquadSelectorCb.SelectedItem is string selectedSquad)
            {
                ReloadBtn.IsEnabled = true;
                AssignedToCb.IsEnabled = true;
                YearSelectorCb.IsEnabled = true;
                ClearAssignedToCbBtn.IsEnabled = true;
                CurrentIterationCb.IsEnabled = true;
                Properties.Settings.Default.LastSelectedSquad = selectedSquad;
                Properties.Settings.Default.Save();
                EventAggregator.PublishSquadChanged(selectedSquad);
                var azureDevOpsManager = new AzureDevOpsManager();
                
                TeamMembers = await Task.Run(() => azureDevOpsManager.GetTeamMembers());
                _sprintEntity = await Task.Run(() => azureDevOpsManager.GetAllSprint());
                _sprintPaths = _sprintEntity.SprintPaths;
                var years = _sprintPaths
                    .Select(x => x.Year)
                    .ToList();

                Years = new ObservableCollection<string>(years.Distinct());
                
                if (SquadSelectorCb.SelectedItem != null && YearSelectorCb.SelectedItem != null && QuarterSelectorCb.SelectedItem != null && IterationSelectorCb.SelectedItem != null)
                {
                    LoadWorkItemsAsync();
                }

            }
        }

        private async void LoadWorkItemsAsync()
        {
            ProgressBar.Visibility = Visibility.Visible;
            ProgressBar.IsIndeterminate = true;
            CompletedWorkChartBtn.IsEnabled = false;
            ActivityHoursBtn.IsEnabled = false;
            ActivityChartBtn.IsEnabled = false;
            ExportActivityBtn.IsEnabled = false;
            CurrentIterationCb.IsEnabled = false;
            IterationSelectorCb.IsEnabled = false;
            QuarterSelectorCb.IsEnabled = false;
            YearSelectorCb.IsEnabled = false;
            SquadSelectorCb.IsEnabled = false;
            ReloadBtn.IsEnabled = false;
            AssignedToCb.IsEnabled = false;
            ReloadBtn.IsEnabled = false;
            var azureDevOpsManager = new AzureDevOpsManager();
            _sprintEntity = await Task.Run(() => azureDevOpsManager.GetSprintDataWithWorkItemsAsync(MethodControl.WorkItemList));
            var display = CreateDisplayList(_sprintEntity, AssignedToCb.SelectedItem == null ? "" : AssignedToCb.SelectedItem.ToString());
            WorkItemsDataGrid.ItemsSource = display;
            ProgressBar.IsIndeterminate = false;
            ProgressBar.Visibility = Visibility.Collapsed;
            CompletedWorkChartBtn.IsEnabled = true;
            ActivityHoursBtn.IsEnabled = true;
            ActivityChartBtn.IsEnabled = true;
            ExportActivityBtn.IsEnabled = true;
            CurrentIterationCb.IsEnabled = true;
            AssignedToCb.IsEnabled = true;
            ReloadBtn.IsEnabled = true;
            if (!(bool)CurrentIterationCb.IsChecked!)
            {
                IterationSelectorCb.IsEnabled = true;
                QuarterSelectorCb.IsEnabled = true;
                YearSelectorCb.IsEnabled = true;
            }
            SquadSelectorCb.IsEnabled = true;
            ReloadBtn.IsEnabled = true;
        }

        private void WorkItemsDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            //var modifyWorkItemsWindow = new ModifyWorkItems();
            //modifyWorkItemsWindow.Show();
        }

        private void TasksDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {

            if (sender is DataGrid dataGrid && dataGrid.SelectedItem is WorkItemEntityForDisplay selectedTask)
            {
                _selectedWorkItem = FindWorkItemById(selectedTask.Id, _sprintEntity.SprintWorkItems);

                var modifyWorkItemsWindow = new ModifyWorkItems(_selectedWorkItem);
                modifyWorkItemsWindow.Show();
            }
        }

        private WorkItemEntityForDisplay CreateWorkItemEntityForDisplay(WorkItemEntity workItemEntity)
        {
            var displayTasks = new List<WorkItemEntityForDisplay>();

            foreach (var workItemEntityTasks in workItemEntity.Tasks)
            {
                displayTasks.Add(new WorkItemEntityForDisplay
                {
                    Id = workItemEntityTasks.id,
                    SystemTitle = workItemEntityTasks.fields.SystemTitle,
                    SystemWorkItemType = workItemEntityTasks.fields.SystemWorkItemType,
                    CustomEstimatedWork = workItemEntityTasks.fields.CustomEstimatedWork,
                    RemainingWork = workItemEntityTasks.fields.MicrosoftVSTSSchedulingRemainingWork,
                    CompletedWork = workItemEntityTasks.fields.CompletedWork,
                    State = workItemEntityTasks.fields.SystemState,
                    AssignedTo = workItemEntityTasks.fields.AssignedTo != null ? workItemEntityTasks.fields.AssignedTo.displayName : string.Empty,
                });
            }

            return new WorkItemEntityForDisplay
            {
                Id = workItemEntity.id,
                SystemTitle = workItemEntity.fields.SystemTitle,
                SystemWorkItemType = workItemEntity.fields.SystemWorkItemType,
                CustomEstimatedWork = workItemEntity.fields.CustomEstimatedWork,
                RemainingWork = workItemEntity.fields.MicrosoftVSTSSchedulingRemainingWork,
                CompletedWork = workItemEntity.fields.CompletedWork,
                State = workItemEntity.fields.SystemState,
                AssignedTo = workItemEntity.fields.AssignedTo != null ? workItemEntity.fields.AssignedTo.displayName: "",
                Tasks = displayTasks
            };
        }

        private List<WorkItemEntityForDisplay> CreateDisplayList(SprintEntity sprintEntity, string selectedAssignedTo)
        {
            var display = new List<WorkItemEntityForDisplay>();

            if (sprintEntity != null)
            {
                foreach (var workItemEntity in sprintEntity.SprintWorkItems)
                {
                    if (string.IsNullOrEmpty(selectedAssignedTo))
                    {
                        display.Add(CreateWorkItemEntityForDisplay(workItemEntity));
                    }
                    else
                    {
                        bool isAssignedToSelectedPerson = workItemEntity.fields.AssignedTo?.displayName == selectedAssignedTo;

                        var assignedTasks = workItemEntity.Tasks
                            .Where(task => task.fields.AssignedTo?.displayName == selectedAssignedTo)
                            .ToList();

                        if (isAssignedToSelectedPerson || assignedTasks.Any())
                        {
                            var displayItem = CreateWorkItemEntityForDisplay(workItemEntity);

                            displayItem.Tasks = displayItem.Tasks
                                .Where(task => task.AssignedTo == selectedAssignedTo)
                                .ToList();

                            display.Add(displayItem);
                        }
                    }
                }
            }

            return display;
        }

        private void CompletedWorkChartMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var completedWorkChart = new CompletedWorkChart();
            completedWorkChart.Show();
        }

        public WorkItemEntity FindWorkItemById(int id, List<WorkItemEntity> workItems)
        {
            foreach (var workItem in workItems)
            {
                if (workItem.id == id)
                {
                    return workItem;
                }

                var foundTask = FindWorkItemById(id, workItem.Tasks);
                if (foundTask != null)
                {
                    return foundTask;
                }
            }
            return null;
        }

        private void ReloadWorkItems(object sender, RoutedEventArgs e)
        {
            LoadWorkItemsAsync();
        }

        private void ActivityHoursMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var activityWindow = new ActivityWindow();
            activityWindow.Show();
        }

        private void LoadIterations()
        {
            if (QuarterSelectorCb.SelectedItem != null && YearSelectorCb.SelectedItem != null)
            {
                var selectedQuarter = (string)QuarterSelectorCb.SelectedItem;
                var selectedYear = (string)YearSelectorCb.SelectedItem;

                var iterations = _sprintPaths
                    .Where(x => x.Quarter == selectedQuarter && x.Year == selectedYear)
                    .Select(x => x.Iteration)
                    .ToList();

                Iterations = new ObservableCollection<string>(iterations);
            }
        }

        private void YearSelectorCb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadIterations();
            if (YearSelectorCb.SelectedItem is string selectedYear)
            {
                Properties.Settings.Default.SelectedYear = selectedYear;
                Properties.Settings.Default.Save();
                EventAggregator.PublishSquadChanged(selectedYear);
            }

            if (QuarterSelectorCb.SelectedItem != null && IterationSelectorCb.SelectedItem != null)
            {
                LoadWorkItemsAsync();
            }

            QuarterSelectorCb.IsEnabled = EnableComboBox(YearSelectorCb);
        }

        private void QuarterSelectorCb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadIterations();
            if (QuarterSelectorCb.SelectedItem is string selectedQuarter)
            {
                Properties.Settings.Default.SelectedQuarter = selectedQuarter;
                Properties.Settings.Default.Save();
                EventAggregator.PublishSquadChanged(selectedQuarter);
            }
            IterationSelectorCb.IsEnabled = EnableComboBox(QuarterSelectorCb);

            if (IterationSelectorCb.SelectedItem != null)
            {
                LoadWorkItemsAsync();
            }
        }

        private void IterationSelectorCb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadIterations();
            if (IterationSelectorCb.SelectedItem is string selectedIteration)
            {
                Properties.Settings.Default.SelectedIteration = selectedIteration;
                Properties.Settings.Default.Save();
                EventAggregator.PublishSquadChanged(selectedIteration);
            }
            LoadWorkItemsAsync();
        }

        private void CurrentIterationCb_Checked(object sender, RoutedEventArgs e)
        {
            
            YearSelectorCb.IsEnabled = false;
            QuarterSelectorCb.IsEnabled = false;
            IterationSelectorCb.IsEnabled = false;
            Properties.Settings.Default.IsCurrentIteration = true;
            Properties.Settings.Default.Save();
            EventAggregator.PublishSquadChanged("true");
            LoadWorkItemsAsync();
        }

        private void CurrentIterationCb_Unchecked(object sender, RoutedEventArgs e)
        {
            Properties.Settings.Default.IsCurrentIteration = false;
            Properties.Settings.Default.Save();
            YearSelectorCb.IsEnabled = true;
            EventAggregator.PublishSquadChanged("false");

            if (YearSelectorCb.SelectedItem != null)
            {
                QuarterSelectorCb.IsEnabled = true;
            }
            
            if (QuarterSelectorCb.SelectedItem != null)
            {
                IterationSelectorCb.IsEnabled = true;
            }

            LoadWorkItemsAsync();
        }

        private void ExportActivityBtn_Click(object sender, RoutedEventArgs e)
        {
            var exportActivityWindow = new ExportActivity();
            exportActivityWindow.Show();
        }

        private void AssignedToCb_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
                var selectedAssignedTo = AssignedToCb.SelectedItem == null ? "" : AssignedToCb.SelectedItem.ToString();
                Properties.Settings.Default.SelectedAssignedTo = selectedAssignedTo;
                Properties.Settings.Default.Save();
                EventAggregator.PublishSquadChanged(selectedAssignedTo);
                if (IterationSelectorCb.SelectedItem != null || CurrentIterationCb.IsEnabled)
                {
                    LoadWorkItemsAsync();
                }
        }

        private void ClearAssignedToCb_Click(object sender, RoutedEventArgs e)
        {
            AssignedToCb.SelectedItem = null;
            if (IterationSelectorCb.SelectedItem != null || CurrentIterationCb.IsEnabled)
            {
                LoadWorkItemsAsync();
            }
        }

        private void ActivityChartBtn_Click(object sender, RoutedEventArgs e)
        {
            var activityChartWindow = new ActivityChart();
            activityChartWindow.Show();
        }
    }
}
