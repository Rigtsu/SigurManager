using System.Text.Json.Serialization;

namespace SigurManager.Models.Employees
{
    internal class Identifiers
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("format")]
        public string? Format { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }

        [JsonPropertyName("formattedValue")]
        public string? FormattedValue { get; set; }

        [JsonPropertyName("encodedValue")]
        public string? EncodedValue { get; set; }

        [JsonPropertyName("image")]
        public string? Image { get; set; }

        [JsonPropertyName("startTime")]
        [JsonConverter(typeof(NullableDateTimeOffsetConverter))]
        public DateTimeOffset? StartTime { get; set; }

        [JsonPropertyName("expirationTime")]
        [JsonConverter(typeof(NullableDateTimeOffsetConverter))]
        public DateTimeOffset? ExpirationTime { get; set; }
    }
}


