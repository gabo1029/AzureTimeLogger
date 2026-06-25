namespace AzureLogger.Models
{

    public class WorkItemRelationsEntity
    {
        public List<WorkItemRelation> WorkItemRelations { get; set; }
        public string Url { get; set; }
        public WokrItemLinks Links { get; set; }
    }

    public class WokrItemLinks
    {
        public WorkItemSelf Self { get; set; }
        public WorkItemProject Project { get; set; }
        public WorkItemTeam Team { get; set; }
        public Teamiteration TeamIteration { get; set; }
    }

    public class WorkItemSelf
    {
        public string Href { get; set; }
    }

    public class WorkItemProject
    {
        public string Href { get; set; }
    }

    public class WorkItemTeam
    {
        public string Href { get; set; }
    }

    public class Teamiteration
    {
        public string Href { get; set; }
    }

    public class WorkItemRelation
    {
        public object Rel { get; set; }
        public object Source { get; set; }
        public Target Target { get; set; }
    }

    public class Target
    {
        public int Id { get; set; }
        public string Url { get; set; }
    }

}
