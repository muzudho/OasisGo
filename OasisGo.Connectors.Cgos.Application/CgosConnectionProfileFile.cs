namespace OasisGo.Connectors.Cgos.Application;

using System.Text.Json;
using GameOasis.Shared.GameRecords;
using GameOasis.Shared.Settings;

/// <summary>CGOS owns its persistent connection destinations and first-use defaults.</summary>
public sealed class CgosConnectionProfileFile(string dataRoot) : ICgosConnectionProfileStore
{
    private readonly JsonSettingsFile<List<CgosConnectionProfile>> _file = new(
        Path.Combine(dataRoot, "OasisGo", "cgos-connections.local.json"),
        () => (JsonSettingsFile<List<CgosConnectionProfile>>.ReadLegacy(Path.Combine(dataRoot, "application-settings.json"), "CgosConnections")
            ?? CreateDefaults()).Where(profile => !string.IsNullOrWhiteSpace(profile.Host)).Select(CgosConnectionProfilePolicy.Normalize).ToList());

    public static CgosConnectionProfileFile OpenDefault() => new(GameRecordStorage.DataRoot);
    public string ListPath => _file.PathName;
    public IReadOnlyList<CgosConnectionProfile> Load() => _file.Load();
    public void Save(IEnumerable<CgosConnectionProfile> profiles) => _file.Save(profiles.ToList());

    private static List<CgosConnectionProfile> CreateDefaults()
    {
        using var stream = typeof(CgosConnectionProfileFile).Assembly.GetManifestResourceStream(
            "OasisGo.Connectors.Cgos.Application.Defaults.cgos-connections.json")
            ?? throw new InvalidDataException("Missing CGOS connection defaults.");
        return JsonSerializer.Deserialize<List<CgosConnectionProfile>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("Invalid CGOS connection defaults.");
    }
}
