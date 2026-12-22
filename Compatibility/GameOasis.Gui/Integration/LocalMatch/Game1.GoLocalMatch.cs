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

    private void StartLocalMatch()
    {
        if (_localMatchProcessLaunch?.IsRunning == true || _pendingLocalMatchRequest is not null) return;
        var request = PlayRoomLaunchRequestFactory.CreateLocalMatch(_session);
        var result = _localMatchProcessLaunch is null
            ? _playRoomInstaller.Launch(request)
            : _localMatchProcessLaunch.Start(request);
        UpdateLocalMatchLaunchState();
        HandlePlayRoomLaunchResult(result, "LOCAL MATCH");
        if (result.IsAccepted && _localMatchProcessLaunch is not null)
            GuiOperationLog.User("Starting Local Match Play Room process", $"request={request.RequestId}");
    }

    partial void UpdateLocalMatchLaunchState()
    {
        _session.IsLocalMatchStarting = _localMatchProcessLaunch?.IsStarting == true || _pendingLocalMatchRequest is not null;
        _session.IsLocalMatchProcessRunning = _localMatchProcessLaunch?.IsRunning == true;
    }

    partial void CompleteLocalMatchProcessLaunch()
    {
        if (_localMatchProcessLaunch?.TryTakeReady(out var ready) == true && ready is not null)
            GuiOperationLog.App(
                "Local Match Play Room process ready",
                $"request={ready.RequestId}; code={ready.Code}; message={ready.Message}");

        if (_localMatchProcessLaunch is null ||
            !_localMatchProcessLaunch.TryTakeCompletion(out var completion) ||
            completion is null)
            return;

        GuiOperationLog.App(
            "Local Match Play Room process completed",
            $"request={completion.RequestId}; ready={completion.WasReady}; status={completion.Status}; exitCode={completion.ExitCode}; code={completion.ErrorCode}; message={completion.Message}; diagnostic={completion.Diagnostic}");
        var ponnuki = string.Equals(_ponnukiProcessRequestId, completion.RequestId, StringComparison.Ordinal);
        if (ponnuki) _ponnukiProcessRequestId = null;
        if (completion.IsNormalExit && completion.Match is { Status: MatchCompletionStatus.Finished } match)
        {
            if (GoRecordPreferences.Current.IsSgfAutoSaveEnabled && completion.GameRecord is { MediaType: "application/x-go-sgf" } savedGame)
            {
                var record = SgfGameRecordConverter.FromSgf(savedGame.Content);
                AutoSaveSgf(record, LocalMatchSgfFileNameBuilder.Create(record.BlackPlayerName, record.WhitePlayerName, DateTime.Now));
            }
            var outcome = match.WinnerRoleId switch { "black" => "Black wins", "white" => "White wins", _ => "Draw" };
            var reason = match.Reason switch
            {
                "resignation" => "Resignation",
                "two-passes-area-score" => "Two consecutive passes (Chinese area scoring)",
                _ => match.Reason,
            };
            ShowMessage($"{outcome}\n{reason}", "LOCAL MATCH FINISHED");
        }
        if (!completion.IsNormalExit)
        {
            var playRoomName = ponnuki ? "Ponnuki" : "Local Match";
            var phaseMessage = completion.WasReady
                ? $"The {playRoomName} Play Room ended unexpectedly after starting. You can start it again from the Lobby."
                : $"The {playRoomName} Play Room could not finish starting. You can correct the problem and start it again from the Lobby.";
            var displayMessage = phaseMessage;
            if (!string.IsNullOrWhiteSpace(completion.Message))
                displayMessage += $"\n\n{completion.Message}";
            if (!string.IsNullOrWhiteSpace(completion.Diagnostic))
                displayMessage += $"\n\nHOST DIAGNOSTIC\n{completion.Diagnostic}";
            ShowMessage(
                displayMessage,
                completion.WasReady ? $"{playRoomName.ToUpperInvariant()} ENDED" : $"{playRoomName.ToUpperInvariant()} START FAILED");
        }
    }

    private PlayRoomLaunchResult LaunchLocalMatchInProcess(PlayRoomLaunchRequest request)
    {
        if (_gameOasisComposition is null)
        {
            if (_gameOasisCompositionTask is not null)
            {
                if (_pendingLocalMatchRequest is null)
                    GuiOperationLog.User("Queued Local Match", "waiting for Game Oasis GUI connection");
                _pendingLocalMatchRequest = request;
                return PlayRoomLaunchResult.Deferred(request.RequestId, "Waiting for the Game Oasis GUI connection.");
            }

            return PlayRoomLaunchResult.Rejected(request.RequestId, "game-oasis-unavailable",
                "Game Oasis could not be initialized. The local match was not started.");
        }

        return StartLocalMatchCore(request);
    }

    private PlayRoomLaunchResult StartLocalMatchCore(PlayRoomLaunchRequest request)
    {
        _pendingLocalMatchRequest = null;
        if (!GoPlayRoomLaunchInterpreter.TryCreate(request, out var plan, out var errorCode, out var message) ||
            plan is null)
            return PlayRoomLaunchResult.Rejected(request.RequestId, errorCode, message);
        if (!_session.TryApplyPlayRoomLaunchPlan(plan, out var applyWarning))
            return PlayRoomLaunchResult.Rejected(request.RequestId, "go-launch-apply-failed", applyWarning);
        if (!_playingScene.StartPlaying())
        {
            GuiOperationLog.App("Deferred Local Match start", "previous Game Oasis session is still closing");
            return PlayRoomLaunchResult.Rejected(request.RequestId, "previous-session-closing",
                "The previous local match is still closing. Please wait a moment and press START again.");
        }

        var seeds = _session.ApplyLocalMatchRandomSeedsAtStart();

        var seedComment = $"LOCAL MATCH RANDOM SEEDS\nBlack: {FormatLocalMatchSeed(seeds.Black)}\nWhite: {FormatLocalMatchSeed(seeds.White)}";
        _session.CurrentGameRecord.RootComment = string.IsNullOrWhiteSpace(_session.CurrentGameRecord.RootComment)
            ? seedComment
            : $"{_session.CurrentGameRecord.RootComment}\n\n{seedComment}";
        GuiOperationLog.User("Started Local Match",
            $"blackSeed={FormatLocalMatchSeed(seeds.Black)}; whiteSeed={FormatLocalMatchSeed(seeds.White)}");
        return PlayRoomLaunchResult.Started(request.RequestId);
    }

    private static string FormatLocalMatchSeed(int? seed) => seed?.ToString() ?? "HUMAN";

    private void BeginOrMoveLocalMatchHandleEdit(Point point, GoStone stone)
    {
        var text = _session.ActiveLocalMatchHandleStone == stone
            ? _localMatchHandleTextBox.Text
            : _session.GetLocalMatchHandleDraft(stone);
        var caretIndex = _goPresentationServices is null ? text.Length : EntryProfilesPresenter.Default.GetLocalMatchHandleCaretIndex(_goPresentationServices.Stationery, point, stone, text, _session.UseKind == GoAppUseKind.LocalApps);
        if (_session.ActiveLocalMatchHandleStone != stone)
            _localMatchHandleTextBox.Begin(text, caretIndex);
        _localMatchHandleTextBox.BeginMouseSelection(caretIndex, IsShiftDown());
        _session.BeginLocalMatchHandleEdit(stone, _localMatchHandleTextBox.CaretIndex);
        SyncLocalMatchHandleDraft();
    }

    private void UpdateLocalMatchHandleTextBox(KeyboardState keyboard, GameTime gameTime)
    {
        if (!IsActive || !_inputArmed) return;
        if (_session.ActiveLocalMatchHandleStone is null)
        {
            _previousLocalMatchHandleKeyboard = keyboard;
            return;
        }

        var action = _localMatchHandleTextBox.HandleKeyboard(
            keyboard,
            _previousLocalMatchHandleKeyboard,
            gameTime,
            _clipboardService);
        SyncLocalMatchHandleDraft();
        if (action is TextBoxKeyboardAction.Commit or TextBoxKeyboardAction.Cancel)
        {
            _session.EndLocalMatchHandleEdit();
            _localMatchHandleTextBox.Clear();
        }
        _previousLocalMatchHandleKeyboard = keyboard;
    }

    private bool TryInputLocalMatchHandleCharacter(char character)
    {
        if (_session.ActiveLocalMatchHandleStone is null) return false;
        if (_localMatchHandleTextBox.TryInputCharacter(character))
            SyncLocalMatchHandleDraft();
        return true;
    }

    private void SyncLocalMatchHandleDraft() =>
        _session.SetLocalMatchHandleDraft(
            _localMatchHandleTextBox.Text,
            _localMatchHandleTextBox.CaretIndex,
            _localMatchHandleTextBox.SelectionStart,
            _localMatchHandleTextBox.SelectionLength);

    private void EditLocalMatchRandomSeed(GoStone stone)
    {
        var option = GtpEngineGuiOptions.Specs.First(spec => spec.Id == GtpEngineGuiOptions.RandomSeedId);
        _activeLocalMatchRandomSeedStone = stone;
        _activePonnukiRandomSeedRole = null;
        _activeCgosRandomSeedStone = null;
        _activeGtpEngineIntegerOption = option;
        _session.ActivateModalWindow(ActiveWindowId.IntegerInput);
        _gtpEngineIntegerOptionTextBox.Begin(_session.GetLocalMatchRandomSeedText(stone));
        _previousGtpEngineIntegerKeyboard = Keyboard.GetState();
        _gtpEngineIntegerInputMessage = $"EMPTY: AUTO   RANGE  {option.Min ?? int.MinValue} .. {option.Max ?? int.MaxValue}";
    }

    private string GetLocalPlayBreadcrumb()
    {
        if (_playingScene.IsInitialPositionConciergeVisible)
            return "LOBBY  >  LOCAL MATCH  >  INITIAL POSITION";

        return _session.CurrentMode.Kind switch
        {
            GoAppModeKind.Resting => "LOBBY  >  LOCAL MATCH",
            GoAppModeKind.Playing => "PLAY ROOM  >  LOCAL MATCH  >  PLAY",
            GoAppModeKind.GameOver => _session.IsLocalResultPosition
                ? "PLAY ROOM  >  LOCAL MATCH  >  REVIEW  >  RESULT"
                : "PLAY ROOM  >  LOCAL MATCH  >  REVIEW",
            GoAppModeKind.BoardEditing => "PLAY ROOM  >  LOCAL MATCH  >  EDIT BOARD",
            GoAppModeKind.VariationEditing => "PLAY ROOM  >  LOCAL MATCH  >  EDIT BOARD",
            GoAppModeKind.Reviewing => "PLAY ROOM  >  LOCAL MATCH  >  REVIEW",
            _ => "LOBBY  >  LOCAL MATCH",
        };
    }

}
