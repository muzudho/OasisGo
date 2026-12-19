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
    private bool TryHandleCgosScreenClick(Point point, MouseState mouse)
    {
        if (_session.UseKind != GoAppUseKind.CgosClient) return false;
        if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing && TryHandleReviewClick(point))
        {
            _previousMouse = mouse;
            return true;
        }

        // 前面の GTP ダイアログは、背後に残る PLAYER SELECT より先に入力を受け取る。
        // PLAYER 編集からエンジン選択を開くと、背後のダイアログの状態は意図的に保持される。
        if (TryHandleGtpEngineEditPanelClick(point) || TryHandleGtpEngineSelectionDialogClick(point))
        {
            _previousMouse = mouse;
            return true;
        }

        if (_session.IsPlayerSelectionDialogOpen)
        {
            TryHandlePlayerSelectionDialogClick(point);
            _previousMouse = mouse;
            return true;
        }

        if (_session.IsCgosAdminPlayerSelectionDialogOpen)
        {
            if (CgosUi!.LoginPage.PlayerDialogCancelButton.IsHit(point))
            {
                _session.CancelCgosAdminPlayerSelectionDialog();
            }
            else if (CgosUi!.LoginPage.PlayerDialogSelectButton.IsHit(point))
            {
                _session.CommitCgosAdminPlayerSelectionDialog();
            }
            else if (CgosUi!.LoginPage.PlayerDialogPreviousButton.IsHit(point))
            {
                _session.MoveCgosAdminPlayerSelectionPage(-1);
            }
            else if (CgosUi!.LoginPage.PlayerDialogNextButton.IsHit(point))
            {
                _session.MoveCgosAdminPlayerSelectionPage(1);
            }
            else if (CgosUi!.GetCgosAdminPlayerDialogItemHit(point, _session) is { } playerIndex)
            {
                _session.SelectCgosAdminPlayerDialogItem(playerIndex);
            }

            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result &&
            _session.MoveInformationDisplayMode == MoveInformationDisplayMode.Comment &&
            MoveCommentPanelRenderer.GetCgosCommentMoveStepButtonHit(point) is { } cgosCommentMoveStep)
        {
            TrySeekReadOnlyAdjacentComment(cgosCommentMoveStep);
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result &&
            _session.MoveInformationDisplayMode == MoveInformationDisplayMode.Comment &&
            MoveCommentPanelRenderer.GetCgosCommentPageStepButtonHit(point) is { } cgosCommentPageStep)
        {
            _session.ChangeCommentPage(cgosCommentPageStep);
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result &&
            MoveTrendChartRenderer.GetCgosMoveInformationDisplayModeButtonHit(point) is { } cgosInformationMode)
        {
            _session.SetMoveInformationDisplayMode(cgosInformationMode);
            GuiOperationLog.User("Changed CGOS move information display", $"mode={cgosInformationMode}");
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result &&
            MoveTrendChartRenderer.GetCgosTrendDisplayModeButtonHit(point, _session.MoveTrendDisplayMode) is { } trendMode)
        {
            _session.SetMoveTrendDisplayMode(trendMode);
            GuiOperationLog.User("Changed CGOS trend display", $"mode={trendMode}");
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result &&
            PopupTrendChartRenderer.GetCgosLiveChartPopupOpenHit(point))
        {
            ResetReadOnlyChartPopupDoubleClick();
            _session.OpenCgosLiveChartPopup();
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind == CgosConnectionFlowKind.Watching &&
            TryHandleCgosHumanPlayerClick(point))
        {
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind == CgosConnectionFlowKind.Watching &&
            CgosUi!.WatchPage.LeaveViewButton.IsHit(point))
        {
            CgosRuntime?.LeaveWatch();
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind == CgosConnectionFlowKind.Result)
        {
            var cgosWatchingScreen = CgosUi!.WatchPage;
            if (cgosWatchingScreen.ReviewButton.IsHit(point))
            {
                StartReviewingCgosResult();
            }
            else if (_session.IsSgfAutoSaveAvailable &&
                     cgosWatchingScreen.ExportSgfButton.IsHit(point))
            {
                ToggleSgfAutoSave();
                if (_session.IsSgfAutoSaveEnabled)
                {
                    _lastAutoSavedCgosGameId = null;
                    TryAutoSaveCgosGame();
                }
            }
            else if (!_session.IsSgfAutoSaveAvailable &&
                     cgosWatchingScreen.ExportSgfButton.IsHit(point))
            {
                ExportSgf(
                    _cgosGameObservation.CreateGameRecord(),
                    CgosSgfFileNameBuilder.Create(_session.SelectedCgosConnectionProfile, _cgosGameObservation));
            }
            else if (cgosWatchingScreen.LeaveViewButton.IsHit(point))
            {
                _session.ReturnToCgosConnectionScreen();
            }

            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind == CgosConnectionFlowKind.Watching)
        {
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionOrderEditor.IsOpen)
        {
            TryHandleCgosConnectionOrderEditorClick(point);
            _previousMouse = mouse;
            return true;
        }

        if (TryHandleCgosConnectionEditPanelClick(point))
        {
            _previousMouse = mouse;
            return true;
        }

        if (_session.CgosConnectionFlowKind == CgosConnectionFlowKind.ConnectionStart)
        {
            if (_session.IsCgosPracticeResignConfirmationPending)
            {
                if (CgosUi!.LoginPage.PracticeResignCancelButton.IsHit(point))
                {
                    _session.CancelCgosPracticeResignConfirmation();
                }
                else if (CgosUi!.LoginPage.PracticeResignConfirmButton.IsHit(point))
                {
                    SendCgosPracticeUnexpectedGameResign();
                }
            }
            else if (_session.IsQuickClientIdentitySelectionPanelOpen)
            {
                var quickSelection = EntryProfilesScreen.Default.QuickSelection;
                if (quickSelection.CancelButton.IsHit(point)) _session.CancelQuickClientIdentitySelectionPanel();
                else if (quickSelection.SelectButton.IsHit(point)) _session.CommitQuickClientIdentitySelection();
                else if (quickSelection.GetItemHit(point, _session.GetQuickClientIdentitySelectionTargets(_session.QuickClientIdentitySelectionStone, _session.QuickClientIdentitySelectionIsCgos).Count) is { } targetIndex) _session.SelectQuickClientIdentity(targetIndex);
            }
            else if (RandomSeedRowComponent.Cgos.GetCgosHit(point,
                         _session.SupportsCgosRandomSeed(GoStone.Black) && !_session.IsCgosBlackConnectionRunning,
                         _session.IsCgosPlayer2InputEnabled &&
                         _session.SupportsCgosRandomSeed(GoStone.White) &&
                         !_session.IsCgosWhiteConnectionRunning) is { } cgosSeedStone)
            {
                EditCgosRandomSeed(cgosSeedStone);
            }
            else if (_presentationServices!.Presentation.TryToggleCgosPasswordVisibility(point, _session.IsCgosPlayer2InputEnabled))
            {
                // Password visibility changes without moving the text-edit caret.
            }
            else if (CgosUi!.GetCgosCredentialFieldHit(point) is { } credential &&
                (credential.Stone == GoStone.Black || _session.IsCgosPlayer2InputEnabled))
            {
                BeginOrMoveCgosCredentialEdit(point, credential.Stone, credential.Field);
            }
            else
            {
                EndCgosCredentialEdit();
                CgosUi!.LoginPage.UpdateGameInProgressButtons(_session.IsCgosGameInProgress, _session.IsCgosPracticeUnexpectedGameInProgress);
                if (CgosUi!.LoginPage.LobbyButton.IsHit(point)) ReturnToLobbyWithConnections();
                else if (CgosUi!.LoginPage.BackButton.IsHit(point))
                {
                    _session.ReturnToCgosConnectionProfiles();OpenCgosGameServerSelector();
                }
                else if (CgosUi!.GetCgosPlayer2InputCheckHit(point, !_session.IsCgosWhiteConnectionRunning))
                {
                    _session.ToggleCgosPlayer2Input();
                }
                else if (CgosUi!.GetCgosAdminInputCheckHit(point, !_session.IsCgosAdminRunning))
                {
                    _session.ToggleCgosAdminInput();
                }
                else if (CgosUi!.GetCgosConnectionEngineSelectButtonHit(point, _session) is { } engineStone)
                {
                    _session.OpenCgosPlayerSelectionDialog(engineStone);
                }
                else if (_session.IsCgosAdminInputEnabled &&
                         _session.CgosConnectionProfiles.Count > 0 &&
                         CgosUi!.LoginPage.AdminConnectButton.IsHit(point))
                {
                    ToggleCgosAdminProcess();
                }
                else if (_session.IsCgosAdminInputEnabled &&
                         _session.IsCgosAdminRunning &&
                         CgosUi!.LoginPage.AdminWhoButton.IsHit(point))
                {
                    CgosRuntime?.RequestAdminPlayers();
                }
                else if (_session.IsCgosAdminInputEnabled &&
                         CgosUi!.LoginPage.AdminWhitePlayerButton.IsHit(point))
                {
                    _session.OpenCgosAdminPlayerSelectionDialog(GoStone.White);
                }
                else if (_session.IsCgosAdminInputEnabled &&
                         CgosUi!.LoginPage.AdminBlackPlayerButton.IsHit(point))
                {
                    _session.OpenCgosAdminPlayerSelectionDialog(GoStone.Black);
                }
                else if (_session.CanSendCgosAdminMatch && CgosUi!.LoginPage.AdminMatchButton.IsHit(point))
                {
                    SendSelectedCgosAdminMatch();
                }
                else if (_session.CanSendCgosAdminMatch && CgosUi!.LoginPage.AdminSwapButton.IsHit(point))
                {
                    _session.SwapCgosAdminPlayers();
                }
                else if (!string.IsNullOrWhiteSpace(_session.CgosAdminLogDirectory) && CgosUi!.LoginPage.AdminCodeButton.IsHit(point))
                {
                    OpenCgosAdminLog();
                }
                else if (!string.IsNullOrWhiteSpace(_session.CgosAdminLogDirectory) && CgosUi!.LoginPage.AdminTailButton.IsHit(point))
                {
                    TailCgosAdminLog();
                }
                else if (_session.IsCgosGameInProgress &&
                         _session.IsCgosBlackConnectionRunning &&
                         CgosUi!.LoginPage.BlackResignButton.IsHit(point))
                {
                    SendCgosPlayerResign(GoStone.Black);
                }
                else if (_session.IsCgosPlayer2InputEnabled &&
                             _session.IsCgosPracticeUnexpectedGameInProgress &&
                             _session.IsCgosWhiteConnectionRunning &&
                             CgosUi!.LoginPage.WhiteResignButton.IsHit(point))
                {
                    _session.RequestCgosPracticeResignConfirmation();
                }
                else if ((_session.IsCgosBlackConnectionRunning || _session.SelectedCgosBlackEntryProfile is not null) &&
                         CgosUi!.LoginPage.BlackConnectButton.IsHit(point))
                {
                    ToggleCgosPlayerConnectionProcess(GoStone.Black);
                }
                else if (_session.IsCgosPlayer2InputEnabled &&
                         (_session.IsCgosWhiteConnectionRunning || _session.SelectedCgosWhiteGtpEngineProfile is not null) &&
                         CgosUi!.LoginPage.WhiteConnectButton.IsHit(point))
                {
                    ToggleCgosPlayerConnectionProcess(GoStone.White);
                }
                else if (!string.IsNullOrWhiteSpace(_session.CgosBlackConnectionLogDirectory) && CgosUi!.LoginPage.BlackCodeButton.IsHit(point))
                {
                    OpenCgosPlayerConnectionLog(GoStone.Black);
                }
                else if (!string.IsNullOrWhiteSpace(_session.CgosBlackConnectionLogDirectory) && CgosUi!.LoginPage.BlackTailButton.IsHit(point))
                {
                    TailCgosPlayerConnectionLog(GoStone.Black);
                }
                else if (_session.IsCgosPlayer2InputEnabled &&
                         !string.IsNullOrWhiteSpace(_session.CgosWhiteConnectionLogDirectory) &&
                         CgosUi!.LoginPage.WhiteCodeButton.IsHit(point))
                {
                    OpenCgosPlayerConnectionLog(GoStone.White);
                }
                else if (_session.IsCgosPlayer2InputEnabled &&
                         !string.IsNullOrWhiteSpace(_session.CgosWhiteConnectionLogDirectory) &&
                         CgosUi!.LoginPage.WhiteTailButton.IsHit(point))
                {
                    TailCgosPlayerConnectionLog(GoStone.White);
                }
            }

            _previousMouse = mouse;
            return true;
        }

        OpenCgosGameServerSelector();

        _previousMouse = mouse;
        return true;
    }

    private void UpdatePlayRoomKeyboard(KeyboardState keyboard, GameTime gameTime)
    {
        if (_session.UseKind != GoAppUseKind.CgosClient) return;
        if (_variationSession is not null || _session.CurrentMode.Kind == GoAppModeKind.Reviewing)
            UpdateGlobalKeyboardInput(keyboard);
        else
            UpdateCgosWatchingKeyboardInput(keyboard);
        UpdateCgosConnectionEditPanelByKeyboard(keyboard, gameTime);
        UpdateCgosCredentialByKeyboard(keyboard, gameTime);
        UpdateClientIdentityProfileEditTextBox(keyboard, gameTime);
        UpdateGtpEngineEditPanelByKeyboard(keyboard, gameTime);
    }

    private bool TryDrawCgosScreen(Point backgroundMousePosition)
    {
        if (_session.UseKind != GoAppUseKind.CgosClient) return false;
        if (_presentationServices is not null)
        {
            if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
                _presentationServices.Presentation.Draw(_session, backgroundMousePosition);
            else CgosModule?.Draw(backgroundMousePosition);
        }
        return true;
    }

    private void DrawPlayRoomNotifications()
    {
        if (_presentationServices is { } presentation)
            CgosRuntime?.DrawNotification(presentation.Stationery, Mouse.GetState().Position);
    }
}
