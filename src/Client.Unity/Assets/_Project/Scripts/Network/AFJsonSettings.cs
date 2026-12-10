using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace AF.Client.Network
{
    public static class AFJsonSettings
    {
        public static JsonSerializerSettings Create()
        {
            var settings = new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                DateTimeZoneHandling = DateTimeZoneHandling.Utc,
                NullValueHandling = NullValueHandling.Ignore
            };
            settings.Converters.Add(new StringEnumConverter());
            return settings;
        }

        public static readonly JsonSerializerSettings Default = Create();

        public static string Serialize<T>(T value) => JsonConvert.SerializeObject(value, Default);

        public static T Deserialize<T>(string json) => JsonConvert.DeserializeObject<T>(json, Default);
    }
}
