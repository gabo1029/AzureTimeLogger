using System.Collections.ObjectModel;
using System.ComponentModel;

namespace AzureLogger.Models
{
    public class TaskModel
    {
        public string Name { get; set; }
        public string Activity { get; set; }
        public double Hours { get; set; }
        public double TotalHour { get; set; }
    }

    public class ActivityPercentage
    {
        public string ActivityName { get; set; }
        public double Percentage { get; set; }
        public double Hours { get; set; }
    }

    public class PbiModel : INotifyPropertyChanged
    {
        public string Title { get; set; }
        public ObservableCollection<TaskModel> Tasks { get; set; }
        public string TotalHours => Math.Round(Tasks?.Sum(t => t.Hours) ?? 0, 1) + " h";

        public ObservableCollection<ActivityPercentage> ActivityPercentages
        {
            get
            {
                if (Tasks == null || !Tasks.Any())
                    return new ObservableCollection<ActivityPercentage>();

                var totalHours = Tasks.Sum(t => t.Hours);
                
                var activityPercentages = Tasks
                    .GroupBy(t => t.Activity)
                    .Select(g => new ActivityPercentage
                    {
                        ActivityName = g.Key,
                        Percentage = totalHours > 0 ? (g.Sum(t => t.Hours) / totalHours) * 100 : 0,
                        Hours = (g.Sum(t => t.Hours))
                    })
                    .OrderByDescending(a => a.Percentage)
                    .ToList();

                return new ObservableCollection<ActivityPercentage>(activityPercentages);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

}
