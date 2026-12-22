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
    partial void DrawBundledBoardAnnotations()
    {
        if (_goPresentationServices is null) return;
        var boardLensBannerAge = _inputClockSeconds - _boardLensBannerStartedAt;
        if (boardLensBannerAge >= 0d && _session.IsRenParseDisplayEnabled)
        {
            var opacity = Math.Clamp(boardLensBannerAge / 0.12d, 0d, 1d);
            var compactProgress = Math.Clamp(
                (boardLensBannerAge - BoardLensBannerCompactStartSeconds) /
                BoardLensBannerCompactDurationSeconds,
                0d,
                1d);
            BoardLensBanner.Draw(_goPresentationServices.Stationery,
                _session.BoardLensDisplayName,
                _session.BoardLensAlias,
                _session.BoardLensGuide,
                (float)opacity,
                (float)compactProgress);
        }
        else if (boardLensBannerAge >= 0d && boardLensBannerAge < BoardLensBannerDurationSeconds)
        {
            var opacity = Math.Clamp(
                (BoardLensBannerDurationSeconds - boardLensBannerAge) / 0.35d,
                0d,
                1d);
            BoardLensBanner.Draw(_goPresentationServices.Stationery,
                _session.BoardLensDisplayName,
                _session.BoardLensAlias,
                _session.BoardLensGuide,
                (float)opacity,
                0f);
        }
    }

    private double _boardLensBannerStartedAt = double.NegativeInfinity;
    private const double BoardLensBannerDurationSeconds = 2.2d;
    private const double BoardLensBannerCompactStartSeconds = 1.35d;
    private const double BoardLensBannerCompactDurationSeconds = 0.55d;


    private bool IsNewBoardLensExitKeyPress(KeyboardState keyboard) =>
        IsNewGlobalKeyPress(keyboard, Keys.D1) || IsNewGlobalKeyPress(keyboard, Keys.NumPad1);

    private bool IsNewBoardLensNextKeyPress(KeyboardState keyboard) =>
        IsNewGlobalKeyPress(keyboard, Keys.K);

    private bool IsNewBoardLensPreviousKeyPress(KeyboardState keyboard) =>
        IsNewGlobalKeyPress(keyboard, Keys.J);

    /// <summary>
    /// Board Lens のショートカットを盤面を扱う画面だけへ限定する。
    /// テキスト入力中は、文字キーを UI の入力戦略へ完全に委譲する。
    /// </summary>
    private bool CanHandleBoardLensShortcut(bool isBoardInteractionScreen) =>
        isBoardInteractionScreen &&
        !_session.IsPlayerSelectionDialogOpen &&
        !_session.IsPlayerEditPanelOpen &&
        !_session.IsClientIdentityProfileSelectionPanelOpen &&
        !_session.IsClientIdentityProfileEditPanelOpen &&
        !_session.IsGtpEngineEditPanelOpen &&
        !_session.IsCgosConnectionEditPanelOpen &&
        _session.ActiveGtpEngineEditField is null &&
        _session.ActivePlayerEditField is null &&
        _session.ActiveClientIdentityProfileEditField is null &&
        _session.ActiveCgosConnectionEditField is null &&
        _session.ActiveCgosCredentialStone is null &&
        _session.ActiveHumanPlayerNameStone is null &&
        _session.ActiveLocalMatchHandleStone is null &&
        !_session.IsTournamentRulesDisplayNameEditing &&
        _session.ActiveTournamentRulesNumericField is null;

    private void ToggleBoardLens()
    {
        _session.ToggleRenParseDisplay();
        _boardLensBannerStartedAt = _inputClockSeconds;
    }

    private void TryDeactivateBoardLens()
    {
        if (_session.TryDeactivateBoardLens())
            _boardLensBannerStartedAt = _inputClockSeconds;
    }

    private void TrySwitchBoardLensFamily()
    {
        if (_session.TrySwitchBoardLensFamily())
            _boardLensBannerStartedAt = _inputClockSeconds;
    }

    private bool TryHandleBoardEditingClick(Point point)
    {
        if (_session.CurrentMode.Kind != GoAppModeKind.BoardEditing)
        {
            return false;
        }

        var boardEditing = BoardAndReviewScreen.Default.BoardEditing;
        if (boardEditing.BlackButton.IsHit(point))
        {
            _session.SetBoardEditingStone(GoStone.Black);
            return true;
        }

        if (boardEditing.WhiteButton.IsHit(point))
        {
            _session.SetBoardEditingStone(GoStone.White);
            return true;
        }

        if (boardEditing.EraseButton.IsHit(point))
        {
            _session.SetBoardEditingStone(GoStone.Empty);
            return true;
        }

        if (boardEditing.UndoButton.IsHit(point))
        {
            _session.UndoBoardEditing();
            return true;
        }

        if (boardEditing.RedoButton.IsHit(point))
        {
            _session.RedoBoardEditing();
            return true;
        }

        if (boardEditing.ClearButton.IsHit(point))
        {
            if (_session.ClearBoardEditing())
                PlayPlaceStoneSound(0.42f, -0.35f, 0f);
            return true;
        }

        if (boardEditing.CancelButton.IsHit(point))
        {
            _session.CancelBoardEditing();
            BeginDiscardTransition();
            return true;
        }

        if (boardEditing.AdoptButton.IsHit(point))
        {
            _session.FinishBoardEditing();
            return true;
        }

        if (BoardRenderer.TryGetBoardIntersection(point, _session.BoardSize, out var intersection))
        {
            if (_session.TryEditBoardStone(intersection.X, intersection.Y))
            {
                PlayPlaceStoneSound(_session.BoardEditingStone == GoStone.Empty ? 0.42f : 0.78f);
            }

            return true;
        }

        return false;
    }

    private void StartVariationEditingFromDisplayedPosition()
    {
        if (_session.UseKind is not { } useKind)
            return;

        GoGameRecord sourceRecord;
        int sourceMoveIndex;
        if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
        {
            sourceRecord = _session.CurrentGameRecord.Clone();
            sourceMoveIndex = sourceRecord.Moves.Count;
        }
        else if (_session.UseKind == GoAppUseKind.CgosClient)
        {
            sourceRecord = _cgosGameObservation.CreateGameRecord();
            sourceMoveIndex = _cgosGameObservation.DisplayMoveIndex;
        }
        else
        {
            sourceRecord = _session.CurrentGameRecord.Clone();
            sourceMoveIndex = _session.LocalDisplayMoveIndex;
        }

        var variationSession = new GoAppSession();
        variationSession.SelectUseKind(useKind);
        if (!variationSession.StartVariationEditing(
                sourceRecord,
                sourceMoveIndex,
                GoAppModeKind.Resting,
                out var warning))
        {
            if (!string.IsNullOrWhiteSpace(warning))
                ShowMessage(warning, "Analysis editing");
            return;
        }

        _variationSession = variationSession;
        _session.ActivateModalWindow(ActiveWindowId.VariationEditing);
    }

    private void StartWhiteboardFromLocalSetup() => HandlePlayRoomLaunchResult(
        _playRoomInstaller.Launch(PlayRoomLaunchRequestFactory.CreateBoardEditor(_session)),
        "WHITEBOARD");

    private PlayRoomLaunchResult LaunchBoardEditorInProcess(PlayRoomLaunchRequest request)
    {
        if (!GoPlayRoomLaunchInterpreter.TryCreate(request, out var plan, out var errorCode, out var message) ||
            plan is null)
            return PlayRoomLaunchResult.Rejected(request.RequestId, errorCode, message);
        var variationSession = new GoAppSession();
        variationSession.SelectUseKind(GoAppUseKind.LocalPlay);
        if (!variationSession.TryApplyPlayRoomLaunchPlan(plan, out var applyWarning))
            return PlayRoomLaunchResult.Rejected(request.RequestId, "go-launch-apply-failed", applyWarning);
        var sourceRecord = variationSession.CurrentGameRecord.Clone();
        if (!variationSession.StartVariationEditing(
                sourceRecord,
                sourceRecord.Moves.Count,
                GoAppModeKind.Resting,
                out var warning))
        {
            return PlayRoomLaunchResult.Rejected(request.RequestId, "board-editor-start-failed",
                string.IsNullOrWhiteSpace(warning) ? "The whiteboard could not be started." : warning);
        }

        variationSession.EnableVariationPositionAdoption();
        _variationSession = variationSession;
        _session.ActivateModalWindow(ActiveWindowId.VariationEditing);
        return PlayRoomLaunchResult.Started(request.RequestId);
    }

    private bool TryHandleVariationEditingClick(Point point)
    {
        var variationSession = _variationSession;
        if (variationSession is null ||
            variationSession.CurrentMode.Kind != GoAppModeKind.VariationEditing)
            return false;

        var variationControls = BoardAndReviewScreen.Default.VariationEditing;
        if (variationControls.DiscardButton.IsHit(point))
        {
            _variationSession = null;
            _session.DeactivateModalWindow(ActiveWindowId.VariationEditing);
            BeginDiscardTransition();
            return true;
        }

        if (variationSession.CanAdoptVariationPosition &&
            variationControls.AdoptButton.IsHit(point))
        {
            var adoptedRecord = variationSession.CreateCurrentPositionAsSetupRecord();
            if (_session.LoadGameRecordAsInitialPosition(adoptedRecord, out var warning))
            {
                _variationSession = null;
                _session.DeactivateModalWindow(ActiveWindowId.VariationEditing);
            }
            else if (!string.IsNullOrWhiteSpace(warning))
            {
                ShowMessage(warning, "Whiteboard");
            }
            return true;
        }

        if (variationControls.ExportSgfButton.IsHit(point))
        {
            ExportSgf(
                variationSession.CurrentGameRecord,
                $"kifuwarabe-analysis-{DateTime.Now:yyyyMMdd-HHmmss}.sgf",
                markCurrentResultSaved: false);
            return true;
        }

        if (variationControls.CommentButton.IsHit(point))
        {
            OpenCommentEditor(variationSession, variationSession.CurrentGameRecord.Moves.Count);
            return true;
        }

        if (variationControls.BoardLensToggleBounds.Contains(point))
        {
            variationSession.ToggleRenParseDisplay();
            _boardLensBannerStartedAt = _inputClockSeconds;
            return true;
        }

        if (variationSession.IsRenParseDisplayEnabled && variationControls.BoardLensPreviousBounds.Contains(point))
        {
            if (variationSession.TryStepBoardLens(-1))
                _boardLensBannerStartedAt = _inputClockSeconds;
            return true;
        }

        if (variationSession.IsRenParseDisplayEnabled && variationControls.BoardLensNextBounds.Contains(point))
        {
            if (variationSession.TryStepBoardLens(1))
                _boardLensBannerStartedAt = _inputClockSeconds;
            return true;
        }

        if (variationSession.IsRenParseDisplayEnabled && variationControls.BoardLensExitBounds.Contains(point))
        {
            if (variationSession.TryDeactivateBoardLens())
                _boardLensBannerStartedAt = _inputClockSeconds;
            return true;
        }

        if (variationControls.PlayButton.IsHit(point))
        {
            variationSession.SetVariationEditingStone(null);
            return true;
        }

        if (variationControls.BlackButton.IsHit(point))
        {
            variationSession.SetVariationEditingStone(GoStone.Black);
            return true;
        }

        if (variationControls.WhiteButton.IsHit(point))
        {
            variationSession.SetVariationEditingStone(GoStone.White);
            return true;
        }

        if (variationControls.EraseButton.IsHit(point))
        {
            variationSession.SetVariationEditingStone(GoStone.Empty);
            return true;
        }

        if (variationControls.ClearButton.IsHit(point))
        {
            if (variationSession.ClearVariationBoard())
                PlayPlaceStoneSound(0.42f, -0.35f, 0f);
            return true;
        }

        if (variationControls.UndoButton.IsHit(point))
        {
            variationSession.UndoVariation();
            return true;
        }

        if (variationControls.PassButton.IsHit(point))
        {
            if (variationSession.VariationEditingStone is null &&
                variationSession.PassVariation())
                PlayPlaceStoneSound(0.45f, 0.25f, 0f);
            return true;
        }

        if (BoardRenderer.TryGetBoardIntersection(point, variationSession.BoardSize, out var intersection))
        {
            if (variationSession.VariationEditingStone is null)
            {
                if (variationSession.TryPlaceVariationStone(intersection.X, intersection.Y))
                    PlayPlaceStoneSound();
            }
            else if (variationSession.TryEditVariationStone(intersection.X, intersection.Y))
            {
                PlayPlaceStoneSound(
                    variationSession.VariationEditingStone == GoStone.Empty ? 0.42f : 0.78f);
            }
            return true;
        }

        return true;
    }

    private LiveBoardPreviewModel? CreateLiveBoardPreview()
    {
        if (_variationSession is null)
            return null;

        if (IsLocalPlayUseKind() &&
            _session.CurrentMode.Kind == GoAppModeKind.Playing)
        {
            var playRoomView = _session.CreatePlayRoomViewState();
            var moves = _session.CurrentGameRecord.Moves;
            return new LiveBoardPreviewModel(
                playRoomView.BoardSize,
                playRoomView.GetStone,
                moves.Count == 0 ? null : moves[^1],
                moves.Count,
                _session.GetLocalPlayerName(GoStone.Black),
                _session.GetLocalPlayerName(GoStone.White));
        }

        if (_session.UseKind == GoAppUseKind.CgosClient &&
            _session.CgosConnectionFlowKind == CgosConnectionFlowKind.Watching &&
            _cgosGameObservation.IsStarted &&
            !_cgosGameObservation.IsFinished)
        {
            return new LiveBoardPreviewModel(
                _cgosGameObservation.BoardSize,
                _cgosGameObservation.GetLiveStone,
                _cgosGameObservation.LatestMove,
                _cgosGameObservation.MoveCount,
                _cgosGameObservation.BlackPlayerName,
                _cgosGameObservation.WhitePlayerName);
        }

        return null;
    }

    private void TryStepBoardLens(int direction)
    {
        if (_session.TryStepBoardLens(direction))
            _boardLensBannerStartedAt = _inputClockSeconds;
    }

}
