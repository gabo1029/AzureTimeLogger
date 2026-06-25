namespace AzureLogger.Logics
{
    public class WorkItem
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime EstimatedWork { get; set; }
        public DateTime CompletedWork { get; set; }
        public string State { get; set; }
    }
}
