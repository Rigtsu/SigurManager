using System.Text.Json.Serialization;

namespace SigurManager.Models.Departments
{
    internal class Department
    {
        [JsonPropertyName("id")]
        public long? Id { get; set; }

        [JsonPropertyName("parentId")]
        public long? ParentId { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }
}
