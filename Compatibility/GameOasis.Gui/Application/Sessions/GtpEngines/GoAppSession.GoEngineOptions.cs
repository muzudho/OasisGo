namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System;
using System.Collections.Generic;
using System.Linq;
using KifuwarabeGo2026.Reference.PlayDomain.Go;

public sealed partial class GoAppSession
{
    private IReadOnlyList<GtpEngineGuiOptionSpec> EntryEngineOptionSpecs =>
        GtpEngineGuiOptions.ForProfile(FindGtpEngineIndex(PlayerEditDraft.EngineProfileId) is var index && index >= 0
            ? _gtpEngineProfiles[index] : GtpEngineEditDraft).Where(option => option.Type != "button").ToArray();

    private IReadOnlyList<GtpEngineGuiOptionSpec> _appProviderGameSettingSpecs = GtpEngineGuiOptions.PonnukiProviderSpecs;

    public IReadOnlyList<GtpEngineGuiOptionSpec> ActiveGtpEngineGuiOptionSpecs => IsAppProviderGameSettingsDialogOpen
        ? _appProviderGameSettingSpecs
        : IsEntryEngineOptionsDialogOpen ? EntryEngineOptionSpecs : GtpEngineGuiOptions.ForProfile(GtpEngineEditDraft);

    public string GtpEngineRandomMoveDraft => GtpEngineGuiOptionsDialogDraft.GetValueOrDefault(GtpEngineGuiOptions.RandomMoveId, GtpEngineGuiOptions.ChebyshevDistanceFromStarRandomMove);

    public bool ConsumeQueuedGtpEngineButtonsForComputerPlayers()
    {
        var consumed = false;
        foreach (var stone in new[] { GoStone.Black, GoStone.White })
        {
            if (GetPlayerKind(stone) != GoPlayerKind.Computer) continue;
            var profile = GetGtpEngineProfile(stone);
            foreach (var option in GtpEngineGuiOptions.Specs.Where(option => option.Type == "button"))
            {
                consumed |= bool.TryParse(profile.GuiOptions.GetValueOrDefault(option.Id), out var queued) && queued;
                profile.GuiOptions[option.Id] = "false";
            }
        }

        return consumed;
    }

    public void OpenAppProviderGameSettingsDialog(IReadOnlyList<GtpEngineGuiOptionSpec> specs)
    {
        _appProviderGameSettingSpecs = specs.Count > 0 ? specs : GtpEngineGuiOptions.PonnukiProviderSpecs;
        GtpEngineEditProfileIndex = Math.Clamp(SelectedAppProviderEngineIndex, 0, _gtpEngineProfiles.Count - 1);
        GtpEngineEditDraft = SelectedAppProviderEngine.Clone();
        IsAppProviderGameSettingsDialogOpen = true;
        OpenGtpEngineGuiOptionsDialog();
    }

    public void ApplyAppProviderGameSettingsEvaluation(IReadOnlyList<GtpEngineGuiOptionSpec> specs, IReadOnlyDictionary<string, string> values)
    {
        if (!IsAppProviderGameSettingsDialogOpen) return;
        _appProviderGameSettingSpecs = specs.Count > 0 ? specs : _appProviderGameSettingSpecs;
        foreach (var pair in values)
            GtpEngineGuiOptionsDialogDraft[pair.Key] = pair.Value;
        GtpEngineGuiOptionsPageIndex = Math.Clamp(GtpEngineGuiOptionsPageIndex, 0, GetGtpEngineGuiOptionsPageCount() - 1);
    }

    public void CancelAppProviderGameSettingsDialog()
    {
        CancelGtpEngineGuiOptionsDialog();
        IsAppProviderGameSettingsDialogOpen = false;
    }

    public IReadOnlyList<GtpEngineProfile> CommitAppProviderGameSettingsDialog()
    {
        CommitGtpEngineGuiOptionsDialog();
        _lobbyEngineSettings[(false, GoStone.Empty, GtpEngineEditDraft.Id)] = GtpEngineEditDraft.Clone();
        IsAppProviderGameSettingsDialogOpen = false;
        return _gtpEngineProfiles;
    }
}
