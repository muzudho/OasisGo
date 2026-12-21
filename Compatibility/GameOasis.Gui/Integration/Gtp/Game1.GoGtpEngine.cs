using OasisGo.TournamentRules;
using SharedEngineSelectorCommand = global::GameOasis.Shared.EngineSelector.EngineSelectorCommand;
using SharedEngineSelectorScreen = global::GameOasis.Shared.Gui.EngineSelector.EngineSelectorScreen;
using global::StationeryUI.MonoGame;
using global::StationeryUI.Platform;
namespace KifuwarabeGo2026.GameOasis.Gui;

using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Casual.Ponnuki;
using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Resting.TournamentRule;
using KifuwarabeGo2026.GameOasis.Gui.Application.Updates;
using KifuwarabeGo2026.GameOasis.Gui.Domain;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.GameOasis.Gui.Infrastructure.FileSystem;
using KifuwarabeGo2026.GameOasis.Gui.Infrastructure.Logging;
using KifuwarabeGo2026.GameOasis.Gui.Infrastructure;
using KifuwarabeGo2026.GameOasis.Gui.Presentation;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.BoardLens;
using OasisGo.Connectors.Cgos.Gui;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.OnlineMatch.Cgos.Watch;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.GoApps.Formal.LocalMatch.Interval.TournamentRules;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.EditTournamentRule;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.BoardAndReview;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.SelectEntry;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.EntryProfiles;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.EditEntryProfile;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.HeadUpDisplay;
using StationeryUI.MonoGame.Controls.SinglelineTextUnderline;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.SavingOverlay;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.ApplicationSettings;
using StationeryUI.MonoGame.Audio;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.PonnukiProviderSelection;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.Title;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.LocalMatch;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.LocalMatch.Intermission;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.PopupTrendChart.MoveCommentPanel;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.MoveTrendChart;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.PopupTrendChart;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.Board;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.GtpEngine;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.GameOasis;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.TextAreaDialog;
using StationeryUI.MonoGame.Controls;
using StationeryUI.MonoGame.Controls.StickyNote;
using StationeryUI.MonoGame.Controls.PopupNumberUnderline;
using StationeryUI.MonoGame.SpinButton;
using StationeryUI.MonoGame.MessageDialog;
using KifuwarabeGo2026.GameOasis.Gui.Sgf;
using Microsoft.Xna.Framework;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.LocalMatch.Play;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.PlayersComponent;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.CatalogOrder;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.LiveBoardPreview;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.RandomSeedRow;
using KifuwarabeGo2026.GameOasis.Gui.Application.GameOasis;
using KifuwarabeGo2026.GameOasis.Gui.Application.InstallerMaintenance;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.LobbyGui.Application;
using LobbyPortalLayout = KifuwarabeGo2026.LobbyGui.MonoGame.LobbyPortalLayout;
using KifuwarabeGo2026.PlayRoom.Launching;
using KifuwarabeGo2026.GameOasis.Contracts.PlayRoom;
using KifuwarabeGo2026.Reference.PlayRoomGui.Common;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go;

public partial class Game1
{
    private string _gtpEngineIntegerInputMessage = "";
    private string _gtpEngineStringInputMessage = "";
    private TextCompositionState _gtpEngineStringComposition = TextCompositionState.Empty;


    private void OpenGtpLog()
    {
        var logPath = Path.Combine(AppContext.BaseDirectory, "logs", "gtp.log");
        _desktopInstaller.OpenTextFile(logPath);
    }

    private void OpenGtpEngineSelectionDialog(GoStone stone)
    {
        var appId = _session.UseKind == GoAppUseKind.LocalApps ? "ponnuki" : "play";
        _selectedPonnukiPlayerCheck = null;
        if (appId == "ponnuki")
        {
            _gtpEngineSelectionLoadTask = null;
            _session.PreparePonnukiEngineChoices();
        }
        _session.OpenGtpEngineSelectionDialog(stone, appId);
        if (appId != "ponnuki")
            BeginGtpEngineSelectionLoading(appId, "player");
        else if (_pendingLobbySettingsEngineId is { } engineId)
        {
            _pendingLobbySettingsEngineId = null;
            var index = _session.GtpEngineProfiles.ToList().FindIndex(profile => profile.Id == engineId);
            if (_session.CanSelectGtpEngineForCurrentApp(index))
            {
                _session.SelectGtpEngineDialogItem(index);
                BeginSelectedPonnukiPlayerCheck(openSettings: true);
            }
        }
    }

    private Task<GtpEngineAppCompatibility>? _selectedPonnukiPlayerCheck;
    private string? _selectedPonnukiPlayerId;
    private string? _selectedPonnukiPlayerFingerprint;
    private bool _selectedPonnukiOpenSettings;

    private bool BeginSelectedPonnukiPlayerCheck(bool openSettings = false)
    {
        var index = _session.GtpEngineDialogSelectionIndex;
        if (_session.GtpEngineSelectionAppId != "ponnuki" || _session.IsGtpEngineSelectionForAppProvider ||
            index < 0 || _session.GetGtpEngineAppCompatibility(index).Kind != GtpEngineAppCompatibilityKind.Unchecked)
            return false;
        var profile = _session.GtpEngineProfiles[index].Clone();
        _selectedPonnukiPlayerId = profile.Id;
        _selectedPonnukiPlayerFingerprint = profile.GetLaunchConfiguration().GetFingerprint();
        _selectedPonnukiOpenSettings = openSettings;
        _session.BeginSelectedPonnukiEngineCheck();
        _selectedPonnukiPlayerCheck = Task.Run(() => GtpEngineAppCompatibilityProbe.CheckAsync(profile, "ponnuki", "player"));
        return true;
    }

