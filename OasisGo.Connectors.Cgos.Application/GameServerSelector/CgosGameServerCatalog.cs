namespace OasisGo.Connectors.Cgos.Application.GameServerSelector;
using System.Text;
using GameOasis.Shared.GameServerSelector;

/// <summary>Compatibility for existing CGOS profiles. No presentation or input dependency.</summary>
public sealed class CgosGameServerCatalog(Func<IReadOnlyList<CgosConnectionProfile>> loadProfiles,
    Action<IReadOnlyList<CgosConnectionProfile>> saveProfiles,string path):IGameServerCatalog
{
    public GameServerCatalogDefinition Definition { get; }=new("CGOS",UniversalForms.CgosDestinationForm.Definition);
    public string StoragePath=>path;
    public int MinimumCount=>1;
    public IReadOnlyList<GameServerEntry> Load()=>loadProfiles().Select(ToEntry).ToArray();
    public GameServerEntry Create()=>ToEntry(CgosConnectionProfilePolicy.Normalize(new("New CGOS Connection","uec-go.com",6809,"1",""){Event="PRACTICE"}));
    public static GameServerEntry ToEntry(CgosConnectionProfile profile)=>new(profile.Id,new Dictionary<string,string>
    {
        ["DisplayName"]=profile.DisplayName,["Host"]=profile.Host,["Port"]=profile.Port.ToString(),["Event"]=profile.Event,
        ["Round"]=profile.Round,["Note"]=profile.Note,["ExpectedWifiSsid"]=profile.ExpectedWifiSsid
    });
    public void Save(IReadOnlyList<GameServerEntry> entries)
    {
        if(entries.Count<MinimumCount)throw new InvalidDataException("CGOS の接続先を最低１つ残してください。");
        var profiles=loadProfiles();
        var next=entries.Select(entry=>
        {
            if(Definition.Properties.ValidateDraft(entry.Values) is { } error)throw new InvalidDataException(error);
            var original=profiles.FirstOrDefault(p=>p.Id==entry.Id || p.Id==entry.TemplateId) ?? new CgosConnectionProfile("","",6809,"1","");
            string Value(string id)=>entry.Values.GetValueOrDefault(id,"");
            var wifi=Value("ExpectedWifiSsid");if(wifi.Any(char.IsControl)||Encoding.UTF8.GetByteCount(wifi)>32)throw new InvalidDataException("Wi-Fi SSID は制御文字なしの UTF-8 32 バイト以内で入力してください。");
            var host=Value("Host").Trim();if(host.Any(char.IsWhiteSpace)||host.Any(char.IsControl))throw new InvalidDataException("ホスト名に空白や制御文字は使用できません。");
            return CgosConnectionProfilePolicy.Normalize(original with{Id=entry.Id,DisplayName=Value("DisplayName"),Host=host,Port=int.Parse(Value("Port")),
                Event=Value("Event"),Round=Value("Round"),Note=Value("Note"),ExpectedWifiSsid=wifi});
        }).ToArray();
        saveProfiles(next);
    }
}
