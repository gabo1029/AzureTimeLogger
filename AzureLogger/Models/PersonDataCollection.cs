using System.Collections.ObjectModel;

namespace AzureLogger.Models
{
    class PersonDataCollection
    {
        public ObservableCollection<PersonViewModel> Persons { get; set; }

        public PersonDataCollection()
        {
            Persons = new ObservableCollection<PersonViewModel>();
        }

        public void LoadData(List<PersonModel> personModels)
        {
            foreach (var person in personModels)
            {
                Persons.Add(new PersonViewModel(
                    person.Name,
                    person.CompletedIterations.Select(d => (d.Iteration, d.Engineering, d.Development, d.Meeting, d.Investigation, d.Documentation, d.Testing, d.Deployment, d.Learning, d.Vacation)).ToList(),
                    person.EstimatedIterations.Select(d => (d.Iteration, d.Engineering, d.Development, d.Meeting, d.Investigation, d.Documentation, d.Testing, d.Deployment, d.Learning, d.Vacation)).ToList(),
                    person.RemainingIterations.Select(d => (d.Iteration, d.Engineering, d.Development, d.Meeting, d.Investigation, d.Documentation, d.Testing, d.Deployment, d.Learning, d.Vacation)).ToList()
                ));
            }
        }
    }

    public class PersonModel
    {
        public string Name { get; set; }
        public List<IterationData> CompletedIterations { get; set; }
        public List<IterationData> EstimatedIterations { get; set; }
        public List<IterationData> RemainingIterations { get; set; }
    }

    public class IterationData
    {
        public string Iteration { get; set; }
        public double Engineering { get; set; }
        public double Development { get; set; }
        public double Meeting { get; set; }
        public double Investigation { get; set; }
        public double Testing { get; set; }
        public double Documentation { get; set; }
        public double Deployment { get; set; }
        public double Learning { get; set; }
        public double Vacation { get; set; }
    }
}

