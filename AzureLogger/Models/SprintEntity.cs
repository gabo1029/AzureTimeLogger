using System.Collections;
using Newtonsoft.Json;

namespace AzureLogger.Models
{
    [JsonObject]
    public class SprintEntity : IEnumerable
    {
        [JsonProperty("count")]
        public int Count { get; set; }
        [JsonProperty("value")]
        public List<Sprint> Sprints { get; set; }

        public List<SprintPath> SprintPaths { get; set; }

        public List<WorkItemEntity> SprintWorkItems { get; set; } = new();
        public List<string> SprintNames { get; set; } = new();

        public Dictionary<string, double> SprintLoggedHours { get; set; } = new();
        public Dictionary<string, Dictionary<string, double>> WorkItemHours { get; set; } = new();
        public IEnumerator GetEnumerator()
        {
            throw new NotImplementedException();
        }
    }

    public class SprintPath
    {
        public string Year { get; set; }
        public string Quarter { get; set; }
        public string Iteration { get; set; }
    }

    public class Sprint
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Path { get; set; }
        public Attributes Attributes { get; set; }
        public string Url { get; set; }
    }

    public class Attributes
    {
        public object StartDate { get; set; }
        public object FinishDate { get; set; }
        public string TimeFrame { get; set; }
    }

}
