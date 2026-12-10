using System.Text.Json.Serialization;

namespace SigurManager.Models.Employees
{
    internal class Location
    {
        [JsonPropertyName("zoneId")]
        public long? ZoneId { get; set; }

        [JsonPropertyName("zoneName")]
        public string? ZoneName { get; set; }

        [JsonPropertyName("entranceTime")]
        public DateTimeOffset? EntranceTime { get; set; }
    }
}


