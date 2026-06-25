using Newtonsoft.Json;

namespace AzureLogger.Helpers
{
    public static class CustomJsonHelper
    {
        public static T GetDeserializedJson<T>(string strJson) where T : class
        {
            return JsonConvert.DeserializeObject<T>(strJson);
        }
    }
}
