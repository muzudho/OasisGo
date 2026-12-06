namespace OasisGo.TournamentRules;
using System.Text.Json;

public static class GoTournamentRuleDefaults
{
    /// <summary>Each new profile receives its own mutable settings and IDs.</summary>
    public static List<TournamentRules> Create()
    {
        var assembly=typeof(GoTournamentRuleDefaults).Assembly;
        using var stream=assembly.GetManifestResourceStream("OasisGo.TournamentRules.Defaults.tournament-rules.json")!;
        return JsonSerializer.Deserialize<List<TournamentRules>>(stream) ?? throw new FormatException("Missing Go tournament defaults.");
    }
}
