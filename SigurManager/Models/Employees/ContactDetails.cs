using System.Text.Json.Serialization;

namespace SigurManager.Models.Employees
{
    internal class ContactDetails
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }

        [JsonPropertyName("preferable")]
        public bool? Preferable { get; set; }
    }
}


