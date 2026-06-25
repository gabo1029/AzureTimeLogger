using System.Collections.ObjectModel;

namespace AzureLogger.Models
{
    public class MainViewModel
    {
        public ObservableCollection<PbiModel> PBIs { get; set; }
    }
}
