namespace KifuwarabeGo2026.GameOasis.Application.Profiles;

using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.InitialPosition;
using System.Text.Json.Serialization;

/// <summary>Compatibility envelope for the Go participation adapter. Registration fields belong to EngineRegistration.</summary>
public sealed class GtpEngineProfile : EngineRegistration
{
    [JsonIgnore] public IReadOnlyList<GtpEngineGuiOptionSpec>? DiscoveredGuiOptions { get; set; }
    public string DefaultCgosLoginName { get; set; } = "";
    public string DefaultCgosPlainTextPassword { get; set; } = "";
    public bool EnableGtpLog { get; set; } = true;
    public string InitialPositionProfileId { get; set; } = "auto";
    public InitialPositionMethod? InitialPositionManualPreferredMethod { get; set; }
    public InitialPositionMethod? InitialPositionDetectedMethod { get; set; }
    public string InitialPositionDetectedEngineName { get; set; } = "";
    public string InitialPositionDetectedEngineVersion { get; set; } = "";
    public string InitialPositionDetectedProfileId { get; set; } = "";
    public Dictionary<string, string> GuiOptions { get; set; } = new();
    [JsonIgnore] public string LogPrefix { get; set; } = "";
    public GtpEngineProfile Clone() => new() { Id=Id, DisplayName=DisplayName, DefaultCgosLoginName=DefaultCgosLoginName,
        DefaultCgosPlainTextPassword=DefaultCgosPlainTextPassword, ExecutablePath=ExecutablePath, WorkingDirectoryModel=WorkingDirectoryModel,
        Arguments=Arguments, VerifiedEngineProtocols=VerifiedEngineProtocols is null ? null : new(VerifiedEngineProtocols),
        EnableGtpLog=EnableGtpLog, InitialPositionProfileId=InitialPositionProfileId,
        InitialPositionManualPreferredMethod=InitialPositionManualPreferredMethod, InitialPositionDetectedMethod=InitialPositionDetectedMethod,
        InitialPositionDetectedEngineName=InitialPositionDetectedEngineName, InitialPositionDetectedEngineVersion=InitialPositionDetectedEngineVersion,
        InitialPositionDetectedProfileId=InitialPositionDetectedProfileId, GuiOptions=new(GuiOptions ?? []), DiscoveredGuiOptions=DiscoveredGuiOptions, LogPrefix=LogPrefix };
    public string GetGuiOption(string id, string fallback) => GuiOptions.TryGetValue(id, out var value) ? value : fallback;

    internal void NormalizeGoDefaults()
    {
        DefaultCgosLoginName = DefaultCgosLoginName?.Trim() ?? "";
        DefaultCgosPlainTextPassword ??= "";
        InitialPositionProfileId = string.IsNullOrWhiteSpace(InitialPositionProfileId) ? "auto" : InitialPositionProfileId.Trim();
        InitialPositionDetectedEngineName ??= "";
        InitialPositionDetectedEngineVersion ??= "";
        InitialPositionDetectedProfileId ??= "";
    }

    internal bool HasParticipationDefaults => GuiOptions.Count > 0 || !EnableGtpLog || InitialPositionProfileId != "auto" ||
        InitialPositionManualPreferredMethod is not null || InitialPositionDetectedMethod is not null ||
        DefaultCgosLoginName.Length > 0 || DefaultCgosPlainTextPassword.Length > 0;
    public bool HasMatchingInitialPositionDetection(string? name, string? version) => InitialPositionDetectedMethod is not null &&
        string.Equals(InitialPositionDetectedEngineName, name ?? "", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(InitialPositionDetectedEngineVersion, version ?? "", StringComparison.OrdinalIgnoreCase);
    public bool ClearStaleInitialPositionDetection(string? name, string? version)
    {
        if (InitialPositionDetectedMethod is null || HasMatchingInitialPositionDetection(name, version)) return false;
        InitialPositionDetectedMethod = null; InitialPositionDetectedEngineName = InitialPositionDetectedEngineVersion = InitialPositionDetectedProfileId = ""; return true;
    }
    public void RememberInitialPositionDetection(InitialPositionMethod method, string? name, string? version, string profileId)
    { InitialPositionDetectedMethod=method; InitialPositionDetectedEngineName=name ?? ""; InitialPositionDetectedEngineVersion=version ?? ""; InitialPositionDetectedProfileId=profileId; }
}
