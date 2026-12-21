namespace OasisGo.TournamentRules;

using System.Text.Json;
using GameOasis.Shared.GameRecords;

/// <summary>Owns the Go tournament list independently of the lobby settings file.</summary>
public sealed class GoTournamentRulesFile(string dataRoot)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _legacyPath = Path.Combine(dataRoot, "application-settings.json");
    public string PathName { get; } = Path.Combine(dataRoot, "OasisGo", "tournament-rules.local.json");

    public static GoTournamentRulesFile OpenDefault() => new(GameRecordStorage.DataRoot);

    public GoTournamentRuleCatalog CreateCatalog() => new(Load, Save, PathName);

    public IReadOnlyList<TournamentRules> Load()
    {
        if (!File.Exists(PathName))
        {
            var initial = ReadLegacy() ?? GoTournamentRuleDefaults.Create();
            try { Write(initial, overwrite: false); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                if (!File.Exists(PathName)) return initial;
                throw;
            }
        }
        return JsonSerializer.Deserialize<List<TournamentRules>>(File.ReadAllText(PathName), Json)
            is { Count: > 0 } rules ? rules : throw new InvalidDataException("囲碁の大会ルールがありません。");
    }

    public void Save(IReadOnlyList<TournamentRules> rules)
    {
        if (rules.Count == 0) throw new ArgumentException("大会ルールを少なくとも１件残してください。", nameof(rules));
        Write(rules, overwrite: true);
    }

    private List<TournamentRules>? ReadLegacy()
    {
        if (!File.Exists(_legacyPath)) return null;
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(_legacyPath));
            if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!property.Name.Equals("tournamentRules", StringComparison.OrdinalIgnoreCase)) continue;
                if (property.Value.ValueKind == JsonValueKind.Null) return null;
                return property.Value.Deserialize<List<TournamentRules>>(Json) is { Count: > 0 } rules ? rules : null;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
        return null;
    }

    private void Write(IReadOnlyList<TournamentRules> rules, bool overwrite)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        var temporary = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(rules, Json));
            try { File.Move(temporary, PathName, overwrite); }
            catch (IOException) when (!overwrite && File.Exists(PathName)) { }
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }
}
