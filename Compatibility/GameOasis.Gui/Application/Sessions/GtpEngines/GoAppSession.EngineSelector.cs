namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System.Collections.Generic;
using System.Linq;
using global::GameOasis.Shared.EngineSelector;
using global::GameOasis.Shared.UniversalForms;

public sealed partial class GoAppSession
{
    private readonly EngineSelectorSession _engineSelector = new();
    private static readonly FormDefinition RegistrationProperties = EngineSelectorForms.Properties();
    private static readonly FormDefinition GoProperties = EngineSelectorForms.Properties([new FormField("app", "APP", "string", ReadOnly: true)]);

    /// <summary>Adapter only: game/protocol knowledge stays outside the shared selector.</summary>
    public EngineSelectorSession GetEngineSelector()
    {
        var cgos = IsGtpEngineSelectionForCgos;
        _engineSelector.IsLoading = cgos ? IsCgosEngineProtocolChecking : IsGtpEngineCompatibilityLoading;
        _engineSelector.IsManagement = IsGtpEngineManagement;
        _engineSelector.CanManage = EngineSelectionPurpose != GtpEngineSelectionPurpose.PlayerEdit;
        _engineSelector.CanDelete = CanDeleteSelectedGtpEngine;
        _engineSelector.CanOpenSettings = CanOpenLobbyEngineSettings;
        _engineSelector.CanCheckProtocol = cgos;
        _engineSelector.InspectUnavailable = cgos || IsGtpEngineSelectionForAppProvider || IsProtocolNeutralEngineSelection;
        var indices = cgos ? CgosEngineSelectionOrder : Enumerable.Range(0, _gtpEngineProfiles.Count).ToArray();
        _engineSelector.InUseIndex = IsGtpEngineManagement ? -1 : System.Array.IndexOf(indices, SelectedGtpEngineIndex);
        _engineSelector.Title = IsProtocolNeutralEngineSelection ? "ENGINE PROFILES" : "SELECT ENGINE (GTP)";
        _engineSelector.CancelLabel = IsGtpEngineSelectionForAppProvider || IsGtpEngineManagement ? "CLOSE" : "CANCEL";
        _engineSelector.EmptyMessage = IsGtpEngineManagement ? "NO ENGINE PROFILE - ADD ONE BELOW." : "NO ENGINE PROFILE - Register an engine from TITLE > ENGINE PROFILES.";
        var properties = IsProtocolNeutralEngineSelection ? RegistrationProperties : GoProperties;
        _engineSelector.Synchronize(indices.Select(index =>
        {
            var profile = _gtpEngineProfiles[index];
            var compatibility = GetGtpEngineAppCompatibility(index);
            var status = cgos ? CgosEngineChoice(profile.Id).Status : compatibility.Message;
            return new EngineSelectorEntry(profile.Id, profile.DisplayName, status,
                IsProtocolNeutralEngineSelection || CanSelectGtpEngineForCurrentApp(index), properties, new Dictionary<string, string>
                {
                    ["DisplayName"] = profile.DisplayName,
                    ["ExecutablePath"] = profile.ExecutablePath,
                    ["WorkingDirectory"] = profile.WorkingDirectoryModel.DisplayValue,
                    ["Arguments"] = profile.Arguments,
                    ["app"] = status
                });
        }), System.Array.IndexOf(indices, GtpEngineDialogSelectionIndex), GtpEngineSelectionPageIndex);
        return _engineSelector;
    }
}
