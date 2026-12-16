using System.Text.Json.Serialization;

namespace SigurManager.Models.Employees
{
    internal class Card
    {
        [JsonPropertyName("id")]
        public long? Id { get; set; }
        [JsonPropertyName("value")]
        public string? Value { get; set; }
        [JsonPropertyName("formattedValue")]
        public string? FormattedValue { get; set; }
        [JsonPropertyName("format")]
        public string? Format { get; set; }
    }

    internal class EmployeeCardBinding
    {
        [JsonPropertyName("employeeId")]
        public long? EmployeeId { get; set; }
        [JsonPropertyName("cardId")]
        public long? CardId { get; set; }
        [JsonPropertyName("format")]
        public string? Format { get; set; }
        [JsonPropertyName("startDate")]
        [JsonConverter(typeof(NullableDateTimeOffsetConverter))]
        public DateTimeOffset? StartDate { get; set; }
        [JsonPropertyName("expirationDate")]
        [JsonConverter(typeof(NullableDateTimeOffsetConverter))]
        public DateTimeOffset? ExpirationDate { get; set; }
    }

    internal record PersonnelPass(string? Number, string? Type, DateTimeOffset? Start, DateTimeOffset? End);
}
