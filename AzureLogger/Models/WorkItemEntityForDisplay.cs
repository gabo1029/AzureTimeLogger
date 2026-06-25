namespace AzureLogger.Models
{

    public class WorkItemEntityForDisplay
    {
        public int Id { get; set; }
        public string SystemTitle { get; set; }
        public string SystemWorkItemType { get; set; }
        public double CustomEstimatedWork { get; set; }
        public double RemainingWork { get; set; }
        public double CompletedWork { get; set; }
        public string AssignedTo { get; set; }
        public string State { get; set; }
        public List<WorkItemEntityForDisplay> Tasks { get; set; } = new();
    }
}
