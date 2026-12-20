namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.Engines;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>ローカル対局・CGOSに割り当てるGTPエンジンを選択します。</summary>
public sealed partial class GoAppSession
{

    public void OpenGtpEngineSelectionDialog(GoStone stone, string appId = "play")
    {
        IsGtpEngineSelectionForCgos = false;
        EngineSelectionPurpose = GtpEngineSelectionPurpose.LocalPlayer;
        GtpEngineSelectionAppId = appId;
        OpenGtpEngineSelectionDialogCore(stone);
    }

    public void BeginGtpEngineCompatibilityLoading()
    {
        IsGtpEngineCompatibilityLoading = true;
        _gtpEngineAppCompatibilities.Clear();
        _gtpEngineAppCompatibilities.AddRange(
            _gtpEngineProfiles.Select(_ => new GtpEngineAppCompatibility(
                GtpEngineAppCompatibilityKind.CheckFailed,
                "CHECKING...")));
    }

    public void OpenCgosGtpEngineSelectionDialog(GoStone stone)
    {
        IsGtpEngineSelectionForCgos = true;
        EngineSelectionPurpose = GtpEngineSelectionPurpose.CgosPlayer;
        GtpEngineSelectionAppId = "play";
        OpenGtpEngineSelectionDialogCore(stone);
        RefreshCgosEngineChoices();
    }

    public void OpenAppProviderGtpEngineSelectionDialog(string appId)
    {
        IsGtpEngineSelectionForCgos = false;
        EngineSelectionPurpose = GtpEngineSelectionPurpose.AppProvider;
        GtpEngineSelectionAppId = appId;
        OpenGtpEngineSelectionDialogCore(GoStone.Empty);
    }

    public bool CanSelectGtpEngineForCurrentApp(int index) =>
        index >= 0 &&
        index < _gtpEngineProfiles.Count &&
        (IsGtpEngineSelectionForCgos
            ? CgosEngineChoice(_gtpEngineProfiles[index].Id).Priority < 3
            : index < _gtpEngineAppCompatibilities.Count && (_gtpEngineAppCompatibilities[index].CanSelect ||
                GtpEngineSelectionAppId == "ponnuki" && _gtpEngineAppCompatibilities[index].Kind == GtpEngineAppCompatibilityKind.Unchecked));

    public void PreparePonnukiEngineChoices()
    {
        SetGtpEngineAppCompatibilities(_gtpEngineProfiles.Select(profile =>
            GtpEngineExecutableGuard.IsGuiApplication(profile)
                ? new GtpEngineAppCompatibility(GtpEngineAppCompatibilityKind.CheckFailed, GtpEngineExecutableGuard.GuiSelectedMessage)
                : profile.GetLaunchConfiguration().GetFingerprint() is null
                    ? new(GtpEngineAppCompatibilityKind.CheckFailed, "EXECUTABLE NOT FOUND")
                    : new(GtpEngineAppCompatibilityKind.Unchecked, "NOT CHECKED")));
    }

    public void SetSelectedPonnukiEngineCompatibility(GtpEngineAppCompatibility compatibility)
    {
        if (GtpEngineDialogSelectionIndex >= 0 && GtpEngineDialogSelectionIndex < _gtpEngineAppCompatibilities.Count)
            _gtpEngineAppCompatibilities[GtpEngineDialogSelectionIndex] = compatibility;
        IsGtpEngineCompatibilityLoading = false;
    }

    public void BeginSelectedPonnukiEngineCheck() => IsGtpEngineCompatibilityLoading = true;

    public GtpEngineAppCompatibility GetGtpEngineAppCompatibility(int index) =>
        index >= 0 && index < _gtpEngineAppCompatibilities.Count
            ? _gtpEngineAppCompatibilities[index]
            : new(GtpEngineAppCompatibilityKind.CheckFailed, "NOT CHECKED");

    public void SetGtpEngineAppCompatibilities(IEnumerable<GtpEngineAppCompatibility> compatibilities)
    {
        IsGtpEngineCompatibilityLoading = false;
        _gtpEngineAppCompatibilities.Clear();
        _gtpEngineAppCompatibilities.AddRange(compatibilities);
    }

    private GtpEngineProfile? GetCgosGtpEngineProfile(int? index) =>
        index is { } selectedIndex && selectedIndex >= 0 && selectedIndex < _gtpEngineProfiles.Count
            ? _gtpEngineProfiles[selectedIndex]
            : null;

    private int? GetSelectedCgosGtpEngineIndex(GoStone stone) => stone switch
    {
        GoStone.Black => SelectedCgosBlackGtpEngineIndex,
        GoStone.White => SelectedCgosWhiteGtpEngineIndex,
        _ => throw new ArgumentOutOfRangeException(nameof(stone), stone, "CGOS GTP engine can be selected only for black or white."),
    };

    private void SetSelectedCgosGtpEngineIndex(GoStone stone, int? index)
    {
        if (stone == GoStone.Black)
        {
            SelectedCgosBlackGtpEngineIndex = index;
            return;
        }

        if (stone == GoStone.White)
        {
            SelectedCgosWhiteGtpEngineIndex = index;
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(stone), stone, "CGOS GTP engine can be selected only for black or white.");
    }

    public void SelectGtpEngine(GoStone stone, int index)
    {
        if (index < 0 || index >= _gtpEngineProfiles.Count)
            throw new ArgumentOutOfRangeException(nameof(index), index, "GTP engine index is out of range.");

        if (IsGtpEngineSelectionForCgos)
        {
            SetSelectedCgosGtpEngineIndex(stone, index);
            var target = GetSelectedCgosClientIdentityProfile(stone);
            SetCgosPlayerCredentials(
                stone,
                target?.LoginName ?? _gtpEngineProfiles[index].DefaultCgosLoginName,
                target?.LoginPass ?? _gtpEngineProfiles[index].DefaultCgosPlainTextPassword);
            return;
        }

        if (stone == GoStone.Black)
        {
            SelectedBlackGtpEngineIndex = index;
            return;
        }

        if (stone == GoStone.White)
        {
            SelectedWhiteGtpEngineIndex = index;
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(stone), stone, "GTP engine can be selected only for black or white.");
    }

    public GtpEngineProfile GetGtpEngineProfile(GoStone stone)
    {
        var index = stone switch
        {
            GoStone.Black => SelectedBlackGtpEngineIndex,
            GoStone.White => SelectedWhiteGtpEngineIndex,
            _ => throw new ArgumentOutOfRangeException(nameof(stone), stone, "GTP engine can be read only for black or white."),
        };

        return ApplyLobbyEngineSettings(_gtpEngineProfiles[Math.Clamp(index, 0, _gtpEngineProfiles.Count - 1)], stone, false);
    }

}
