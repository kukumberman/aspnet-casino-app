using System.Text.Json;

namespace Api.Utils
{
    public static class JsonUtility
    {
        private static JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

        public static T? Deserialize<T>(string json)
        {
            return JsonSerializer.Deserialize<T>(json, Options);
        }
    }
}
