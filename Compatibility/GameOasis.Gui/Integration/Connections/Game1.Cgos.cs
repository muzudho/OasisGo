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
    private bool IsCgosConnectorRegistered => _lobbyGuiController.Connectors?.IsCgosRegistered ?? true;

    /// <summary>
    /// CGOS 観戦・結果画面で、通信を伴わないローカル表示操作を処理します。
    /// </summary>
    private void UpdateCgosWatchingKeyboardInput(KeyboardState keyboard)
    {
        if (!IsActive || !_inputArmed) return;

        if (_session.IsReviewChartPopupOpen &&
            (IsNewGlobalKeyPress(keyboard, Keys.Enter) || IsNewGlobalKeyPress(keyboard, Keys.Escape)))
        {
            _session.CloseReviewChartPopup();
            ResetReadOnlyChartPopupDoubleClick();
            _previousKeyboard = keyboard;
            return;
        }

        var canToggle = _session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result;
        var canHandleBoardLens = CanHandleBoardLensShortcut(canToggle);
        if (canHandleBoardLens && keyboard.IsKeyDown(Keys.L) && _previousKeyboard.IsKeyUp(Keys.L))
            ToggleBoardLens();
        else if (canHandleBoardLens && IsNewBoardLensNextKeyPress(keyboard))
            TryStepBoardLens(1);
        else if (canHandleBoardLens && IsNewBoardLensPreviousKeyPress(keyboard))
            TryStepBoardLens(-1);
        else if (canHandleBoardLens && IsNewBoardLensExitKeyPress(keyboard))
            TryDeactivateBoardLens();

        _previousKeyboard = keyboard;
    }

    private bool TryHandleCgosAdminPlayerSelectionDialogClick(Point point)
    {
        if (!_session.IsCgosAdminPlayerSelectionDialogOpen)
            return false;

        if (CgosUi!.LoginPage.PlayerDialogCancelButton.IsHit(point))
            _session.CancelCgosAdminPlayerSelectionDialog();
        else if (CgosUi!.LoginPage.PlayerDialogSelectButton.IsHit(point))
            _session.CommitCgosAdminPlayerSelectionDialog();
        else if (CgosUi!.LoginPage.PlayerDialogPreviousButton.IsHit(point))
            _session.MoveCgosAdminPlayerSelectionPage(-1);
        else if (CgosUi!.LoginPage.PlayerDialogNextButton.IsHit(point))
            _session.MoveCgosAdminPlayerSelectionPage(1);
        else if (CgosUi!.GetCgosAdminPlayerDialogItemHit(point, _session) is { } playerIndex)
            _session.SelectCgosAdminPlayerDialogItem(playerIndex);

        return true;
    }

    private bool TryHandleCgosConnectionEditPanelClick(Point point)
    {
        if (!_session.IsCgosConnectionEditPanelOpen)
        {
            return false;
        }

        if (_session.IsCgosConnectionEditDirty && CgosUi!.SelectConnectionPage.EditDiscardButton.IsHit(point))
        {
            EndCgosConnectionEditField();
            _cgosConnectionEditTextBox.Clear();
            _session.CloseCgosConnectionEditPanel();
            BeginDiscardTransition();
            return true;
        }

        if (CgosUi!.SelectConnectionPage.EditSaveButton.IsHit(point))
        {
            if (_session.IsCgosConnectionEditDirty)
            {
                if (SaveCgosConnectionEditDraft()) CloseCgosConnectionEditPanel();
            }
            else CloseCgosConnectionEditPanel();
            return true;
        }

        if (CgosUi!.GetCgosConnectionEditPanelFieldHit(point) is { } field)
        {
            BeginOrMoveCgosConnectionEditField(point, field);
            return true;
        }

        return true;
    }

    private void UpdateCgosConnectionEditPanelByKeyboard(KeyboardState keyboard, GameTime gameTime)
    {
        if (!IsActive || !_inputArmed) return;

        if (!_session.IsCgosConnectionEditPanelOpen)
        {
            _previousCgosConnectionKeyboard = keyboard;
            return;
        }

        if (keyboard.IsKeyDown(Keys.Tab) && _previousCgosConnectionKeyboard.IsKeyUp(Keys.Tab))
        {
            MoveCgosConnectionEditFocus(IsShiftDown(keyboard) ? -1 : 1);
            _previousCgosConnectionKeyboard = keyboard;
            return;
        }

        if (_session.ActiveCgosConnectionEditField is { } field)
        {
            switch (_cgosConnectionEditTextBox.HandleKeyboard(keyboard, _previousCgosConnectionKeyboard, gameTime, _clipboardService))
            {
                case TextBoxKeyboardAction.Commit:
                    EndCgosConnectionEditField();
                    break;
                case TextBoxKeyboardAction.Cancel:
                    CancelCgosConnectionEditField(field);
                    _session.SetCgosConnectionEditWarning("");
                    break;
                default:
                    SyncCgosConnectionEditField(field);
                    break;
            }

            _previousCgosConnectionKeyboard = keyboard;
            return;
        }

        if (keyboard.IsKeyDown(Keys.F5) && _previousCgosConnectionKeyboard.IsKeyUp(Keys.F5))
        {
            if (SaveCgosConnectionEditDraft())
                CloseCgosConnectionEditPanel();
        }

        _previousCgosConnectionKeyboard = keyboard;
    }

    private void ToggleCgosAdminProcess() => CgosRuntime?.Toggle(null);
    private void OpenCgosPlayerConnectionLog(GoStone stone) => CgosRuntime?.OpenLog(stone, tail: false);

    private void ToggleCgosPlayerConnectionProcess(GoStone stone)
    {
        var runtime = CgosRuntime;
        if (runtime is null) return;
        if (runtime.IsRunning(stone))
        {
            runtime.Toggle(stone);
            return;
        }

        var loginName = _session.GetCgosCredential(stone, CgosPlayerCredentialField.LoginName);
        var password = _session.GetCgosCredential(stone, CgosPlayerCredentialField.Password);
        if (string.IsNullOrWhiteSpace(loginName) || string.IsNullOrEmpty(password))
        {
            var field = string.IsNullOrWhiteSpace(loginName)
                ? CgosPlayerCredentialField.LoginName : CgosPlayerCredentialField.Password;
            _cgosCredentialTextBox.Begin(_session.GetCgosCredential(stone, field));
            _session.BeginCgosCredentialEdit(stone, field, _cgosCredentialTextBox.CaretIndex);
            SyncCgosCredentialSelection();
            ShowMessage(field == CgosPlayerCredentialField.Password
                ? "パスワードを入力して、CONNECT を押してください。"
                : "名前とパスワードを入力して、CONNECT を押してください。", "CGOS");
            return;
        }

        var target = _session.GetSelectedCgosClientIdentityProfile(stone);
        if (target is not null && (target.LoginName == loginName || string.IsNullOrWhiteSpace(target.LoginName)) &&
            (target.LoginPass != password || target.LoginName != loginName))
        {
            var profiles = _session.ClientIdentityProfiles.Select(profile => profile.Clone()).ToArray();
            var updated = profiles.Single(profile => profile.Id == target.Id);
            updated.LoginName = loginName;
            updated.LoginPass = password;
            try
            {
                _lobbyGuiController.SaveClientIdentities(profiles);
                var saved = _session.ClientIdentityProfiles.Single(profile => profile.Id == target.Id);
                saved.LoginName = loginName;
                saved.LoginPass = password;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                ShowMessage("パスワードの保存に失敗しました。設定を読み直してから再試行してください。", "CGOS");
                return;
            }
        }

        runtime.Toggle(stone);
    }
    private void TailCgosPlayerConnectionLog(GoStone stone) => CgosRuntime?.OpenLog(stone, tail: true);

    private void RefreshCgosWifiConnection()
    {
        _session.CgosWifiConnection = _readWifiConnection();
        _nextWifiRefreshUtc = DateTime.UtcNow.AddSeconds(2);
    }

    private bool CheckWifiBeforeCgosConnect()
    {
        RefreshCgosWifiConnection();
        var expected = _session.SelectedCgosConnectionProfile.ExpectedWifiSsid;
        var wifi = _session.CgosWifiConnection;
        if (wifi.AllowsConnection(expected)) return true;
        ShowMessage($"CGOS connection was not started.\nCurrent Wi-Fi: {wifi.DisplayName}\nExpected Wi-Fi: {expected}",
            "CHECK WI-FI");
        return false;
    }

    private void SendCgosPlayerResign(GoStone stone) => CgosRuntime?.Resign(stone);

    private bool TryHandleCgosMatchNotificationClick(Point point) => CgosRuntime?.ClickNotification(point) == true;

    private bool IsCgosConnectionWaitingScreen() =>
        !_isApplicationSettingsOpen &&
        _variationSession is null &&
        _session.CurrentMode.Kind != GoAppModeKind.Reviewing &&
        _session.CgosConnectionFlowKind == CgosConnectionFlowKind.ConnectionStart &&
        !_session.IsGtpEngineSelectionDialogOpen &&
        !_session.IsGtpEngineEditPanelOpen &&
        !_session.IsCgosAdminPlayerSelectionDialogOpen;

    private void SendSelectedCgosAdminMatch()
    {
        CgosRuntime?.RequestAdminMatch(_session.CgosAdminWhitePlayerName, _session.CgosAdminBlackPlayerName);
    }

    private void OpenCgosAdminLog() => CgosRuntime?.OpenLog(null, tail: false);
    private void TailCgosAdminLog() => CgosRuntime?.OpenLog(null, tail: true);

    private bool TryInputCgosConnectionEditCharacter(char character)
    {
        if (!_session.IsCgosConnectionEditPanelOpen || _session.ActiveCgosConnectionEditField is not { } field)
        {
            return false;
        }

        if (!_cgosConnectionEditTextBox.TryInputCharacter(character))
        {
            _session.SetCgosConnectionEditWarning("Text is too long.");
            return true;
        }

        SyncCgosConnectionEditField(field);
        UpdateCgosConnectionEditWarning();
        return true;
    }

    private void BeginOrMoveCgosConnectionEditField(Point point, CgosConnectionProfileEditField field)
    {
        var text = _session.ActiveCgosConnectionEditField == field
            ? _cgosConnectionEditTextBox.Text
            : _session.GetCgosConnectionEditFieldText(field);
        var caretIndex = _presentationServices?.Presentation.GetCgosConnectionEditPanelCaretIndex(point, field, text) ?? text.Length;

        if (_session.ActiveCgosConnectionEditField == field)
        {
            _cgosConnectionEditTextBox.BeginMouseSelection(caretIndex, IsShiftDown());
            SyncCgosConnectionEditField(field);
            return;
        }

        _cgosConnectionEditTextBox.Begin(text, caretIndex);
        _cgosConnectionEditTextBox.BeginMouseSelection(caretIndex, extendSelection: false);
        SyncCgosConnectionEditField(field);
        _session.BeginCgosConnectionEditField(field, _cgosConnectionEditTextBox.CaretIndex);
        UpdateCgosConnectionEditWarning();
    }

    private void MoveCgosConnectionEditFocus(int step)
    {
        var fields = Enum.GetValues<CgosConnectionProfileEditField>();
        var currentIndex = _session.ActiveCgosConnectionEditField is { } current
            ? Array.IndexOf(fields, current)
            : step > 0 ? -1 : 0;
        EndCgosConnectionEditField();
        BeginCgosConnectionEditField(fields[(currentIndex + step + fields.Length) % fields.Length]);
    }

    private void BeginCgosConnectionEditField(CgosConnectionProfileEditField field)
    {
        var text = _session.GetCgosConnectionEditFieldText(field);
        _cgosConnectionEditTextBox.Begin(text);
        _session.BeginCgosConnectionEditField(field, _cgosConnectionEditTextBox.CaretIndex);
        SyncCgosConnectionEditField(field);
        UpdateCgosConnectionEditWarning();
    }

    private void SyncCgosConnectionEditField(CgosConnectionProfileEditField field)
    {
        _session.SetCgosConnectionEditField(field, _cgosConnectionEditTextBox.Text, _cgosConnectionEditTextBox.CaretIndex);
        _session.SetCgosConnectionEditSelection(_cgosConnectionEditTextBox.SelectionStart, _cgosConnectionEditTextBox.SelectionLength);
    }

    private void EndCgosConnectionEditField()
    {
        if (_session.ActiveCgosConnectionEditField is not { })
        {
            return;
        }

        _session.EndCgosConnectionEditField();
        _cgosConnectionEditTextBox.Clear();
    }

    private void CancelCgosConnectionEditField(CgosConnectionProfileEditField field)
    {
        _cgosConnectionEditTextBox.Begin(_session.GetCgosConnectionEditFieldText(field));
        _session.EndCgosConnectionEditField();
        _cgosConnectionEditTextBox.Clear();
    }

    private bool SaveCgosConnectionEditDraft()
    {
        EndCgosConnectionEditField();
        if (!ValidateCgosConnectionEditDraft(out var profile, out var warning))
        {
            _session.SetCgosConnectionEditWarning(warning);
            return false;
        }

        _session.SaveCgosConnectionEditDraft(profile);
        _lobbyGuiController.SaveCgosConnections(_session.CgosConnectionProfiles);
        return true;
    }

    private void CloseCgosConnectionEditPanel()
    {
        _cgosConnectionEditTextBox.Clear();
        _session.CloseCgosConnectionEditPanel();
    }

    private bool ValidateCgosConnectionEditDraft(out CgosConnectionProfile profile, out string warning)
    {
        var draft = _session.CgosConnectionEditDraft;
        profile = draft with
        {
            DisplayName = draft.DisplayName.Trim(),
            Host = draft.Host.Trim(),
            Event = draft.Event.Trim(),
            Round = draft.Round.Trim(),
            Note = draft.Note.Trim(),
        };

        if (profile.ExpectedWifiSsid.Any(char.IsControl) ||
            System.Text.Encoding.UTF8.GetByteCount(profile.ExpectedWifiSsid) > 32)
        {
            warning = "The Wi-Fi SSID must be at most 32 UTF-8 bytes and contain no control characters.";
            return false;
        }

        warning=ValidateCgosDestinationDraft();
        if(warning.Length>0) return false;
        var port=int.Parse(_session.CgosConnectionPortDraft.Trim(),System.Globalization.CultureInfo.InvariantCulture);

        profile = profile with { Port = port };
        warning = "";
        return true;
    }

    private string ValidateCgosDestinationDraft()
    {
        var form=OasisGo.Connectors.Cgos.Application.UniversalForms.CgosDestinationForm.Definition;
        var values=form.Fields.ToDictionary(field=>field.Id,field=>_session.GetCgosConnectionEditFieldText(Enum.Parse<CgosConnectionProfileEditField>(field.Id)));
        return form.ValidateDraft(values) ?? "";
    }

    private void UpdateCgosConnectionEditWarning()
    {
        _session.SetCgosConnectionEditWarning(ValidateCgosDestinationDraft());
    }

    private bool TryHandleCgosHumanPlayerClick(Point point)
    {
        if (_session.SelectedCgosBlackEntryProfile?.Kind != EntryProfileKind.Human ||
            CgosRuntime?.IsRunning(GoStone.Black) != true ||
            !_cgosGameObservation.IsStarted ||
            _cgosGameObservation.IsFinished ||
            _cgosGameObservation.IsReplayMode)
        {
            return false;
        }

        var screen = CgosUi!.WatchPage;
        if (screen.HumanResignButton.IsHit(point))
        {
            SendCgosPlayerResign(GoStone.Black);
            return true;
        }

        var loginName = _session.GetCgosCredential(GoStone.Black, CgosPlayerCredentialField.LoginName);
        var humanColor = _cgosGameObservation.GetPlayerColor(loginName);
        if (humanColor == GoStone.Empty || humanColor != _cgosGameObservation.CurrentTurn ||
            CgosRuntime?.CanSubmitHumanMove != true)
        {
            return screen.HumanPassButton.IsHit(point);
        }

        if (screen.HumanPassButton.IsHit(point))
        {
            SendCgosHumanMove("pass", humanColor);
            return true;
        }

        if (!BoardRenderer.TryGetBoardIntersection(point, _cgosGameObservation.BoardSize, out var intersection))
            return false;
        if (!_cgosGameObservation.CanPlayLiveMove(intersection.X, intersection.Y, humanColor))
        {
            GuiOperationLog.User("Rejected illegal CGOS human move", $"gameId={_cgosGameObservation.GameId}; x={intersection.X}; y={intersection.Y}");
            return true;
        }

        SendCgosHumanMove(
            GtpCoordinate.FormatVertex(new GoPoint(intersection.X, intersection.Y), _cgosGameObservation.BoardSize),
            humanColor);
        return true;
    }

    private void SendCgosHumanMove(string vertex, GoStone humanColor) => CgosRuntime?.SubmitHumanMove(vertex, humanColor);

    private void SendCgosPracticeUnexpectedGameResign()
    {
        if (!_session.IsCgosPracticeUnexpectedGameInProgress || CgosRuntime?.ResignPracticeGame() != true)
        {
            _session.CancelCgosPracticeResignConfirmation();
            return;
        }
        _session.MarkCgosPracticeResignRequested();
    }

    private bool TryInputCgosCredentialCharacter(char character)
    {
        if (_session.CgosConnectionFlowKind != CgosConnectionFlowKind.ConnectionStart ||
            _session.IsGtpEngineSelectionDialogOpen ||
            _session.IsGtpEngineEditPanelOpen) return false;
        if (_session.ActiveCgosCredentialStone is not { } stone ||
            _session.ActiveCgosCredentialField is not { } field) return false;
        if (_cgosCredentialTextBox.TryInputCharacter(character))
        {
            _session.SetCgosCredential(stone, field, _cgosCredentialTextBox.Text, _cgosCredentialTextBox.CaretIndex);
            SyncCgosCredentialSelection();
        }
        return true;
    }

    private void EndCgosCredentialEdit()
    {
        _session.EndCgosCredentialEdit();
        _cgosCredentialTextBox.Clear();
    }

    private void BeginOrMoveCgosCredentialEdit(Point point, GoStone stone, CgosPlayerCredentialField field)
    {
        var text = _session.ActiveCgosCredentialStone == stone && _session.ActiveCgosCredentialField == field
            ? _cgosCredentialTextBox.Text
            : _session.GetCgosCredential(stone, field);
        var caret = _presentationServices?.Presentation.GetCgosCredentialCaretIndex(point, stone, field, text) ?? text.Length;
        if (_session.ActiveCgosCredentialStone != stone || _session.ActiveCgosCredentialField != field)
            _cgosCredentialTextBox.Begin(text, caret);
        _cgosCredentialTextBox.BeginMouseSelection(caret, IsShiftDown());
        _session.BeginCgosCredentialEdit(stone, field, _cgosCredentialTextBox.CaretIndex);
        SyncCgosCredentialSelection();
    }

    private void UpdateCgosCredentialByKeyboard(KeyboardState keyboard, GameTime gameTime)
    {
        if (!IsActive || !_inputArmed) return;

        if (_session.ActiveCgosCredentialStone is { } activeStone &&
            _session.ActiveCgosCredentialField is { } activeField &&
            keyboard.IsKeyDown(Keys.Tab) && _previousCgosCredentialKeyboard.IsKeyUp(Keys.Tab))
        {
            MoveCgosCredentialFocus(activeStone, activeField, IsShiftDown(keyboard) ? -1 : 1);
            _previousCgosCredentialKeyboard = keyboard;
            return;
        }

        if (_session.ActiveCgosCredentialStone is not { } stone ||
            _session.ActiveCgosCredentialField is not { } field)
        {
            _previousCgosCredentialKeyboard = keyboard;
            return;
        }

        switch (_cgosCredentialTextBox.HandleKeyboard(
                    keyboard,
                    _previousCgosCredentialKeyboard,
                    gameTime,
                    _clipboardService,
                    allowClipboardExport: field != CgosPlayerCredentialField.Password))
        {
            case TextBoxKeyboardAction.Commit:
            case TextBoxKeyboardAction.Cancel:
                EndCgosCredentialEdit();
                break;
            default:
                _session.SetCgosCredential(stone, field, _cgosCredentialTextBox.Text, _cgosCredentialTextBox.CaretIndex);
                SyncCgosCredentialSelection();
                break;
        }
        _previousCgosCredentialKeyboard = keyboard;
    }

    private void MoveCgosCredentialFocus(GoStone stone, CgosPlayerCredentialField field, int step)
    {
        var stops = new[]
        {
            (GoStone.Black, CgosPlayerCredentialField.LoginName),
            (GoStone.Black, CgosPlayerCredentialField.Password),
            (GoStone.White, CgosPlayerCredentialField.LoginName),
            (GoStone.White, CgosPlayerCredentialField.Password),
        };
        var currentIndex = Array.FindIndex(stops, stop => stop.Item1 == stone && stop.Item2 == field);
        EndCgosCredentialEdit();
        var next = stops[(currentIndex + step + stops.Length) % stops.Length];
        var text = _session.GetCgosCredential(next.Item1, next.Item2);
        _cgosCredentialTextBox.Begin(text);
        _session.BeginCgosCredentialEdit(next.Item1, next.Item2, _cgosCredentialTextBox.CaretIndex);
        SyncCgosCredentialSelection();
    }

    private void TryAutoSaveCgosGame()
    {
        if (!_session.IsSgfAutoSaveEnabled ||
            !_cgosGameObservation.IsFinished ||
            _lastAutoSavedCgosGameId == _cgosGameObservation.GameId)
        {
            return;
        }

        _lastAutoSavedCgosGameId = _cgosGameObservation.GameId;
        if (AutoSaveSgf(
            _cgosGameObservation.CreateGameRecord(),
            CgosSgfFileNameBuilder.Create(_session.SelectedCgosConnectionProfile, _cgosGameObservation), "cgos"))
        {
            _session.SetCgosResultSgfSaved(true);
        }
    }

    private void OpenCgosGtpEngineSelectionDialog(GoStone stone)
    {
        _session.OpenCgosGtpEngineSelectionDialog(stone);
        if (_pendingLobbySettingsEngineId is not { } id) return;
        _pendingLobbySettingsEngineId = null;
        var index = _session.GtpEngineProfiles.ToList().FindIndex(profile => profile.Id == id);
        if (!_session.CanSelectGtpEngineForCurrentApp(index)) return;
        _session.SelectGtpEngineDialogItem(index);
        _session.OpenLobbyEngineSettings();
    }

    private void TryAutoSaveCgosPracticeUnexpectedGame()
    {
        if (!_session.IsSgfAutoSaveEnabled ||
            !_cgosPracticeUnexpectedGame.IsFinished ||
            _lastAutoSavedCgosPracticeGameId == _cgosPracticeUnexpectedGame.GameId)
        {
            return;
        }

        _lastAutoSavedCgosPracticeGameId = _cgosPracticeUnexpectedGame.GameId;
        AutoSaveSgf(
            _cgosPracticeUnexpectedGame.CreateGameRecord(),
            "unexpected-practice-" + CgosSgfFileNameBuilder.Create(_session.SelectedCgosConnectionProfile, _cgosPracticeUnexpectedGame), "cgos");
    }

    /// <summary>CGOSの終局棋譜を共通レビューへ渡し、タイムライン末端のRESULTを表示します。</summary>
    private void StartReviewingCgosResult()
    {
        StartReviewingGameRecord(_cgosGameObservation.CreateGameRecord(), "CGOS review");
        if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
            MoveReview(_session.ReviewTimelineMaximum - _session.ReviewTimelineIndex);
    }

    private bool TryHandleCgosConnectionOrderEditorClick(Point point)
    {
        var editor = _session.CgosConnectionOrderEditor;
        if (CatalogOrderPresenter.GetCatalogOrderCancelButtonHit(point) && editor.HasChanges)
        {
            _session.CancelCgosConnectionOrderEditor();
            BeginDiscardTransition();
            return true;
        }

        if (CatalogOrderPresenter.GetCatalogOrderSaveButtonHit(point))
        {
            if (editor.HasChanges)
            {
                var profiles = _session.CommitCgosConnectionOrderEditor();
                _lobbyGuiController.SaveCgosConnections(profiles);
            }
            else _session.CancelCgosConnectionOrderEditor();
            return true;
        }

        var moveStep = CatalogOrderPresenter.GetCatalogOrderMoveStep(point, editor.PageSize);
        if (moveStep == int.MinValue)
            editor.MoveSelectedToTop();
        else if (moveStep != 0)
            editor.MoveSelected(moveStep);
        else if (CatalogOrderPresenter.GetCatalogOrderPageStep(point) is var pageStep && pageStep != 0)
            editor.MoveVisiblePages(pageStep);
        else if (CatalogOrderPresenter.GetCatalogOrderCardHit(point, editor) is { } index)
            editor.BeginDrag(index);

        return true;
    }

    private void SyncCgosCredentialSelection() =>
        _session.SetCgosCredentialSelection(_cgosCredentialTextBox.SelectionStart, _cgosCredentialTextBox.SelectionLength);

    private void EditCgosRandomSeed(GoStone stone)
    {
        var option = GtpEngineGuiOptions.Specs.First(spec => spec.Id == GtpEngineGuiOptions.RandomSeedId);
        _activeLocalMatchRandomSeedStone = null;
        _activePonnukiRandomSeedRole = null;
        _activeCgosRandomSeedStone = stone;
        _activeGtpEngineIntegerOption = option;
        _session.ActivateModalWindow(ActiveWindowId.IntegerInput);
        _gtpEngineIntegerOptionTextBox.Begin(_session.GetCgosRandomSeedText(stone));
        _previousGtpEngineIntegerKeyboard = Keyboard.GetState();
        _gtpEngineIntegerInputMessage = $"EMPTY: AUTO   RANGE  {option.Min ?? int.MinValue} .. {option.Max ?? int.MaxValue}";
    }

    private string GetCgosBreadcrumb()
    {
        if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
            return _session.IsReviewResultPosition
                ? "PLAY ROOM  >  ONLINE MATCH (CGOS)  >  REVIEW  >  RESULT"
                : "PLAY ROOM  >  ONLINE MATCH (CGOS)  >  REVIEW";

        return _session.CgosConnectionFlowKind switch
        {
            CgosConnectionFlowKind.ProfileSelection => "LOBBY  >  ONLINE MATCH (CGOS)  >  SELECT CONNECTION",
            CgosConnectionFlowKind.ConnectionStart => "LOBBY  >  ONLINE MATCH (CGOS)  >  LOGIN",
            CgosConnectionFlowKind.Watching => "PLAY ROOM  >  ONLINE MATCH (CGOS)  >  WATCH",
            CgosConnectionFlowKind.Result => "PLAY ROOM  >  ONLINE MATCH (CGOS)  >  WATCH",
            _ => "LOBBY  >  ONLINE MATCH (CGOS)",
        };
    }

}
