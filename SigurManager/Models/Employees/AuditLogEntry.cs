using System.Text.Json.Serialization;

namespace SigurManager.Models.Employees
{
    internal class AuditLogEntry
    {
        [JsonPropertyName("operatorLogin")]
        public string? OperatorLogin { get; set; }

        [JsonPropertyName("action")]
        public string? Action { get; set; }

        [JsonPropertyName("objectId")]
        public int? ObjectId { get; set; }

        [JsonPropertyName("objectType")]
        public string? ObjectType { get; set; }
    }
}
