namespace OasisGo.TournamentRules;

using GameOasis.Shared.GameRecords;
using GameOasis.Shared.Settings;

/// <summary>Owns the Go tournament list independently of the lobby settings file.</summary>
public sealed class GoTournamentRulesFile(string dataRoot)
{
    private readonly JsonSettingsFile<List<TournamentRules>> _file = new(
        Path.Combine(dataRoot, "OasisGo", "tournament-rules.local.json"),
        () => JsonSettingsFile<List<TournamentRules>>.ReadLegacy(Path.Combine(dataRoot, "application-settings.json"), "tournamentRules")
            is { Count: > 0 } rules ? rules : GoTournamentRuleDefaults.Create());
    public string PathName => _file.PathName;

    public static GoTournamentRulesFile OpenDefault() => new(GameRecordStorage.DataRoot);

    public GoTournamentRuleCatalog CreateCatalog() => new(Load, Save, PathName);

    public IReadOnlyList<TournamentRules> Load() => _file.Load() is { Count: > 0 } rules
        ? rules : throw new InvalidDataException("囲碁の大会ルールがありません。");

    public void Save(IReadOnlyList<TournamentRules> rules)
    {
        if (rules.Count == 0) throw new ArgumentException("大会ルールを少なくとも１件残してください。", nameof(rules));
        _file.Save(rules.ToList());
    }
}