    private void CompleteSelectedPonnukiPlayerCheck()
    {
        var task = _selectedPonnukiPlayerCheck;
        if (task is null || !task.IsCompleted) return;
        _selectedPonnukiPlayerCheck = null;
        GtpEngineAppCompatibility result;
        try { result = task.GetAwaiter().GetResult(); }
        catch (Exception error) { result = new(GtpEngineAppCompatibilityKind.CheckFailed, $"CHECK FAILED: {error.Message}"); }
        var index = _session.GtpEngineDialogSelectionIndex;
        if (!_session.IsGtpEngineSelectionDialogOpen || !_session.IsGtpEngineCompatibilityLoading ||
            _session.GtpEngineSelectionAppId != "ponnuki" || _session.IsGtpEngineSelectionForAppProvider ||
            index < 0 || index >= _session.GtpEngineProfiles.Count || _session.GtpEngineProfiles[index].Id != _selectedPonnukiPlayerId)
            return;
        if (_session.GtpEngineProfiles[index].GetLaunchConfiguration().GetFingerprint() != _selectedPonnukiPlayerFingerprint)
        {
            _session.PreparePonnukiEngineChoices();
            return;
        }
        _session.SetSelectedPonnukiEngineCompatibility(result);
        if (_session.CanCommitGtpEngineSelection)
        {
            if (_selectedPonnukiOpenSettings) _session.OpenLobbyEngineSettings();
            else
            {
                _session.CommitGtpEngineSelectionDialog();
                GuiOperationLog.User("Selected GTP engine", $"purpose=LocalPlayer; name={_session.GtpEngineProfiles[index].DisplayName}; id={_selectedPonnukiPlayerId}");
            }
        }
    }

    private void RefreshGtpEngineAppCompatibilities(string appId, string role)
    {
        var checks = _session.GtpEngineProfiles
            .Select(profile => GtpEngineAppCompatibilityProbe.CheckAsync(profile, appId, role))
            .ToArray();
        var results = Task.WhenAll(checks).GetAwaiter().GetResult();
        _session.SetGtpEngineAppCompatibilities(results);
    }

    private void BeginGtpEngineSelectionLoading(string appId, string role)
    {
        if (_gtpEngineSelectionLoadTask is not null)
            return;

        _session.BeginGtpEngineCompatibilityLoading();
        var profiles = _session.GtpEngineProfiles.ToArray();
        // CheckAsync は Process.Start などを最初の await より前で実行し得ます。
        // ここで直接呼ぶとクリック処理が止まり、ダイアログの最初の一枚を描けません。
        // ワーカースレッドへ渡すことで、先にスケルトンとスピナーを表示します。
        _gtpEngineSelectionLoadTask = Task.Run(async () =>
            await Task.WhenAll(profiles.Select(profile => GtpEngineAppCompatibilityProbe.CheckAsync(profile, appId, role))));
        GuiOperationLog.User("Loading selectable GTP engines", $"app={appId}; role={role}; engines={profiles.Length}");
    }

    private void CompleteGtpEngineSelectionLoading()
    {
        CompleteSelectedPonnukiPlayerCheck();
        var task = _gtpEngineSelectionLoadTask;
        if (task is null || !task.IsCompleted)
            return;

        _gtpEngineSelectionLoadTask = null;
        try
        {
            _session.SetGtpEngineAppCompatibilities(task.GetAwaiter().GetResult());
            if (_pendingLobbySettingsEngineId is { } engineId)
            {
                _pendingLobbySettingsEngineId = null;
                var index = _session.GtpEngineProfiles.ToList().FindIndex(profile => profile.Id == engineId);
                if (_session.IsGtpEngineSelectionDialogOpen && _session.CanSelectGtpEngineForCurrentApp(index))
                {
                    _session.SelectGtpEngineDialogItem(index);
                    _session.OpenLobbyEngineSettings();
                }
                else if (_session.IsGtpEngineSelectionDialogOpen)
                    ShowMessage("The selected engine does not support this match protocol.", "Match settings");
            }
        }
        catch (Exception ex)
        {
            _pendingLobbySettingsEngineId = null;
            ApplicationErrorLog.Write("GTP ENGINE SELECTION", "Could not inspect selectable GTP engines.", ex);
            _session.SetGtpEngineAppCompatibilities(
                _session.GtpEngineProfiles.Select(_ => new GtpEngineAppCompatibility(
                    GtpEngineAppCompatibilityKind.CheckFailed,
                    $"CHECK FAILED: {ex.Message}")));
        }
    }

    private void RefreshCurrentGtpEngineAppCompatibilities()
    {
        if (_session.IsGtpEngineSelectionForCgos)
        {
            _session.RefreshCgosEngineChoices();
            return;
        }
        if (_session.IsProtocolNeutralEngineSelection)
        {
            _session.SetGtpEngineAppCompatibilities(_session.GtpEngineProfiles.Select(_ =>
                new GtpEngineAppCompatibility(GtpEngineAppCompatibilityKind.Supported, "MANAGEMENT")));
            return;
        }
        if (_session.GtpEngineSelectionAppId == "ponnuki")
        {
            _session.PreparePonnukiEngineChoices();
            return;
        }
        RefreshGtpEngineAppCompatibilities(
            _session.GtpEngineSelectionAppId,
            _session.EngineSelectionPurpose == GtpEngineSelectionPurpose.AppProvider ? "provider" : "player");
    }

}
