using System.Text.Json.Serialization;

namespace SigurManager.Models.AccessPoints
{
    internal class EmployeeAccessPointBinding
    {
        [JsonPropertyName("employeeId")]
        public long? EmployeeId { get; set; }

        [JsonPropertyName("accessPointId")]
        public long? AccessPointId { get; set; }
    }
}
