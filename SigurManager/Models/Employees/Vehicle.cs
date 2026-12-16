using System.Text.Json.Serialization;

namespace SigurManager.Models.Employees
{
    internal class Vehicle
    {
        [JsonPropertyName("id")]
        public long? Id { get; set; }

        [JsonPropertyName("lpNumber")]
        public string? LpNumber { get; set; }

        [JsonPropertyName("verificationPin")]
        public string? VerificationPin { get; set; }
    }
}


