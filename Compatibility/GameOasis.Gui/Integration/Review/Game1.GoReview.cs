using OasisGo.TournamentRules;
using SharedEngineSelectorCommand = global::GameOasis.Shared.EngineSelector.EngineSelectorCommand;
using SharedEngineSelectorScreen = global::GameOasis.Shared.Gui.EngineSelector.EngineSelectorScreen;
using global::StationeryUI.MonoGame;
using global::StationeryUI.Platform;
namespace KifuwarabeGo2026.GameOasis.Gui;

using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.ConnectionTarget;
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

    private bool TryHandleReviewKeyboardInput(KeyboardState keyboard)
    {
        if (_session.IsReviewChartPopupOpen &&
            (IsNewGlobalKeyPress(keyboard, Keys.Enter) || IsNewGlobalKeyPress(keyboard, Keys.Escape)))
        {
            _session.CloseReviewChartPopup();
            _reviewPopupSeekDragging = false;
            _lastReviewPopupSeekClickAt = double.NegativeInfinity;
            return true;
        }

        var command = GetReviewKeyboardCommand(keyboard);
        if (command is null)
        {
            _reviewRepeatKey = null;
            return false;
        }

        var (key, navigation) = command.Value;
        if (_reviewRepeatKey != key)
        {
            _reviewRepeatKey = key;
            _reviewKeyboardNextRepeatAt = _inputClockSeconds + ReviewRepeatInitialDelaySeconds;
            ExecuteReviewNavigation(navigation);
            return true;
        }

        if (_inputClockSeconds >= _reviewKeyboardNextRepeatAt)
        {
            _reviewKeyboardNextRepeatAt = _inputClockSeconds + ReviewRepeatIntervalSeconds;
            ExecuteReviewNavigation(navigation);
            return true;
        }

        return false;
    }

    private bool TryHandleReadOnlyChartKeyboardInput(KeyboardState keyboard)
    {
        var navigationVisible =
            _session.IsReviewChartPopupOpen ||
            (IsLocalPlayUseKind() && _session.IsLocalReplayMode) ||
            (_session.UseKind == GoAppUseKind.CgosClient && _cgosGameObservation.IsReplayMode);
        if (!navigationVisible || !TryGetReadOnlyChartNavigation(out var currentMoveIndex, out var maximumMoveIndex))
        {
            _reviewRepeatKey = null;
            return false;
        }

        var command = GetReviewKeyboardCommand(keyboard);
        if (command is null)
        {
            _reviewRepeatKey = null;
            return false;
        }

        var (key, navigation) = command.Value;
        if (_reviewRepeatKey == key && _inputClockSeconds < _reviewKeyboardNextRepeatAt)
            return true;

        _reviewKeyboardNextRepeatAt = _inputClockSeconds +
            (_reviewRepeatKey == key ? ReviewRepeatIntervalSeconds : ReviewRepeatInitialDelaySeconds);
        _reviewRepeatKey = key;
        var targetMoveIndex = navigation switch
        {
            int.MinValue => 0,
            int.MaxValue => maximumMoveIndex,
            _ => Math.Clamp(currentMoveIndex + navigation, 0, maximumMoveIndex),
        };
        SeekReadOnlyChartPopup(targetMoveIndex);
        return true;
    }

    private static (Keys Key, int Navigation)? GetReviewKeyboardCommand(KeyboardState keyboard)
    {
        if (keyboard.IsKeyDown(Keys.Home)) return (Keys.Home, int.MinValue);
        if (keyboard.IsKeyDown(Keys.End)) return (Keys.End, int.MaxValue);
        if (keyboard.IsKeyDown(Keys.Left)) return (Keys.Left, -1);
        if (keyboard.IsKeyDown(Keys.Right)) return (Keys.Right, 1);
        if (keyboard.IsKeyDown(Keys.Down)) return (Keys.Down, -10);
        if (keyboard.IsKeyDown(Keys.Up)) return (Keys.Up, 10);
        if (keyboard.IsKeyDown(Keys.PageDown)) return (Keys.PageDown, -50);
        if (keyboard.IsKeyDown(Keys.PageUp)) return (Keys.PageUp, 50);
        return null;
    }

    private void ExecuteReviewNavigation(int navigation)
    {
        if (_session.CurrentMode.Kind == GoAppModeKind.GameOver)
        {
            var target = navigation switch
            {
                int.MinValue => 0,
                int.MaxValue => _session.LocalReviewTimelineMaximum,
                _ => Math.Clamp(_session.LocalReviewTimelineIndex + navigation, 0, _session.LocalReviewTimelineMaximum),
            };
            _session.SeekLocalReviewTimeline(target);
            return;
        }

        if (navigation == int.MinValue)
        {
            MoveReview(-_session.ReviewTimelineIndex);
        }
        else if (navigation == int.MaxValue)
        {
            MoveReview(_session.ReviewTimelineMaximum - _session.ReviewTimelineIndex);
        }
        else
        {
            MoveReview(navigation);
        }
    }

    private bool TryHandlePostGameReviewClick(Point point)
    {
        if (_session.CurrentMode.Kind != GoAppModeKind.GameOver) return false;
        var controls = BoardAndReviewScreen.Default.Review;
        if (controls.BackToHomeButton.IsHit(point))
        {
            _playingScene.CloseGameOasisLocalMatchIfNeeded();
            _session.ReturnToSetup();
            return true;
        }
        if (BoardAndReviewScreen.Default.ReviewingRightSidePanel.GetStepButtonHit(point) is { } step)
        {
            ExecuteReviewNavigation(step);
            _reviewMouseRepeatCommand = step is int.MinValue or int.MaxValue ? null : step;
            _reviewMouseNextRepeatAt = _inputClockSeconds + ReviewRepeatInitialDelaySeconds;
            return true;
        }
        if (_session.IsLocalResultPosition && controls.ExportSgfButton.IsHit(point))
        {
            if (_session.IsSgfAutoSaveAvailable)
            {
                ToggleSgfAutoSave();
                if (_session.IsSgfAutoSaveEnabled)
                {
                    _lastAutoSavedLocalGameRecord = null;
                    TryAutoSaveCompletedLocalGame();
                }
            }
            else
            {
                ExportSgf();
            }
            return true;
        }
        return false;
    }

    private bool TryHandleReviewClick(Point point)
    {
        if (_session.CurrentMode.Kind != GoAppModeKind.Reviewing)
        {
            return false;
        }

        if (_session.IsReviewChartPopupOpen)
        {
            HandleReviewChartPopupClick(point);
            return true;
        }

        if (_session.IsReviewResultPosition &&
            BoardAndReviewScreen.Default.Review.ExportSgfButton.IsHit(point))
        {
            if (_session.UseKind == GoAppUseKind.CgosClient && _session.IsSgfAutoSaveAvailable)
            {
                ToggleSgfAutoSave();
                if (_session.IsSgfAutoSaveEnabled)
                {
                    _lastAutoSavedCgosGameId = null;
                    TryAutoSaveCgosGame();
                }
            }
            else
            {
                ExportSgf();
            }
            return true;
        }

        var reviewControls = BoardAndReviewScreen.Default.Review;
        reviewControls.UpdateBoardLensState(_session.IsRenParseDisplayEnabled, _session.IsMeasureBoardLens);
        if (reviewControls.BoardLensButton.IsHit(point))
        {
            ToggleBoardLens();
            return true;
        }

        if (reviewControls.BoardLensNextButton.IsHit(point))
        {
            TryStepBoardLens(1);
            return true;
        }

        if (reviewControls.BoardLensPreviousButton.IsHit(point))
        {
            TryStepBoardLens(-1);
            return true;
        }

        if (reviewControls.BoardLensExitButton.IsHit(point))
        {
            TryDeactivateBoardLens();
            return true;
        }

        if (BoardAndReviewScreen.Default.ReviewingRightSidePanel.GetStepButtonHit(point) is { } step)
        {
            ExecuteReviewNavigation(step);
            _reviewMouseRepeatCommand = step is int.MinValue or int.MaxValue ? null : step;
            _reviewMouseNextRepeatAt = _inputClockSeconds + ReviewRepeatInitialDelaySeconds;
            return true;
        }

        if (_session.MoveInformationDisplayMode == MoveInformationDisplayMode.Comment &&
            MoveCommentPanelRenderer.GetReviewCommentMoveStepButtonHit(point) is { } reviewCommentMoveStep)
        {
            TryMoveReviewAdjacentComment(reviewCommentMoveStep);
            return true;
        }

        if (_session.MoveInformationDisplayMode == MoveInformationDisplayMode.Comment &&
            MoveCommentPanelRenderer.GetReviewCommentPageStepButtonHit(point) is { } reviewCommentPageStep)
        {
            _session.ChangeCommentPage(reviewCommentPageStep);
            return true;
        }

        if (_session.MoveInformationDisplayMode == MoveInformationDisplayMode.Comment &&
            MoveCommentPanelRenderer.GetReviewCommentEditButtonHit(point))
        {
            OpenCommentEditor(_session, _session.ReviewMoveIndex);
            return true;
        }

        if (MoveTrendChartRenderer.GetReviewMoveInformationDisplayModeButtonHit(point) is { } reviewInformationMode)
        {
            _session.SetMoveInformationDisplayMode(reviewInformationMode);
            return true;
        }

        if (MoveTrendChartRenderer.GetReviewTrendDisplayModeButtonHit(point, _session.MoveTrendDisplayMode) is { } reviewTrendMode)
        {
            _session.SetMoveTrendDisplayMode(reviewTrendMode);
            return true;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupOpenHit(point))
        {
            _session.OpenReviewChartPopup();
            _lastReviewPopupSeekClickAt = double.NegativeInfinity;
            return true;
        }

        if (_session.UseKind == GoAppUseKind.LocalPlay && reviewControls.UsePositionButton.IsHit(point))
        {
            BeginReviewExit(ReviewExitAction.UsePosition);
            return true;
        }

        if (reviewControls.BackToHomeButton.IsHit(point))
        {
            BeginReviewExit(ReviewExitAction.BackToHome);
            return true;
        }

        return true;
    }

    private void MoveReview(int step)
    {
        if (!_session.MoveReview(step, out var warning) && !string.IsNullOrWhiteSpace(warning))
        {
            ShowMessage(warning, "SGF review");
        }
    }

    private void StartReviewingStoredGameRecord()
    {
        if (!_session.StartReviewingStoredGameRecord(out var warning) && !string.IsNullOrWhiteSpace(warning))
        {
            ShowMessage(warning, "SGF review");
        }
    }

    /// <summary>
    /// 指定された棋譜を共通の棋譜レビューフローで開きます。
    /// </summary>
    private void StartReviewingGameRecord(GoGameRecord record, string messageTitle, string? sourceFilePath = null)
    {
        var result = _playRoomInstaller.Launch(PlayRoomLaunchRequestFactory.CreateReview(record));
        if (!result.IsAccepted)
        {
            HandlePlayRoomLaunchResult(result, messageTitle);
        }
        else if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
        {
            _reviewSgfFilePath = sourceFilePath;
        }
    }

    private PlayRoomLaunchResult LaunchReviewInProcess(PlayRoomLaunchRequest request)
    {
        if (!GoPlayRoomLaunchInterpreter.TryCreate(request, out var plan, out var errorCode, out var message) ||
            plan is null)
            return PlayRoomLaunchResult.Rejected(request.RequestId, errorCode, message);
        if (plan.InitialPosition is not { } initialPosition)
            return PlayRoomLaunchResult.Rejected(request.RequestId, "missing-go-review-record", "The review SGF is missing.");

        try
        {
            var record = SgfGameRecordConverter.FromSgf(initialPosition.Content);
            if (!_session.StartReviewingGameRecord(record, out var warning))
                return PlayRoomLaunchResult.Rejected(request.RequestId, "go-review-start-failed", warning);
            return PlayRoomLaunchResult.Started(request.RequestId);
        }
        catch (Exception exception) when (exception is SgfParseException or ArgumentOutOfRangeException)
        {
            return PlayRoomLaunchResult.Rejected(request.RequestId, "invalid-go-review-record", exception.Message);
        }
    }

    private void UpdateReviewMouseRepeat(MouseState mouse, Point point)
    {
        if (_session.CurrentMode.Kind is not (GoAppModeKind.Reviewing or GoAppModeKind.GameOver) ||
            mouse.LeftButton != ButtonState.Pressed)
        {
            _reviewMouseRepeatCommand = null;
            return;
        }

        if (_previousMouse.LeftButton != ButtonState.Pressed ||
            _reviewMouseRepeatCommand is not { } command ||
            BoardAndReviewScreen.Default.ReviewingRightSidePanel.GetStepButtonHit(point) != command)
        {
            return;
        }

        if (_inputClockSeconds < _reviewMouseNextRepeatAt) return;
        _reviewMouseNextRepeatAt = _inputClockSeconds + ReviewRepeatIntervalSeconds;
        ExecuteReviewNavigation(command);
    }

    private void HandleReviewChartPopupClick(Point point)
    {
        if (PopupTrendChartRenderer.GetReviewChartPopupCloseHit(point))
        {
            _session.CloseReviewChartPopup();
            _reviewPopupSeekDragging = false;
            _lastReviewPopupSeekClickAt = double.NegativeInfinity;
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupScoreToggleHit(point))
        {
            _session.TogglePopupScoreVisibility();
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupWinRateToggleHit(point))
        {
            _session.TogglePopupWinRateVisibility();
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupCommentToggleHit(point))
        {
            _session.TogglePopupCommentVisibility();
            return;
        }

        if (_session.IsPopupCommentVisible &&
            PopupTrendChartRenderer.GetReviewChartPopupCommentMoveStepButtonHit(point) is { } commentMoveStep)
        {
            TryMoveReviewAdjacentComment(commentMoveStep);
            return;
        }

        if (_session.IsPopupCommentVisible &&
            PopupTrendChartRenderer.GetReviewChartPopupCommentPageStepButtonHit(point) is { } commentPageStep)
        {
            _session.ChangeCommentPage(commentPageStep);
            return;
        }

        if (_session.IsPopupCommentVisible &&
            PopupTrendChartRenderer.GetReviewChartPopupCommentEditButtonHit(point))
        {
            OpenCommentEditor(_session, _session.ReviewMoveIndex);
            return;
        }

        // コメントの半透明パネルは前面要素。余白を押しても背面グラフへ入力を通さない。
        if (_session.IsPopupCommentVisible &&
            PopupTrendChartRenderer.IsReviewChartPopupCommentOverlayHit(point))
        {
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupStepButtonHit(point) is { } popupStep)
        {
            ExecuteReviewNavigation(popupStep);
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupSeekMove(point, _session.ReviewMoveCount) is { } moveIndex)
        {
            MoveReview(moveIndex - _session.ReviewMoveIndex);
            var deltaX = point.X - _lastReviewPopupSeekClickPoint.X;
            var deltaY = point.Y - _lastReviewPopupSeekClickPoint.Y;
            var isDoubleClick =
                _inputClockSeconds - _lastReviewPopupSeekClickAt <= ReviewPopupDoubleClickSeconds &&
                deltaX * deltaX + deltaY * deltaY <=
                    ReviewPopupDoubleClickDistance * ReviewPopupDoubleClickDistance;
            _lastReviewPopupSeekClickAt = _inputClockSeconds;
            _lastReviewPopupSeekClickPoint = point;

            if (isDoubleClick)
            {
                _session.CloseReviewChartPopup();
                _reviewPopupSeekDragging = false;
                _lastReviewPopupSeekClickAt = double.NegativeInfinity;
            }
            else
            {
                _reviewPopupSeekDragging = true;
            }
        }
    }

    private void HandleReadOnlyChartPopupClick(Point point)
    {
        if (PopupTrendChartRenderer.GetReviewChartPopupCloseHit(point))
        {
            _session.CloseReviewChartPopup();
            _reviewPopupSeekDragging = false;
            ResetReadOnlyChartPopupDoubleClick();
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupBackToLiveHit(point))
        {
            if (IsLocalPlayUseKind() &&
                _session.CurrentMode.Kind == GoAppModeKind.Playing &&
                _session.IsLocalReplayMode)
            {
                _session.ReturnLocalReplayToLive();
                _session.CloseReviewChartPopup();
                _reviewPopupSeekDragging = false;
                ResetReadOnlyChartPopupDoubleClick();
            }
            else if (_session.UseKind == GoAppUseKind.CgosClient &&
                     _session.CgosConnectionFlowKind == CgosConnectionFlowKind.Watching &&
                     _cgosGameObservation.IsReplayMode)
            {
                _cgosGameObservation.ReturnToLive();
                _session.CloseReviewChartPopup();
                _reviewPopupSeekDragging = false;
                ResetReadOnlyChartPopupDoubleClick();
            }
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupAutoUpdateHit(point))
        {
            var moveCount = _session.UseKind == GoAppUseKind.CgosClient
                ? _cgosGameObservation.MoveCount
                : _session.CurrentGameRecord.Moves.Count;
            _session.ToggleLiveChartAutoUpdate(moveCount);
            ResetReadOnlyChartPopupDoubleClick();
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupScoreToggleHit(point))
        {
            _session.TogglePopupScoreVisibility();
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupWinRateToggleHit(point))
        {
            _session.TogglePopupWinRateVisibility();
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupCommentToggleHit(point))
        {
            _session.TogglePopupCommentVisibility();
            return;
        }

        if (_session.IsPopupCommentVisible &&
            PopupTrendChartRenderer.GetReviewChartPopupCommentMoveStepButtonHit(point) is { } commentMoveStep)
        {
            TrySeekReadOnlyAdjacentComment(commentMoveStep);
            ResetReadOnlyChartPopupDoubleClick();
            return;
        }

        if (_session.IsPopupCommentVisible &&
            PopupTrendChartRenderer.GetReviewChartPopupCommentPageStepButtonHit(point) is { } commentPageStep)
        {
            _session.ChangeCommentPage(commentPageStep);
            return;
        }

        if (_session.IsPopupCommentVisible &&
            CanEditCompletedLocalGameComment() &&
            PopupTrendChartRenderer.GetReviewChartPopupCommentEditButtonHit(point))
        {
            OpenCommentEditor(_session, _session.LocalDisplayMoveIndex);
            return;
        }

        if (PopupTrendChartRenderer.GetReviewChartPopupStepButtonHit(point) is { } popupStep &&
            TryGetReadOnlyChartNavigation(out var currentMoveIndex, out var maximumMoveIndex))
        {
            var targetMoveIndex = popupStep switch
            {
                int.MinValue => 0,
                int.MaxValue => maximumMoveIndex,
                _ => Math.Clamp(currentMoveIndex + popupStep, 0, maximumMoveIndex),
            };
            SeekReadOnlyChartPopup(targetMoveIndex);
            ResetReadOnlyChartPopupDoubleClick();
            return;
        }

        if (_session.UseKind == GoAppUseKind.CgosClient &&
            _session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result &&
            PopupTrendChartRenderer.GetReviewChartPopupSeekMove(
                point,
                _cgosGameObservation.IsFinished
                    ? _cgosGameObservation.MoveCount
                    : _session.GetLiveChartVisibleMoveCount(_cgosGameObservation.MoveCount)) is { } moveIndex)
        {
            HandleReadOnlyChartPopupSeekClick(
                point,
                moveIndex);
            return;
        }

        if (IsLocalPlayUseKind() &&
            _session.CurrentMode.Kind is GoAppModeKind.Playing or GoAppModeKind.GameOver &&
            PopupTrendChartRenderer.GetReviewChartPopupSeekMove(
                point,
                _session.CurrentMode.Kind == GoAppModeKind.GameOver
                    ? _session.CurrentGameRecord.Moves.Count
                    : _session.GetLiveChartVisibleMoveCount(_session.CurrentGameRecord.Moves.Count)) is { } localMoveIndex)
        {
            HandleReadOnlyChartPopupSeekClick(
                point,
                localMoveIndex);
        }
    }

    private void HandleReadOnlyChartPopupSeekClick(Point point, int moveIndex)
    {
        var deltaX = point.X - _lastReviewPopupSeekClickPoint.X;
        var deltaY = point.Y - _lastReviewPopupSeekClickPoint.Y;
        var firstMoveIndex = _lastReadOnlyChartPopupSeekMoveIndex;
        var isDoubleClick =
            firstMoveIndex is { } &&
            firstMoveIndex.Value < GetReadOnlyChartCurrentMoveCount() &&
            _inputClockSeconds - _lastReviewPopupSeekClickAt <= ReviewPopupDoubleClickSeconds &&
            deltaX * deltaX + deltaY * deltaY <=
                ReviewPopupDoubleClickDistance * ReviewPopupDoubleClickDistance;

        if (isDoubleClick)
        {
            SeekReadOnlyChartPopup(firstMoveIndex!.Value);
            _session.CloseReviewChartPopup();
            _reviewPopupSeekDragging = false;
            ResetReadOnlyChartPopupDoubleClick();
        }
        else
        {
            SeekReadOnlyChartPopup(moveIndex);
            _reviewPopupSeekDragging = true;
            _lastReviewPopupSeekClickAt = _inputClockSeconds;
            _lastReviewPopupSeekClickPoint = point;
            _lastReadOnlyChartPopupSeekMoveIndex = moveIndex;
        }
    }

    private void SeekReadOnlyChartPopup(int moveIndex)
    {
        if (_session.UseKind == GoAppUseKind.CgosClient &&
            _session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result)
        {
            _cgosGameObservation.SeekReplay(moveIndex);
        }
        else if (IsLocalPlayUseKind() &&
                 _session.CurrentMode.Kind is GoAppModeKind.Playing or GoAppModeKind.GameOver)
        {
            if (_session.CurrentMode.Kind == GoAppModeKind.GameOver)
                _session.SeekLocalReviewTimeline(moveIndex);
            else
                _session.SeekLocalReplay(moveIndex);
        }
    }

    private bool TrySeekReadOnlyAdjacentComment(int direction)
    {
        if (!TryGetReadOnlyChartNavigation(out var currentMoveIndex, out var maximumMoveIndex))
        {
            return false;
        }

        IReadOnlyList<GoGameMove> moves;
        if (_session.UseKind == GoAppUseKind.CgosClient)
        {
            moves = _cgosGameObservation.Moves;
        }
        else
        {
            moves = _session.CurrentGameRecord.Moves;
        }

        var targetMoveNumber = MoveCommentNavigator.FindAdjacent(
            moves,
            currentMoveIndex,
            direction,
            maximumMoveIndex);
        if (targetMoveNumber is not { } target)
        {
            return false;
        }

        SeekReadOnlyChartPopup(target);
        _session.ResetCommentPage();
        return true;
    }

    private bool TryMoveReviewAdjacentComment(int direction)
    {
        var targetMoveNumber = MoveCommentNavigator.FindAdjacent(
            _session.ReviewMoves,
            _session.ReviewMoveIndex,
            direction,
            _session.ReviewMoveCount);
        if (targetMoveNumber is not { } target)
        {
            return false;
        }

        MoveReview(target - _session.ReviewMoveIndex);
        return true;
    }

    private int GetReadOnlyChartCurrentMoveCount() =>
        _session.UseKind == GoAppUseKind.CgosClient
            ? _cgosGameObservation.MoveCount
            : _session.CurrentGameRecord.Moves.Count;

    private bool TryGetReadOnlyChartNavigation(
        out int currentMoveIndex,
        out int maximumMoveIndex)
    {
        if (_session.UseKind == GoAppUseKind.CgosClient &&
            _session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result)
        {
            currentMoveIndex = _cgosGameObservation.DisplayMoveIndex;
            maximumMoveIndex = _cgosGameObservation.IsFinished
                ? _cgosGameObservation.MoveCount
                : _session.GetLiveChartVisibleMoveCount(_cgosGameObservation.MoveCount);
            return true;
        }

        if (IsLocalPlayUseKind() &&
            _session.CurrentMode.Kind is GoAppModeKind.Playing or GoAppModeKind.GameOver)
        {
            currentMoveIndex = _session.CurrentMode.Kind == GoAppModeKind.GameOver
                ? _session.LocalReviewTimelineIndex
                : _session.LocalDisplayMoveIndex;
            maximumMoveIndex = _session.CurrentMode.Kind == GoAppModeKind.GameOver
                ? _session.LocalReviewTimelineMaximum
                : _session.GetLiveChartVisibleMoveCount(_session.CurrentGameRecord.Moves.Count);
            return true;
        }

        currentMoveIndex = 0;
        maximumMoveIndex = 0;
        return false;
    }

    private void ResetReadOnlyChartPopupDoubleClick()
    {
        _lastReviewPopupSeekClickAt = double.NegativeInfinity;
        _lastReadOnlyChartPopupSeekMoveIndex = null;
    }

    private void UpdateReviewPopupSeekDrag(MouseState mouse, Point point)
    {
        if (_session.ActiveWindowId != ActiveWindowId.ReviewChartPopup ||
            !_session.IsReviewChartPopupOpen || mouse.LeftButton != ButtonState.Pressed)
        {
            _reviewPopupSeekDragging = false;
            return;
        }

        if (!_reviewPopupSeekDragging)
        {
            return;
        }

        if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
        {
            if (PopupTrendChartRenderer.GetReviewChartPopupSeekMove(point, _session.ReviewMoveCount) is { } reviewMoveIndex &&
                reviewMoveIndex != _session.ReviewMoveIndex)
            {
                MoveReview(reviewMoveIndex - _session.ReviewMoveIndex);
            }
            return;
        }

        if (_session.UseKind == GoAppUseKind.CgosClient &&
            _session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result &&
            PopupTrendChartRenderer.GetReviewChartPopupSeekMove(
                point,
                _cgosGameObservation.IsFinished
                    ? _cgosGameObservation.MoveCount
                    : _session.GetLiveChartVisibleMoveCount(_cgosGameObservation.MoveCount)) is { } cgosMoveIndex)
        {
            _cgosGameObservation.SeekReplay(cgosMoveIndex);
            return;
        }

        if (IsLocalPlayUseKind() &&
            _session.CurrentMode.Kind is GoAppModeKind.Playing or GoAppModeKind.GameOver &&
            PopupTrendChartRenderer.GetReviewChartPopupSeekMove(
                point,
                _session.CurrentMode.Kind == GoAppModeKind.GameOver
                    ? _session.CurrentGameRecord.Moves.Count
                    : _session.GetLiveChartVisibleMoveCount(_session.CurrentGameRecord.Moves.Count)) is { } localMoveIndex)
        {
            _session.SeekLocalReplay(localMoveIndex);
        }
    }

    private void OpenCommentEditor(GoAppSession session, int moveIndex)
    {
        if (session.CurrentMode.Kind == GoAppModeKind.Reviewing && !session.HasReviewGameRecord)
            return;
        if (session.CurrentMode.Kind == GoAppModeKind.GameOver && !CanEditCompletedLocalGameComment())
            return;
        if (session.CurrentMode.Kind is not (GoAppModeKind.Reviewing or GoAppModeKind.VariationEditing or GoAppModeKind.GameOver))
            return;

        _commentEditorSession = session;
        _commentEditorMoveIndex = Math.Clamp(moveIndex, 0, session.CurrentGameRecord.Moves.Count);
        // レビューの 0 手目は、盤面復元用の CurrentGameRecord ではなく、SGF 全体を保持する
        // レビュー用レコードから読む。表示と編集ダイアログで参照先を一致させる。
        var initialComment =
            session.CurrentMode.Kind == GoAppModeKind.Reviewing && _commentEditorMoveIndex == 0
                ? session.ReviewRootComment
                : session.CurrentGameRecord.GetComment(_commentEditorMoveIndex);
        _commentTextArea.Begin(initialComment);
        _commentEditorInitialText = initialComment;
        _commentEditorComposition = TextCompositionState.Empty;
        _previousCommentEditorKeyboard = Keyboard.GetState();
        _isCommentEditorOpen = true;
        _session.ActivateModalWindow(ActiveWindowId.CommentEditor);
    }

    private void UpdateCommentEditorKeyboard(KeyboardState keyboard, GameTime gameTime)
    {
        var action = _commentTextArea.HandleKeyboard(
            keyboard,
            _previousCommentEditorKeyboard,
            gameTime,
            _clipboardService,
            multiline: true);
        if (action == TextBoxKeyboardAction.Commit)
            CommitCommentEditor(saveToFile: true);
        _previousCommentEditorKeyboard = keyboard;
    }

    private void CommitCommentEditor(bool saveToFile = false)
    {
        var saved = _commentEditorSession?.CurrentMode.Kind switch
        {
            GoAppModeKind.Reviewing => _commentEditorSession.TrySetReviewComment(_commentEditorMoveIndex, _commentTextArea.Text),
            GoAppModeKind.VariationEditing => _commentEditorSession.TrySetVariationComment(_commentEditorMoveIndex, _commentTextArea.Text),
            GoAppModeKind.GameOver => _commentEditorSession.CurrentGameRecord.TrySetComment(_commentEditorMoveIndex, _commentTextArea.Text),
            _ => false,
        };
        if (saved)
        {
            GuiOperationLog.User("Applied SGF comment", $"move={_commentEditorMoveIndex}; characters={_commentTextArea.Text.Length}");
            if (saveToFile && _commentEditorSession is not null)
            {
                if (_commentEditorSession.CurrentMode.Kind == GoAppModeKind.GameOver)
                    SaveCompletedLocalGameCommentSgf();
                else if (SaveReviewSgf() && _commentEditorSession.CurrentMode.Kind == GoAppModeKind.Reviewing)
                    _commentEditorSession.MarkReviewCommentsSaved();
            }
        }
        CancelCommentEditor();
    }

    private void CancelCommentEditor()
    {
        _isCommentEditorOpen = false;
        _session.DeactivateModalWindow(ActiveWindowId.CommentEditor);
        _commentEditorMoveIndex = 0;
        _commentEditorSession = null;
        _commentEditorComposition = TextCompositionState.Empty;
        _commentEditorInitialText = "";
        _commentTextArea.Clear();
    }

    private void BeginReviewExit(ReviewExitAction action)
    {
        if (_session.HasUnsavedReviewCommentChanges)
        {
            _pendingReviewExitAction = action;
            _isReviewUnsavedChangesConfirmationOpen = true;
            _session.ActivateModalWindow(ActiveWindowId.ReviewUnsavedChangesConfirmation);
            return;
        }
        CompleteReviewExit(action);
    }

    private void SavePendingReviewExit()
    {
        if (SaveReviewSgf())
        {
            _session.MarkReviewCommentsSaved();
            CompletePendingReviewExit(discardChanges: false);
        }
    }

    private void CompletePendingReviewExit(bool discardChanges)
    {
        if (discardChanges) _session.MarkReviewCommentsSaved();
        var action = _pendingReviewExitAction;
        CancelPendingReviewExit();
        if (action is { } value) CompleteReviewExit(value);
    }

    private void CancelPendingReviewExit()
    {
        _isReviewUnsavedChangesConfirmationOpen = false;
        _session.DeactivateModalWindow(ActiveWindowId.ReviewUnsavedChangesConfirmation);
        _pendingReviewExitAction = null;
    }

    private void CompleteReviewExit(ReviewExitAction action)
    {
        if (action == ReviewExitAction.UsePosition)
            _session.FinishReviewing();
        else
        {
            _session.ReturnFromReviewingToResting();
            if (_session.UseKind == GoAppUseKind.CgosClient)
                _session.ReturnToCgosConnectionScreen();
        }
    }

    private void ImportSgf()
    {
        var fileName = _fileDialogService.OpenFile(new OpenFileDialogOptions
        {
            CheckFileExists = true,
            DefaultExtension = "sgf",
            Filters =
            [
                new FileDialogFilter("SGF files", ["*.sgf"]),
                new FileDialogFilter("All files", ["*.*"]),
            ],
            InitialDirectory = GetInitialSgfDirectory(),
            Title = "Load SGF game record",
        });

        if (fileName is null)
        {
            return;
        }

        try
        {
            var record = SgfGameRecordConverter.FromSgf(File.ReadAllText(fileName, Encoding.UTF8));
            RememberSgfDirectory(fileName);
            StartReviewingGameRecord(record, "SGF input", fileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SgfParseException or ArgumentOutOfRangeException)
        {
            ShowMessage(ex.Message, "SGF input");
        }
    }

    private void ExportSgf() =>
        ExportSgf(_session.CurrentGameRecord, _session.LocalMatchSgfFileName);

    /// <summary>
    /// 指定された棋譜を Local と共通の保存フローで SGF 出力します。
    /// </summary>
    private bool ExportSgf(
        GoGameRecord record,
        string fileName,
        bool markCurrentResultSaved = true,
        Action<string>? onSaved = null)
    {
        var selectedFileName = _fileDialogService.SaveFile(new SaveFileDialogOptions
        {
            AddExtension = true,
            CheckPathExists = true,
            DefaultExtension = "sgf",
            Filters =
            [
                new FileDialogFilter("SGF files", ["*.sgf"]),
                new FileDialogFilter("All files", ["*.*"]),
            ],
            InitialDirectory = GoRecordFolders(_session.UseKind == GoAppUseKind.CgosClient ? "cgos" :
                _session.CurrentMode.Kind == GoAppModeKind.Reviewing ? "review" : "local-match")
                .FirstOrDefault(Directory.Exists) ?? AppContext.BaseDirectory,
            InitialFileName = fileName,
            OverwritePrompt = true,
            Title = "Save SGF game record",
        });

        if (selectedFileName is null)
        {
            return false;
        }

        try
        {
            var savedRecord = record.Clone();
            savedRecord.GameComment = global::GameOasis.Shared.GameRecords.RecordEngineOptions.WithDefinitions(record.GameComment, Path.GetDirectoryName(Path.GetFullPath(selectedFileName))!);
            var sgf = SgfGameRecordConverter.ToSgf(savedRecord);
            File.WriteAllText(selectedFileName, sgf, Encoding.UTF8);
            RememberSgfDirectory(selectedFileName);
            RefreshSgfAutoSaveState();
            if (markCurrentResultSaved)
                MarkCurrentResultSgfSaved();
            onSaved?.Invoke(selectedFileName);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowMessage(ex.Message, "SGF output");
            return false;
        }
    }

    private void ToggleSgfAutoSave()
    {
        var enabled = !_session.IsSgfAutoSaveEnabled;
        try
        {
            ApplicationSettings.SaveSgfAutoSaveEnabled(enabled);
            _session.SetSgfAutoSaveEnabled(enabled);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _session.SetSgfAutoSaveStatus("SAVE FAILED");
            ApplicationErrorLog.Write("SGF AUTO SAVE", "Could not save the auto-save setting.", ex);
        }
    }

    private void RefreshSgfAutoSaveState()
    {
        var available = GoRecordFolders("local-match").Concat(GoRecordFolders("cgos")).Any(Directory.Exists);
        _session.SetSgfAutoSaveAvailability(available);
        _session.SetSgfAutoSaveEnabled(available && ApplicationSettings.Current.IsSgfAutoSaveEnabled);
    }

    private bool AutoSaveSgf(GoGameRecord record, string fileName, string use = "local-match")
    {
        foreach (var directory in GoRecordFolders(use))
        {
            try
            {
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, Path.GetFileName(fileName));
                var savedRecord = record.Clone();
                savedRecord.GameComment = global::GameOasis.Shared.GameRecords.RecordEngineOptions.WithDefinitions(record.GameComment, directory);
                var sgf = SgfGameRecordConverter.ToSgf(savedRecord);
                WriteAutoSavedSgf(path, sgf);
                global::GameOasis.Shared.GameRecords.GameRecordStorage.ReportUsedDirectory(OasisGoRecordFolders.RoomId(use), directory);
                _session.SetSgfAutoSaveStatus("AUTO SAVED");
                GuiOperationLog.User("Automatically saved SGF", path);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                ApplicationErrorLog.Write("SGF AUTO SAVE", "Could not save the SGF game record at " + directory, ex);
            }
        }
        _session.SetSgfAutoSaveStatus("SAVE FAILED");
        return false;
    }

    private static void WriteAutoSavedSgf(string path, string sgf)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, sgf, Encoding.UTF8);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    private void MarkCurrentResultSgfSaved()
    {
        if (_session.UseKind == GoAppUseKind.LocalPlay &&
            _session.CurrentMode.Kind == GoAppModeKind.GameOver)
        {
            _session.SetLocalResultSgfSaved(true);
        }
        else if (_session.UseKind == GoAppUseKind.CgosClient &&
                 (_session.CgosConnectionFlowKind == CgosConnectionFlowKind.Result ||
                  _session.CurrentMode.Kind == GoAppModeKind.Reviewing && _session.IsReviewResultPosition))
        {
            _session.SetCgosResultSgfSaved(true);
        }
    }

    private static string GetInitialSgfDirectory() =>
        Directory.Exists(ApplicationSettings.Current.SgfSaveDirectory)
            ? ApplicationSettings.Current.SgfSaveDirectory
            : AppContext.BaseDirectory;

    private static void RememberSgfDirectory(string fileName)
    {
        var directory = Path.GetDirectoryName(fileName);
        if (string.IsNullOrWhiteSpace(directory) ||
            string.Equals(directory, ApplicationSettings.Current.SgfSaveDirectory, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            ApplicationSettings.SaveSgfDirectory(directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ApplicationErrorLog.Write("SGF SETTINGS", "Could not remember the SGF folder.", ex);
        }
    }

    private bool SaveReviewSgf()
    {
        if (string.IsNullOrWhiteSpace(_reviewSgfFilePath))
        {
            return ExportSgf(
                _session.CurrentGameRecord,
                $"kifuwarabe-go-commented-{DateTime.Now:yyyyMMdd-HHmmss}.sgf",
                onSaved: path => _reviewSgfFilePath = path);
        }

        try
        {
            File.WriteAllText(_reviewSgfFilePath, SgfGameRecordConverter.ToSgf(_session.CurrentGameRecord), Encoding.UTF8);
            RememberSgfDirectory(_reviewSgfFilePath);
            RefreshSgfAutoSaveState();
            GuiOperationLog.User("Overwrote reviewed SGF", _reviewSgfFilePath);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowMessage(ex.Message, "SGF output");
            return false;
        }
    }

    private bool CanEditCompletedLocalGameComment() =>
        _session.CurrentMode.Kind == GoAppModeKind.GameOver &&
        _session.UseKind is GoAppUseKind.LocalPlay or GoAppUseKind.LocalApps &&
        GoRecordFolders("local-match").Any(Directory.Exists) &&
        !string.IsNullOrWhiteSpace(_session.LocalMatchSgfFileName);

    private bool SaveCompletedLocalGameCommentSgf()
    {
        if (!CanEditCompletedLocalGameComment()) return false;

        var name = Path.GetFileName(_session.LocalMatchSgfFileName);
        var paths = GoRecordFolders("local-match").Where(Directory.Exists).Select(directory => Path.Combine(directory, name)).ToArray();
        var path = paths.FirstOrDefault(File.Exists) ?? paths.FirstOrDefault();
        if (path is null) return false;
        try
        {
            WriteAutoSavedSgf(path, SgfGameRecordConverter.ToSgf(_session.CurrentGameRecord));
            _session.SetLocalResultSgfSaved(true);
            _session.SetSgfAutoSaveStatus("SAVED");
            GuiOperationLog.User("Saved edited local SGF comment", path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _session.SetSgfAutoSaveStatus("SAVE FAILED");
            ApplicationErrorLog.Write("SGF COMMENT SAVE", "Could not save the edited local game comment.", ex);
            ShowMessage(ex.Message, "SGF output");
            return false;
        }
    }

}
