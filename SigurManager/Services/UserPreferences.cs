using System.IO;
using System.Text.Json;

namespace SigurManager.Services
{
    public class UserPreferences
    {
        public string? ServerUrl { get; set; }
        public bool OpenReportAfterSave { get; set; } = true;
        public bool DeleteReportAfterClose { get; set; }
        public bool RememberReportOptions { get; set; } = true;
        public Dictionary<string, string> ReportFolders { get; set; } = new();
        public bool ShortenNames { get; set; }
        public bool IncludeDescription { get; set; }
        public bool IncludeAccessPoints { get; set; }
        public bool DepartmentHierarchy { get; set; }
        public List<ReportHistoryEntry> ReportHistory { get; set; } = new();
    }

    public class ReportHistoryEntry
    {
        public string FilePath { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public override string ToString() => CreatedAt.ToString("dd.MM.yyyy HH:mm") + "  " + FilePath;
    }

    public class UserPreferencesStore
    {
        private readonly string _path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SigurManager", "preferences.json");

        public UserPreferences Settings { get; }

        public UserPreferencesStore()
        {
            try
            {
                Settings = File.Exists(_path)
                    ? JsonSerializer.Deserialize<UserPreferences>(File.ReadAllText(_path)) ?? new()
                    : new();
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                Settings = new();
            }
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            string temporaryPath = _path + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(Settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporaryPath, _path, true);
        }
    }
}
