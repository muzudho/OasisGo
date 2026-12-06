namespace OasisGo.TournamentRules;
using GameOasis.Shared.TournamentRules;
using GameOasis.Shared.UniversalForms;
using System.Globalization;
using System.Text.Json;

/// <summary>Adapts the existing Go settings store without changing its JSON format or IDs.</summary>
public sealed class GoTournamentRuleCatalog : ITournamentRuleCatalog
{
    private readonly Func<IReadOnlyList<TournamentRules>> load;
    private readonly Action<IReadOnlyList<TournamentRules>> save;
    private string snapshot="";
    public TournamentRuleDefinition Definition {get;} = new("TOURNAMENT RULES",FormResources.Load(typeof(GoTournamentRuleCatalog).Assembly,"go-tournament.form.json"));
    public string StoragePath {get;}
    public int MinimumCount=>1;
    public GoTournamentRuleCatalog(Func<IReadOnlyList<TournamentRules>> load,Action<IReadOnlyList<TournamentRules>> save,string storagePath)
    {this.load=load;this.save=save;StoragePath=storagePath;}
    public IReadOnlyList<TournamentRuleEntry> Load(){var rows=load();snapshot=Fingerprint(rows);return rows.Select(ToEntry).ToArray();}
    public TournamentRuleEntry Create()=>ToEntry(new(){DisplayName="New tournament"});
    public void Save(IReadOnlyList<TournamentRuleEntry> entries)
    {
        if(Fingerprint(load())!=snapshot)throw new InvalidOperationException("設定が別の操作で更新されました。画面を開き直してください。");
        if(entries.Count<MinimumCount || entries.Any(e=>string.IsNullOrWhiteSpace(e.Id)) || entries.Select(e=>e.Id).Distinct(StringComparer.Ordinal).Count()!=entries.Count)throw new FormatException("Invalid tournament IDs or count.");
        foreach(var entry in entries)if(Validate(entry) is { } error)throw new FormatException(error);
        save(entries.Select(FromEntry).ToArray());snapshot=Fingerprint(load());
    }
    private static string Fingerprint(IReadOnlyList<TournamentRules> rules)=>JsonSerializer.Serialize(rules);
    public string? Validate(TournamentRuleEntry entry)
    {
        if(Definition.Properties.ValidateDraft(entry.Values) is { } error)return error;
        if(!decimal.TryParse(entry.Values.GetValueOrDefault("Komi"),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var komi) || komi < -99.5m || komi > 99.5m || komi*2!=decimal.Truncate(komi*2))return "KOMI: -99.5 .. 99.5、0.5 刻みで入力してください。";
        return null;
    }
    public static TournamentRuleEntry ToEntry(TournamentRules rule)=>new(rule.Id,new Dictionary<string,string>{
        ["DisplayName"]=rule.DisplayName,["Rule"]=rule.Rule.ToString(),["BoardSize"]=rule.BoardSize.ToString(CultureInfo.InvariantCulture),["Komi"]=rule.Komi.ToString(CultureInfo.InvariantCulture),
        ["MainTimeHours"]=((int)rule.MainTime.TotalHours).ToString(CultureInfo.InvariantCulture),["MainTimeMinutes"]=rule.MainTime.Minutes.ToString(CultureInfo.InvariantCulture),["MainTimeSeconds"]=rule.MainTime.Seconds.ToString(CultureInfo.InvariantCulture),["MoveLimit"]=rule.MoveLimit.ToString(CultureInfo.InvariantCulture)});
    public static TournamentRules FromEntry(TournamentRuleEntry entry)
    {
        var v=entry.Values;int Number(string key)=>int.Parse(v[key],CultureInfo.InvariantCulture);
        return new(){Id=entry.Id,DisplayName=v["DisplayName"].Trim(),Rule=Enum.Parse<GoRuleKind>(v["Rule"]),BoardSize=Number("BoardSize"),Komi=decimal.Parse(v["Komi"],CultureInfo.InvariantCulture),MainTimeMinutes=Number("MainTimeHours")*60+Number("MainTimeMinutes"),MainTimeSeconds=Number("MainTimeSeconds"),MoveLimit=Number("MoveLimit")};
    }
}
