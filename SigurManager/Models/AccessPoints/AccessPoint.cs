using System.Text.Json.Serialization;

namespace SigurManager.Models.AccessPoints
{
    internal class AccessPoint
    {
        [JsonPropertyName("id")]
        public long? Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("folderId")]
        public long? FolderId { get; set; }

        [JsonPropertyName("linkType")]
        public string? LinkType { get; set; }
    }
}
