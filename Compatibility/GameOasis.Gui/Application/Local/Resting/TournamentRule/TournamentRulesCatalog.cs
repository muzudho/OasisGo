using OasisGo.TournamentRules;
namespace KifuwarabeGo2026.GameOasis.Gui.Application.Local.Resting.TournamentRule;

using KifuwarabeGo2026.GameOasis.Application.Catalogs;
using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

/// <summary>Maps the legacy typed Go rules UI to the game-agnostic persistent configuration catalog.</summary>
public sealed class TournamentRulesCatalog : ITournamentRulesCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private PlaySpaceConfigurationCatalog _catalog => PlaySpaceConfigurationCatalog.Load(GoTournamentRulesStore.Instance);

    private TournamentRulesCatalog() { }

    public string ListPath => _catalog.ListPath;
    public IReadOnlyList<TournamentRules> Rules => _catalog.Profiles.Select(FromProfile).ToList();

    public static TournamentRulesCatalog LoadFromDefaultLocation() =>
        new();

    public void Save(TournamentRules rules) => _catalog.Save(ToProfile(NormalizeForApplicationSettings(rules)));
    public void Delete(TournamentRules rules) => _catalog.Delete(rules.Id);
    public void SaveOrder(IEnumerable<TournamentRules> rules) =>
        _catalog.SaveOrder(rules.Select(rule => ToProfile(NormalizeForApplicationSettings(rule))));

    public TournamentRules CreateNew(TournamentRules source) => FromProfile(_catalog.CreateNew(
        ToProfile(NormalizeForApplicationSettings(source)), $"New tournament {DateTime.Now:yyyyMMdd-HHmmss}"));

    public TournamentRules Duplicate(TournamentRules source) =>
        FromProfile(_catalog.Duplicate(ToProfile(NormalizeForApplicationSettings(source))));

    private static PlaySpaceConfigurationProfile ToProfile(TournamentRules rules) => new()
    {
        Id = rules.Id,
        DisplayName = rules.DisplayName,
        PlaySpaceId = GameOasisOfficialNames.Go,
        ConfigurationDocument = JsonSerializer.Serialize(rules, JsonOptions),
    };

    private static TournamentRules FromProfile(PlaySpaceConfigurationProfile profile)
    {
        var rules = JsonSerializer.Deserialize<TournamentRules>(profile.ConfigurationDocument, JsonOptions) ?? new();
        rules.Id = profile.Id;
        rules.DisplayName = profile.DisplayName;
        return NormalizeForApplicationSettings(rules);
    }

    private static TournamentRules NormalizeForApplicationSettings(TournamentRules source)
    {
        var rules = source.Clone();
        rules.Id = string.IsNullOrWhiteSpace(rules.Id) ? Guid.NewGuid().ToString("N") : rules.Id.Trim();
        rules.DisplayName = string.IsNullOrWhiteSpace(rules.DisplayName) ? "Unnamed tournament" : rules.DisplayName.Trim();
        rules.BoardSize = rules.BoardSize is 9 or 13 or 19 ? rules.BoardSize : 19;
        rules.Komi = Math.Clamp(rules.Komi, -99.5m, 99.5m);
        var totalSeconds = Math.Clamp(rules.MainTimeMinutes * 60 + rules.MainTimeSeconds, 0, 999 * 3600 + 59 * 60 + 59);
        rules.MainTimeMinutes = totalSeconds / 60;
        rules.MainTimeSeconds = totalSeconds % 60;
        rules.MoveLimit = Math.Clamp(rules.MoveLimit, 0, 9999);
        rules.FilePath = GoTournamentRulesStore.Instance.ListPath;
        return rules;
    }

    private sealed class GoTournamentRulesStore : IPlaySpaceConfigurationProfileStore
    {
        public static GoTournamentRulesStore Instance { get; } = new();
        private readonly GoTournamentRulesFile _file = GoTournamentRulesFile.OpenDefault();
        public string ListPath => _file.PathName;
        public IReadOnlyList<PlaySpaceConfigurationProfile> Load() =>
            _file.Load().Select(rule => ToProfile(NormalizeForApplicationSettings(rule))).ToList();
        public void Save(IEnumerable<PlaySpaceConfigurationProfile> profiles) =>
            _file.Save(profiles.Select(FromProfile).ToList());
    }
}
