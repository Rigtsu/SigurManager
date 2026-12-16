using System.Text.Json.Serialization;

namespace SigurManager.Models.Employees
{
    internal class Employee
    {
        [JsonPropertyName("id")]
        public long? Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("departmentId")]
        public long? DepartmentId { get; set; }

        [JsonPropertyName("departmentName")]
        public string? DepartmentName { get; set; }

        [JsonPropertyName("positionId")]
        public long? PositionId { get; set; }

        [JsonPropertyName("positionName")]
        public string? PositionName { get; set; }

        [JsonPropertyName("vehicles")]
        public List<Vehicle>? Vehicles { get; set; }

        [JsonPropertyName("photo")]
        public string? Photo { get; set; }

        [JsonPropertyName("contactDetails")]
        public List<ContactDetails>? ContactDetails { get; set; }

        [JsonPropertyName("isBlocked")]
        public bool? IsBlocked { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("tabId")]
        public string? TabId { get; set; }

        [JsonPropertyName("location")]
        public Location? Location { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("verificationPin")]
        public string? VerificationPin { get; set; }

        [JsonPropertyName("accessStartTime")]
        public DateTimeOffset? AccessStartTime { get; set; }

        [JsonPropertyName("accessEndTime")]
        public DateTimeOffset? AccessEndTime { get; set; }

        [JsonPropertyName("identifiers")]
        public List<Identifiers>? Identifiers { get; set; }

        [JsonPropertyName("isGlobal")]
        public bool? IsGlobal { get; set; }
    }
}


