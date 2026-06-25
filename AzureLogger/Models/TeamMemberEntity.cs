using Newtonsoft.Json;

namespace AzureLogger.Models
{
    [JsonObject]
    public class TeamMemberEntity
    {
        [JsonProperty("value")]
        public List<TeamMembers> TeamMembers { get; set; }
    }

    public class TeamMembers
    {
        [JsonProperty("identity")]
        public Identity Identity { get; set; }
    }

    public class Identity
    {
        [JsonProperty("displayName")]
        public string Name { get; set; }
    }

}
