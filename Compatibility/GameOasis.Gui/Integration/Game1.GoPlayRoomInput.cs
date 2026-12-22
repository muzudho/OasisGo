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
    private bool TryHandleCatalogOrderEditorClick(Point point)
    {
        if (_session.PlayerOrderEditor.IsOpen)
        {
            TryHandlePlayerSelectionDialogClick(point);
            return true;
        }

        if (_session.GtpEngineOrderEditor.IsOpen)
            return TryHandleGtpEngineSelectionDialogClick(point);

        if (_session.TournamentRulesOrderEditor.IsOpen)
            return _tournamentRulesSetting.TryHandleMouseClick(point);

        if (_session.CgosConnectionOrderEditor.IsOpen)
        {
            TryHandleCgosConnectionOrderEditorClick(point);
            return true;
        }

        return false;
    }

    private bool TryHandleQuickClientIdentitySelectionClick(Point point)
    {
        if (!_session.IsQuickClientIdentitySelectionPanelOpen)
            return false;

        var quickSelection = EntryProfilesScreen.Default.QuickSelection;
        if (quickSelection.CancelButton.IsHit(point))
            _session.CancelQuickClientIdentitySelectionPanel();
        else if (quickSelection.SelectButton.IsHit(point))
            _session.CommitQuickClientIdentitySelection();
        else if (quickSelection.GetItemHit(point, _session.GetQuickClientIdentitySelectionTargets(_session.QuickClientIdentitySelectionStone, _session.QuickClientIdentitySelectionIsCgos).Count) is { } index)
            _session.SelectQuickClientIdentity(index);
        return true;
    }

    private void TryHandlePlayerSelectionDialogClick(Point point)
    {
        if (_session.IsQuickClientIdentitySelectionPanelOpen)
        {
            var quickSelection = EntryProfilesScreen.Default.QuickSelection;
            if (quickSelection.CancelButton.IsHit(point)) _session.CancelQuickClientIdentitySelectionPanel();
            else if (quickSelection.SelectButton.IsHit(point)) _session.CommitQuickClientIdentitySelection();
            else if (quickSelection.GetItemHit(point, _session.GetQuickClientIdentitySelectionTargets(_session.QuickClientIdentitySelectionStone, _session.QuickClientIdentitySelectionIsCgos).Count) is { } targetIndex) _session.SelectQuickClientIdentity(targetIndex);
            return;
        }
        if (_session.IsClientIdentityProfileSelectionPanelOpen)
        {
            var profileSelection = EntryProfilesScreen.Default.ProfileSelection;
            var profileEdit = EntryProfilesScreen.Default.ProfileEdit;
            var profileCount = _session.GetPlayerClientIdentityProfiles(_session.PlayerEditDraft.Id).Count;
            profileSelection.UpdateState(
                profileCount,
                _session.IsClientIdentityProfileDefault(_session.ClientIdentityProfileSelectionIndex));
            if (profileSelection.CloseButton.IsHit(point))
                _session.CloseClientIdentityProfileSelectionPanel();
            else if (profileSelection.UseButton.IsHit(point))
                _session.InputSelectedClientIdentityProfileToPlayerEditDraft();
            else if (profileSelection.SetDefaultButton.IsHit(point) && _session.SetSelectedClientIdentityProfileAsDefault())
                SavePlayerAndClientIdentityCatalogs();
            else if (profileSelection.AddButton.IsHit(point) && _session.AddClientIdentityProfileForInput())
                SavePlayerAndClientIdentityCatalogs();
            else if (profileSelection.EditButton.IsHit(point))
                _session.OpenClientIdentityProfileEditPanel();
            else if (profileSelection.DuplicateButton.IsHit(point) && _session.DuplicateSelectedClientIdentityProfile())
                SavePlayerAndClientIdentityCatalogs();
            else if (profileSelection.DeleteButton.IsHit(point) && _session.RemoveSelectedClientIdentityProfile())
                SavePlayerAndClientIdentityCatalogs();
            else if (profileSelection.GetItemHit(point, _session.GetPlayerClientIdentityProfiles(_session.PlayerEditDraft.Id).Count) is { } targetIndex)
                _session.SelectClientIdentityProfile(targetIndex);
            return;
        }
        if (_session.IsClientIdentityProfileEditPanelOpen)
        {
            var profileEdit = EntryProfilesScreen.Default.ProfileEdit;
            profileEdit.UpdateState(_session.IsClientIdentityProfileEditDirty);
            if (profileEdit.DiscardButton.IsHit(point) && _session.IsClientIdentityProfileEditDirty)
            {
                _session.CancelClientIdentityProfileEdit();
                SavePlayerAndClientIdentityCatalogs();
                BeginDiscardTransition();
            }
            else if (profileEdit.SaveButton.IsHit(point))
            {
                if (_session.IsClientIdentityProfileEditDirty)
                {
                    SaveClientIdentityProfileEditDraft();
                    _session.ReturnToClientIdentityProfileSelectionPanel();
                }
                else _session.ReturnToClientIdentityProfileSelectionPanelWithoutSaving();
            }
            else if (profileEdit.GetFieldHit(point) is { } field)
                BeginOrMoveClientIdentityProfileEditField(point, field);
            return;
        }
        if (_session.PlayerOrderEditor.IsOpen)
        {
            var editor = _session.PlayerOrderEditor;
            if (CatalogOrderPresenter.GetCatalogOrderCancelButtonHit(point) && editor.HasChanges)
            {
                _session.CancelPlayerOrderEditor();
                BeginDiscardTransition();
            }
            else if (CatalogOrderPresenter.GetCatalogOrderSaveButtonHit(point))
            {
                if (editor.HasChanges) SavePlayerCatalog(_session.CommitPlayerOrderEditor());
                else _session.CancelPlayerOrderEditor();
            }
            else if (CatalogOrderPresenter.GetCatalogOrderMoveStep(point, editor.PageSize) is var step && step == int.MinValue) editor.MoveSelectedToTop();
            else if (step != 0) editor.MoveSelected(step);
            else if (CatalogOrderPresenter.GetCatalogOrderPageStep(point) is var pageStep && pageStep != 0) editor.MoveVisiblePages(pageStep);
            else if (CatalogOrderPresenter.GetCatalogOrderCardHit(point, editor) is { } orderIndex) editor.BeginDrag(orderIndex);
            return;
        }
        if (_session.IsPlayerEditPanelOpen)
        {
            var entryEditor = EditEntryProfile.Default;
            var identities = _session.PlayerEditClientIdentities;
            if (entryEditor.TryToggleClientIdentityPasswordVisibility(point, identities))
                return;
            else if (entryEditor.AddClientIdentityButton.IsHit(point))
                _session.AddPlayerEditClientIdentity();
            else if (entryEditor.GetClientIdentityRemoveHit(point, identities.Count) is var removeIndex && removeIndex >= 0)
                _session.RemovePlayerEditClientIdentity(removeIndex);
            else if (EditEntryProfile.Default.DiscardButton.IsHit(point))
            {
                _session.CancelPlayerEditPanel();
                BeginDiscardTransition();
            }
            else if (EditEntryProfile.Default.SaveAndCloseButton.IsHit(point))
            {
                if (_session.HasPlayerEditChanges)
                {
                    if (_session.SavePlayerEditDraft()) SavePlayerAndClientIdentityCatalogs();
                }
                else _session.CancelPlayerEditPanel();
            }
            else if (entryEditor.HumanTypeButton.IsHit(point))
                _session.SetPlayerEditKind(EntryProfileKind.Human);
            else if (entryEditor.EngineTypeButton.IsHit(point))
                _session.SetPlayerEditKind(EntryProfileKind.Computer);
            else if (_session.PlayerEditDraft.Kind == EntryProfileKind.Computer && HandleEntryOptionPresetClick(_session.PlayerEditDraft, entryEditor, point))
                return;
            else if (_session.PlayerEditDraft.Kind == EntryProfileKind.Computer &&
                      EditEntryProfile.Default.IsEngineChangeHit(point))
                _session.OpenPlayerEditGtpEngineSelectionDialog();
            else if (entryEditor.GetClientIdentityFieldHit(point, identities.Count) is { } identityField)
            {
                _session.SelectPlayerEditClientIdentity(identityField.Index);
                BeginOrMovePlayerEditField(point, identityField.Field);
            }
            else if (entryEditor.GetFieldHit(point) is { } field)
                BeginOrMovePlayerEditField(point, field);
            return;
        }

        var selectEntryScreen = SelectEntryScreen.Default;
        var isManagement = _session.PlayerSelectionPurpose == PlayerSelectionPurpose.Management;
        if (isManagement && SelectEntryPresenter.Default.TryToggleClientIdentityPasswordVisibility(
                point, _session.GetManagedPlayerClientIdentities()))
        {
            return;
        }
        if (!isManagement && selectEntryScreen.CancelButton.IsHit(point))
        {
            _session.CancelPlayerSelectionDialog();
            return;
        }

        if (_session.PlayerSelectionPurpose == PlayerSelectionPurpose.Cgos &&
            selectEntryScreen.CheckProtocolButton.IsHit(point) && _session.CgosDialogEntryEngine is { } engineToCheck)
        {
            BeginCgosEngineProtocolCheck(engineToCheck);
            return;
        }

        if (!isManagement && selectEntryScreen.MatchSettingsButton.IsHit(point) &&
            _session.PlayerDialogSelectionIndex >= 0 && _session.PlayerDialogSelectionIndex < _session.EntryProfiles.Count &&
            _session.EntryProfiles[_session.PlayerDialogSelectionIndex].Kind == EntryProfileKind.Computer)
        {
            var selected = _session.EntryProfiles[_session.PlayerDialogSelectionIndex];
            var cgos = _session.PlayerSelectionPurpose == PlayerSelectionPurpose.Cgos;
            var stone = _session.PlayerSelectionTargetStone;
            if (!_session.CommitPlayerSelectionDialog()) return;
            _pendingLobbySettingsEngineId = selected.EngineProfileId;
            if (cgos) OpenCgosGtpEngineSelectionDialog(stone);
            else OpenGtpEngineSelectionDialog(stone);
            return;
        }

        if (selectEntryScreen.SelectButton.IsHit(point))
        {
            _session.CommitPlayerSelectionDialog();
            return;
        }

        if (selectEntryScreen.PreviousButton.IsHit(point))
        {
            _session.MovePlayerSelectionPage(-1);
            return;
        }

        if (selectEntryScreen.NextButton.IsHit(point))
        {
            _session.MovePlayerSelectionPage(1);
            return;
        }

        if (isManagement && selectEntryScreen.AddButton.IsHit(point))
        {
            if (_session.AddEntryProfile(EntryProfileKind.Human))
                SavePlayerAndClientIdentityCatalogs();
            return;
        }

        if (isManagement && selectEntryScreen.DuplicateButton.IsHit(point))
        {
            if (_session.DuplicateSelectedEntryProfile())
                SavePlayerAndClientIdentityCatalogs();
            return;
        }

        if (isManagement && selectEntryScreen.DeleteButton.IsHit(point))
        {
            if (_session.DeleteSelectedEntryProfile())
                SavePlayerAndClientIdentityCatalogs();
            return;
        }

        if (isManagement && selectEntryScreen.EditButton.IsHit(point))
        {
            _session.OpenSelectedPlayerEditPanel();
            return;
        }

        if (isManagement && selectEntryScreen.OrderButton.IsHit(point))
        {
            _session.OpenPlayerOrderEditor();
            return;
        }

        if (!isManagement && selectEntryScreen.GetClientIdentityItemHit(point, _session.GetPlayerSelectionClientIdentities().Count) is { } clientIdentityIndex)
        {
            _session.SelectPlayerSelectionClientIdentity(clientIdentityIndex);
            return;
        }

        if (selectEntryScreen.GetEntryItemHit(point, _session.PlayerSelectionPageIndex, GoAppSession.PlayerSelectionPageSize, _session.EntryProfiles.Count) is { } index)
            _session.SelectPlayerDialogItem(_session.PlayerSelectionOrder[index]);
    }

    private void UpdateTextBoxMouseDrag(MouseState mouse, Point point)
    {
        if (mouse.LeftButton == ButtonState.Released)
        {
            _cgosConnectionEditTextBox.EndMouseSelection();
            _cgosCredentialTextBox.EndMouseSelection();
            _humanPlayerNameTextBox.EndMouseSelection();
            _localMatchHandleTextBox.EndMouseSelection();
            _playerEditTextBox.EndMouseSelection();
            _targetProfileEditTextBox.EndMouseSelection();
            _gtpEngineEditTextBox.EndMouseSelection();
            _gtpEngineIntegerOptionTextBox.EndMouseSelection();
            _gtpEngineStringOptionTextBox.EndMouseSelection();
            _tournamentRulesSetting.EndMouseSelection();
            return;
        }

        if (_goPresentationServices is null || _previousMouse.LeftButton != ButtonState.Pressed || !CanUpdateTextBoxMouseDrag()) return;

        if (_activeGtpEngineIntegerOption is not null)
        {
            if (_gtpEngineIntegerOptionTextBox.IsMouseSelecting)
            {
                _gtpEngineIntegerOptionTextBox.UpdateMouseSelection(
                    HeadUpDisplayComponent.Default.PopupNumberUnderline.GetCaretIndex(_goPresentationServices.Stationery, point, _gtpEngineIntegerOptionTextBox.Text));
            }
            return;
        }
        if (_activeGtpEngineStringOption is not null)
        {
            if (_gtpEngineStringOptionTextBox.IsMouseSelecting)
            {
                _gtpEngineStringOptionTextBox.UpdateMouseSelection(
                    HeadUpDisplayComponent.Default.TextInputDialog.GetCaretIndex(_goPresentationServices.Stationery, point, _gtpEngineStringOptionTextBox.Text));
            }
            return;
        }
        if (_cgosConnectionEditTextBox.IsMouseSelecting &&
            _session.ActiveCgosConnectionEditField is { } connectionField)
        {
            _cgosConnectionEditTextBox.UpdateMouseSelection(
                _goPresentationServices.Presentation.GetCgosConnectionEditPanelCaretIndex(point, connectionField, _cgosConnectionEditTextBox.Text));
            SyncCgosConnectionEditField(connectionField);
        }
        else if (_cgosCredentialTextBox.IsMouseSelecting &&
                 _session.ActiveCgosCredentialStone is { } credentialStone &&
                 _session.ActiveCgosCredentialField is { } credentialField)
        {
            _cgosCredentialTextBox.UpdateMouseSelection(
                _goPresentationServices.Presentation.GetCgosCredentialCaretIndex(point, credentialStone, credentialField, _cgosCredentialTextBox.Text));
            _session.SetCgosCredential(credentialStone, credentialField, _cgosCredentialTextBox.Text, _cgosCredentialTextBox.CaretIndex);
            SyncCgosCredentialSelection();
        }
        else if (_humanPlayerNameTextBox.IsMouseSelecting &&
                 _session.ActiveHumanPlayerNameStone is { } humanStone)
        {
            _humanPlayerNameTextBox.UpdateMouseSelection(
                LocalMatchScreen.Default.GetHumanPlayerNameCaretIndex(_goPresentationServices.Stationery, point, humanStone, _humanPlayerNameTextBox.Text, _session.UseKind == GoAppUseKind.LocalApps));
            _session.SetHumanPlayerNameDraft(_humanPlayerNameTextBox.Text, _humanPlayerNameTextBox.CaretIndex);
            _session.SetHumanPlayerNameSelection(_humanPlayerNameTextBox.SelectionStart, _humanPlayerNameTextBox.SelectionLength);
        }
        else if (_localMatchHandleTextBox.IsMouseSelecting &&
                 _session.ActiveLocalMatchHandleStone is { } localHandleStone)
        {
            _localMatchHandleTextBox.UpdateMouseSelection(
                EntryProfilesPresenter.Default.GetLocalMatchHandleCaretIndex(_goPresentationServices.Stationery, point, localHandleStone, _localMatchHandleTextBox.Text, _session.UseKind == GoAppUseKind.LocalApps));
            _session.SetLocalMatchHandleDraft(
                _localMatchHandleTextBox.Text,
                _localMatchHandleTextBox.CaretIndex,
                _localMatchHandleTextBox.SelectionStart,
                _localMatchHandleTextBox.SelectionLength);
        }
        else if (_playerEditTextBox.IsMouseSelecting && _session.ActivePlayerEditField is { } playerField)
        {
            var caretIndex = playerField is EntryProfileEditField.ClientIdentityHandle or
                EntryProfileEditField.ClientIdentityPassword or
                EntryProfileEditField.ClientIdentityComment
                ? EditEntryProfile.Default.GetClientIdentityCaretIndex(
                    _goPresentationServices.Stationery,
                    point,
                    _session.ClientIdentityProfileEditIndex,
                    playerField,
                    _playerEditTextBox.Text)
                : EditEntryProfile.Default.GetCaretIndex(
                    _goPresentationServices.Stationery,
                    point,
                    playerField,
                    _playerEditTextBox.Text);
            _playerEditTextBox.UpdateMouseSelection(caretIndex);
            SyncPlayerEditField(playerField);
        }
        else if (_targetProfileEditTextBox.IsMouseSelecting && _session.ActiveClientIdentityProfileEditField is { } targetField)
        {
            _targetProfileEditTextBox.UpdateMouseSelection(
                EntryProfilesPresenter.Default.GetClientIdentityProfileEditCaretIndex(_goPresentationServices.Stationery, point, _session.ClientIdentityProfileEditIndex, targetField, _targetProfileEditTextBox.Text, false));
            SyncClientIdentityProfileEditField(targetField);
        }
        else if (_gtpEngineEditTextBox.IsMouseSelecting &&
                 _session.ActiveGtpEngineEditField is { } engineField)
        {
            _gtpEngineEditTextBox.UpdateMouseSelection(
            _goPresentationServices.Presentation.GetGtpEngineEditPanelCaretIndex(point, engineField, _gtpEngineEditTextBox.Text));
            SyncGtpEngineEditField(engineField);
        }

        _tournamentRulesSetting.UpdateMouseSelection(
            point,
            (caretPoint, text) => TournamentRuleRenderer.GetDisplayNameCaretIndex(_goPresentationServices.Stationery, caretPoint, text),
            (caretPoint, field, text) => TournamentRuleEditorLayout.GetNumericCaretIndex(caretPoint, field, text, _goPresentationServices.Stationery.GetTextCaretIndex));
    }

    private static bool IsShiftDown()
    {
        var keyboard = Keyboard.GetState();
        return keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
    }

    private bool CanUpdateTextBoxMouseDrag() => _session.ActiveWindowId is
        ActiveWindowId.None or
        ActiveWindowId.PlayerEdit or
        ActiveWindowId.ClientIdentityEdit or
        ActiveWindowId.CgosConnectionEdit or
        ActiveWindowId.GtpEngineEdit or
        ActiveWindowId.TournamentRulesEdit or
        ActiveWindowId.TextInput or
        ActiveWindowId.IntegerInput;

    private void BeginHumanPlayerNameEdit(Point point, GoStone stone)
    {
        var text = _session.ActiveHumanPlayerNameStone == stone
            ? _humanPlayerNameTextBox.Text
            : _session.GetHumanPlayerName(stone);
        var caretIndex = _goPresentationServices is null ? text.Length : LocalMatchScreen.Default.GetHumanPlayerNameCaretIndex(_goPresentationServices.Stationery, point, stone, text, _session.UseKind == GoAppUseKind.LocalApps);
        if (_session.ActiveHumanPlayerNameStone == stone)
        {
            _humanPlayerNameTextBox.BeginMouseSelection(caretIndex, IsShiftDown());
            _session.SetHumanPlayerNameDraft(text, caretIndex);
            return;
        }

        _humanPlayerNameTextBox.Begin(text, caretIndex);
        _humanPlayerNameTextBox.BeginMouseSelection(caretIndex, extendSelection: false);
        _session.BeginHumanPlayerNameEdit(stone, caretIndex);
    }

    private void UpdateHumanPlayerNameTextBox(KeyboardState keyboard, GameTime gameTime)
    {
        if (!IsActive || !_inputArmed) return;

        if (_session.ActiveHumanPlayerNameStone is null)
        {
            _previousHumanPlayerNameKeyboard = keyboard;
            return;
        }

        if (keyboard.IsKeyDown(Keys.Tab) && _previousHumanPlayerNameKeyboard.IsKeyUp(Keys.Tab))
        {
            MoveHumanPlayerNameFocus(IsShiftDown(keyboard) ? -1 : 1);
            _previousHumanPlayerNameKeyboard = keyboard;
            return;
        }

        var action = _humanPlayerNameTextBox.HandleKeyboard(
            keyboard,
            _previousHumanPlayerNameKeyboard,
            gameTime,
            _clipboardService);
        _session.SetHumanPlayerNameDraft(_humanPlayerNameTextBox.Text, _humanPlayerNameTextBox.CaretIndex);
        _session.SetHumanPlayerNameSelection(_humanPlayerNameTextBox.SelectionStart, _humanPlayerNameTextBox.SelectionLength);
        if (action == TextBoxKeyboardAction.Commit) EndHumanPlayerNameEdit(commit: true);
        if (action == TextBoxKeyboardAction.Cancel) EndHumanPlayerNameEdit(commit: false);
        _previousHumanPlayerNameKeyboard = keyboard;
    }

    private void MoveHumanPlayerNameFocus(int step)
    {
        var stops = new[] { GoStone.Black, GoStone.White }
            .Where(stone => _session.GetPlayerKind(stone) == GoPlayerKind.Human)
            .ToArray();
        if (stops.Length == 0 || _session.ActiveHumanPlayerNameStone is not { } current)
        {
            return;
        }

        var currentIndex = Array.IndexOf(stops, current);
        EndHumanPlayerNameEdit(commit: true);
        var next = stops[(currentIndex + step + stops.Length) % stops.Length];
        var text = _session.GetHumanPlayerName(next);
        _humanPlayerNameTextBox.Begin(text);
        _session.BeginHumanPlayerNameEdit(next, _humanPlayerNameTextBox.CaretIndex);
    }

    private bool TryInputHumanPlayerNameCharacter(char character)
    {
        if (_session.ActiveHumanPlayerNameStone is null) return false;
        if (!_humanPlayerNameTextBox.TryInputCharacter(character)) return true;
        _session.SetHumanPlayerNameDraft(_humanPlayerNameTextBox.Text, _humanPlayerNameTextBox.CaretIndex);
        _session.SetHumanPlayerNameSelection(_humanPlayerNameTextBox.SelectionStart, _humanPlayerNameTextBox.SelectionLength);
        return true;
    }

    private void BeginOrMovePlayerEditField(Point point, EntryProfileEditField field)
    {
        var text = _session.ActivePlayerEditField == field
            ? _playerEditTextBox.Text
            : _session.GetPlayerEditFieldText(field);
        var caretIndex = _goPresentationServices is null ? text.Length : field is EntryProfileEditField.ClientIdentityHandle or EntryProfileEditField.ClientIdentityPassword or EntryProfileEditField.ClientIdentityComment
            ? EditEntryProfile.Default.GetClientIdentityCaretIndex(_goPresentationServices.Stationery, point, _session.ClientIdentityProfileEditIndex, field, text)
            : EditEntryProfile.Default.GetCaretIndex(_goPresentationServices.Stationery, point, field, text);
        if (_session.ActivePlayerEditField == field)
        {
            _playerEditTextBox.BeginMouseSelection(caretIndex, IsShiftDown());
            SyncPlayerEditField(field);
            return;
        }

        _playerEditTextBox.Begin(text, caretIndex);
        _playerEditTextBox.BeginMouseSelection(caretIndex, extendSelection: false);
        _session.BeginPlayerEditField(field, _playerEditTextBox.CaretIndex);
    }

    private void UpdatePlayerEditTextBox(KeyboardState keyboard, GameTime gameTime)
    {
        if (!IsActive || !_inputArmed) return;
        if (!_session.IsPlayerEditPanelOpen || _session.ActivePlayerEditField is not { } field)
        {
            _previousPlayerEditKeyboard = keyboard;
            return;
        }

        if (keyboard.IsKeyDown(Keys.Tab) && _previousPlayerEditKeyboard.IsKeyUp(Keys.Tab))
        {
            MovePlayerEditFocus(field, IsShiftDown(keyboard) ? -1 : 1);
            _previousPlayerEditKeyboard = keyboard;
            return;
        }

        switch (_playerEditTextBox.HandleKeyboard(keyboard, _previousPlayerEditKeyboard, gameTime, _clipboardService))
        {
            case TextBoxKeyboardAction.Commit:
                _session.EndPlayerEditField();
                _playerEditTextBox.Clear();
                break;
            case TextBoxKeyboardAction.Cancel:
                _session.CancelPlayerEditField();
                _playerEditTextBox.Clear();
                break;
            default:
                SyncPlayerEditField(field);
                break;
        }
        _previousPlayerEditKeyboard = keyboard;
    }

    private void MovePlayerEditFocus(EntryProfileEditField field, int step)
    {
        var fields = new[] { EntryProfileEditField.DisplayName, EntryProfileEditField.ClientIdentityHandle, EntryProfileEditField.ClientIdentityPassword, EntryProfileEditField.ClientIdentityComment };
        var index = Array.IndexOf(fields, field);
        var next = fields[(index + step + fields.Length) % fields.Length];
        var text = _session.GetPlayerEditFieldText(next);
        _playerEditTextBox.Begin(text);
        _session.BeginPlayerEditField(next, _playerEditTextBox.CaretIndex);
    }

    private bool TryInputPlayerEditCharacter(char character)
    {
        if (!_session.IsPlayerEditPanelOpen || _session.ActivePlayerEditField is not { } field)
            return false;
        if (_playerEditTextBox.TryInputCharacter(character))
            SyncPlayerEditField(field);
        return true;
    }

    private void SyncPlayerEditField(EntryProfileEditField field) =>
        _session.SetPlayerEditFieldText(
            field,
            _playerEditTextBox.Text,
            _playerEditTextBox.CaretIndex,
            _playerEditTextBox.SelectionStart,
            _playerEditTextBox.SelectionLength);

    private void BeginOrMoveClientIdentityProfileEditField(Point point, ClientIdentityProfileEditField field)
    {
        var text = _session.ActiveClientIdentityProfileEditField == field
            ? _targetProfileEditTextBox.Text
            : _session.GetClientIdentityProfileEditField(field);
        var caretIndex = _goPresentationServices is null ? text.Length : EntryProfilesPresenter.Default.GetClientIdentityProfileEditCaretIndex(_goPresentationServices.Stationery, point, _session.ClientIdentityProfileEditIndex, field, text, false);
        if (_session.ActiveClientIdentityProfileEditField == field)
        {
            _targetProfileEditTextBox.BeginMouseSelection(caretIndex, IsShiftDown());
            SyncClientIdentityProfileEditField(field);
            return;
        }

        SaveClientIdentityProfileEditDraft();
        _targetProfileEditTextBox.Begin(text, caretIndex);
        _targetProfileEditTextBox.BeginMouseSelection(caretIndex, extendSelection: false);
        _session.BeginClientIdentityProfileEditField(field, _targetProfileEditTextBox.CaretIndex);
    }

    private void UpdateClientIdentityProfileEditTextBox(KeyboardState keyboard, GameTime gameTime)
    {
        if (!IsActive || !_inputArmed) return;
        if (!_session.IsClientIdentityProfileEditPanelOpen || _session.ActiveClientIdentityProfileEditField is not { } field)
        {
            _previousClientIdentityProfileEditKeyboard = keyboard;
            _receivedClientIdentityTextInput = false;
            return;
        }

        if (keyboard.IsKeyDown(Keys.Tab) && _previousClientIdentityProfileEditKeyboard.IsKeyUp(Keys.Tab))
        {
            MoveClientIdentityProfileEditFocus(field, IsShiftDown(keyboard) ? -1 : 1);
            _previousClientIdentityProfileEditKeyboard = keyboard;
            return;
        }

        switch (_targetProfileEditTextBox.HandleKeyboard(keyboard, _previousClientIdentityProfileEditKeyboard, gameTime, _clipboardService))
        {
            case TextBoxKeyboardAction.Commit:
                SyncClientIdentityProfileEditField(field);
                SaveClientIdentityProfileEditDraft();
                _session.EndClientIdentityProfileEditField();
                _targetProfileEditTextBox.Clear();
                break;
            case TextBoxKeyboardAction.Cancel:
                _session.CancelClientIdentityProfileEditField();
                _targetProfileEditTextBox.Clear();
                break;
            default:
                SyncClientIdentityProfileEditField(field);
                if (!_receivedClientIdentityTextInput &&
                    TryGetKeyboardTextInputFallback(keyboard, _previousClientIdentityProfileEditKeyboard, out var character))
                {
                    TryInputClientIdentityProfileEditCharacter(character);
                    GuiOperationLog.App("Text input fallback", $"field={field}; character={character}");
                }
                break;
        }
        _receivedClientIdentityTextInput = false;
        _previousClientIdentityProfileEditKeyboard = keyboard;
    }

    /// <summary>
    /// SDL/MonoGame の TextInput イベントが届かない環境でも、英数字のプロフィール入力を継続できるようにします。
    /// 文字イベントを受信したフレームでは呼び出されないため、通常環境での二重入力は防止されます。
    /// </summary>
    private static bool TryGetKeyboardTextInputFallback(KeyboardState keyboard, KeyboardState previousKeyboard, out char character)
    {
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        for (var key = Keys.A; key <= Keys.Z; key++)
        {
            if (keyboard.IsKeyDown(key) && previousKeyboard.IsKeyUp(key))
            {
                character = (char)((shift ? 'A' : 'a') + (key - Keys.A));
                return true;
            }
        }

        if (keyboard.IsKeyDown(Keys.Space) && previousKeyboard.IsKeyUp(Keys.Space))
        {
            character = ' ';
            return true;
        }

        character = default;
        return false;
    }

    private void MoveClientIdentityProfileEditFocus(ClientIdentityProfileEditField field, int step)
    {
        SyncClientIdentityProfileEditField(field);
        SaveClientIdentityProfileEditDraft();
        var fields = new[] { ClientIdentityProfileEditField.LoginName, ClientIdentityProfileEditField.LoginPass, ClientIdentityProfileEditField.Comment };
        var index = Array.IndexOf(fields, field);
        var next = fields[(index + step + fields.Length) % fields.Length];
        var text = _session.GetClientIdentityProfileEditField(next);
        _targetProfileEditTextBox.Begin(text);
        _session.BeginClientIdentityProfileEditField(next, _targetProfileEditTextBox.CaretIndex);
    }

    private bool TryInputClientIdentityProfileEditCharacter(char character)
    {
        if (!_session.IsClientIdentityProfileEditPanelOpen || _session.ActiveClientIdentityProfileEditField is not { } field)
            return false;
        if (_targetProfileEditTextBox.TryInputCharacter(character))
            SyncClientIdentityProfileEditField(field);
        return true;
    }

    private void SyncClientIdentityProfileEditField(ClientIdentityProfileEditField field) =>
        _session.SetClientIdentityProfileEditFieldText(
            field,
            _targetProfileEditTextBox.Text,
            _targetProfileEditTextBox.CaretIndex,
            _targetProfileEditTextBox.SelectionStart,
            _targetProfileEditTextBox.SelectionLength);

    private void SaveClientIdentityProfileEditDraft()
    {
        _session.SaveClientIdentityProfileEditDraft();
        var profiles = _session.ClientIdentityProfiles.Select(profile => profile.Clone()).ToArray();
        BeginCatalogSave("SAVING CLIENT IDENTITIES...", () => _lobbyGuiController.SaveClientIdentities(profiles));
    }

    /// <summary>
    /// Player の Target 参照と Target 本体を同じ UI 操作で保存する。
    /// Target を先に書くことで、追加時に Player が未保存の Target を参照する状態を避ける。
    /// </summary>
    private void SavePlayerAndClientIdentityCatalogs()
    {
        var clientIdentities = _session.ClientIdentityProfiles.Select(profile => profile.Clone()).ToArray();
        var players = _session.EntryProfiles.Select(profile => profile.Clone()).ToArray();
        BeginCatalogSave("SAVING PLAYER SETTINGS...", () =>
            _lobbyGuiController.SaveEntriesAndClientIdentities(players, clientIdentities));
    }

    private void SavePlayerCatalog(IEnumerable<EntryProfile> profiles)
    {
        var snapshot = profiles.Select(profile => profile.Clone()).ToArray();
        BeginCatalogSave("SAVING PLAYER SETTINGS...", () => _lobbyGuiController.SaveEntries(snapshot));
    }

    private bool IsCatalogSaveInProgress => _catalogSaveTask is { IsCompleted: false };

    private void EndHumanPlayerNameEdit(bool commit)
    {
        if (_session.ActiveHumanPlayerNameStone is null) return;
        if (commit)
            _session.CommitHumanPlayerNameEdit();
        else
            _session.CancelHumanPlayerNameEdit();
        _humanPlayerNameTextBox.Clear();
    }

    private void TryAutoSaveCompletedLocalGame()
    {
        if (!_session.IsSgfAutoSaveEnabled ||
            _session.CurrentMode.Kind != GoAppModeKind.GameOver ||
            ReferenceEquals(_lastAutoSavedLocalGameRecord, _session.CurrentGameRecord))
        {
            return;
        }

        _lastAutoSavedLocalGameRecord = _session.CurrentGameRecord;
        if (AutoSaveSgf(
            _session.CurrentGameRecord,
            _session.LocalMatchSgfFileName))
        {
            _session.SetLocalResultSgfSaved(true);
        }
    }

    private void UpdateGlobalKeyboardInput(KeyboardState keyboard)
    {
        if (!IsActive || !_inputArmed) return;

        if (_playingScene.IsInitialPositionConciergeVisible)
        {
            if (IsNewGlobalKeyPress(keyboard, Keys.Escape))
                _playingScene.CancelInitialPositionConcierge();
            else if (IsNewGlobalKeyPress(keyboard, Keys.Up) || IsNewGlobalKeyPress(keyboard, Keys.Left))
                _playingScene.SelectPreviousInitialPositionEngine();
            else if (IsNewGlobalKeyPress(keyboard, Keys.Down) || IsNewGlobalKeyPress(keyboard, Keys.Right))
                _playingScene.SelectNextInitialPositionEngine();
            else if (IsNewGlobalKeyPress(keyboard, Keys.Space))
                _playingScene.TryAnotherSelectedInitialPositionMethod();
            else if (IsNewGlobalKeyPress(keyboard, Keys.Enter))
                _playingScene.ContinueSelectedInitialPositionMethod();
            else if (IsNewGlobalKeyPress(keyboard, Keys.L))
                _playingScene.OpenInitialPositionLog();

            _previousKeyboard = keyboard;
            return;
        }

        if (_session.IsReviewChartPopupOpen &&
            _session.CurrentMode.Kind != GoAppModeKind.Reviewing &&
            (IsNewGlobalKeyPress(keyboard, Keys.Enter) || IsNewGlobalKeyPress(keyboard, Keys.Escape)))
        {
            _session.CloseReviewChartPopup();
            ResetReadOnlyChartPopupDoubleClick();
            _previousKeyboard = keyboard;
            return;
        }

        if (_session.CurrentMode.Kind != GoAppModeKind.Reviewing &&
            TryHandleReadOnlyChartKeyboardInput(keyboard))
        {
            _previousKeyboard = keyboard;
            return;
        }

        if (_session.CurrentMode.Kind is GoAppModeKind.Reviewing or GoAppModeKind.GameOver && TryHandleReviewKeyboardInput(keyboard))
        {
            _previousKeyboard = keyboard;
            return;
        }
        if (_session.CurrentMode.Kind != GoAppModeKind.Reviewing)
        {
            _reviewRepeatKey = null;
        }

        if (_session.CurrentMode.Kind == GoAppModeKind.BoardEditing)
        {
            var isControlDown = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
            if (isControlDown && IsNewGlobalKeyPress(keyboard, Keys.Z))
            {
                _session.UndoBoardEditing();
                _previousKeyboard = keyboard;
                return;
            }

            if (isControlDown && IsNewGlobalKeyPress(keyboard, Keys.Y))
            {
                _session.RedoBoardEditing();
                _previousKeyboard = keyboard;
                return;
            }
        }

        var canHandleBoardLens = CanHandleBoardLensShortcut(_session.CurrentMode.Kind is GoAppModeKind.Playing or GoAppModeKind.Reviewing);
        if (canHandleBoardLens && keyboard.IsKeyDown(Keys.L) && _previousKeyboard.IsKeyUp(Keys.L))
        {
            ToggleBoardLens();
        }
        else if (canHandleBoardLens && IsNewBoardLensNextKeyPress(keyboard))
        {
            TryStepBoardLens(1);
        }
        else if (canHandleBoardLens && IsNewBoardLensPreviousKeyPress(keyboard))
        {
            TryStepBoardLens(-1);
        }
        else if (canHandleBoardLens && IsNewBoardLensExitKeyPress(keyboard))
        {
            TryDeactivateBoardLens();
        }

        _previousKeyboard = keyboard;
    }

    private bool IsNewGlobalKeyPress(KeyboardState keyboard, Keys key) =>
        keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);

    private void HandlePlayRoomMouseClick(Point point, MouseState mouse)
    {
        // ［CGOS　＞　観戦画面］マウス入力
        if (_session.IsReviewChartPopupOpen &&
            _session.CurrentMode.Kind != GoAppModeKind.Reviewing)
        {
            HandleReadOnlyChartPopupClick(point);
            _previousMouse = mouse;
            return;
        }

        if (_variationSession is not null)
        {
            TryHandleVariationEditingClick(point);
            _previousMouse = mouse;
            return;
        }

        var isReplayNavigationVisible =
            (IsLocalPlayUseKind() && _session.IsLocalReplayMode) ||
            (_session.UseKind == GoAppUseKind.CgosClient && _cgosGameObservation.IsReplayMode);
        var isVariationEditVisible =
            isReplayNavigationVisible ||
            _session.CurrentMode.Kind == GoAppModeKind.Reviewing ||
            (IsLocalPlayUseKind() &&
             _session.CanOpenLocalChartPopup) ||
            (_session.UseKind == GoAppUseKind.CgosClient &&
             (_session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result) &&
             _cgosGameObservation.IsStarted);
        var canReturnReplayToLive =
            (IsLocalPlayUseKind() &&
             _session.CurrentMode.Kind == GoAppModeKind.Playing &&
             _session.IsLocalReplayMode) ||
            (_session.UseKind == GoAppUseKind.CgosClient &&
             !_cgosGameObservation.IsFinished &&
             _cgosGameObservation.IsReplayMode);
        if (canReturnReplayToLive && PopupTrendChartRenderer.GetReplayBackToLiveButtonHit(point))
        {
            if (IsLocalPlayUseKind() &&
                _session.CurrentMode.Kind == GoAppModeKind.Playing)
            {
                _session.ReturnLocalReplayToLive();
            }
            else if (_session.UseKind == GoAppUseKind.CgosClient &&
                     !_cgosGameObservation.IsFinished)
            {
                _cgosGameObservation.ReturnToLive();
            }

            _previousMouse = mouse;
            return;
        }
        if (isVariationEditVisible && PopupTrendChartRenderer.GetReplayEditButtonHit(point))
        {
            StartVariationEditingFromDisplayedPosition();
            _previousMouse = mouse;
            return;
        }
        if (isReplayNavigationVisible &&
            PopupTrendChartRenderer.GetReplayStepButtonHit(point) is { } replayStep &&
            TryGetReadOnlyChartNavigation(out var replayMoveIndex, out var replayMaximumMoveIndex))
        {
            var targetMoveIndex = replayStep switch
            {
                int.MinValue => 0,
                int.MaxValue => replayMaximumMoveIndex,
                _ => Math.Clamp(replayMoveIndex + replayStep, 0, replayMaximumMoveIndex),
            };
            SeekReadOnlyChartPopup(targetMoveIndex);
            _previousMouse = mouse;
            return;
        }

        if (TryHandleCgosScreenClick(point, mouse)) return;

        var isIntermissionMode = _session.CurrentMode.Kind == GoAppModeKind.Resting;
        var isSetupMode = isIntermissionMode && _session.UseKind == GoAppUseKind.LocalPlay;
        var isLocalAppsIntermission = isIntermissionMode && _session.UseKind == GoAppUseKind.LocalApps;
        var isPlayerSelectionIntermission = isSetupMode || isLocalAppsIntermission;
        var isBoardEditing = _session.CurrentMode.Kind == GoAppModeKind.BoardEditing;
        if ((_session.IsPlayerSelectionDialogOpen || _session.IsQuickClientIdentitySelectionPanelOpen) &&
            !_session.IsGtpEngineEditPanelOpen &&
            !_session.IsGtpEngineSelectionDialogOpen)
        {
            TryHandlePlayerSelectionDialogClick(point);
            _previousMouse = mouse;
            return;
        }
        var localMatchScreen = LocalMatchScreen.Default;
        var humanPlayerNameHit = isPlayerSelectionIntermission
            ? localMatchScreen.GetHumanPlayerNameHit(point, _session.BlackPlayerKind, _session.WhitePlayerKind, isLocalAppsIntermission)
            : null;
        if (_session.ActiveHumanPlayerNameStone is not null && humanPlayerNameHit is null)
            EndHumanPlayerNameEdit(commit: true);
        var handledByGtpEngineEditPanel = isPlayerSelectionIntermission && !isBoardEditing && TryHandleGtpEngineEditPanelClick(point);
        var handledByGtpEngineSelectionDialog = !handledByGtpEngineEditPanel && isPlayerSelectionIntermission && !isBoardEditing && TryHandleGtpEngineSelectionDialogClick(point);
        Func<Point, string, int>? getDisplayNameCaretIndex = _goPresentationServices is null
            ? null
            : (caretPoint, text) => TournamentRuleRenderer.GetDisplayNameCaretIndex(_goPresentationServices.Stationery, caretPoint, text);
        Func<Point, TournamentRulesNumericField, string, int>? getNumericCaretIndex = _goPresentationServices is null
            ? null
            : (caretPoint, field, text) => TournamentRuleEditorLayout.GetNumericCaretIndex(caretPoint, field, text, _goPresentationServices.Stationery.GetTextCaretIndex);
        var handledByTournamentRulesSetting = !handledByGtpEngineEditPanel &&
            !handledByGtpEngineSelectionDialog &&
            isSetupMode &&
            !isBoardEditing &&
            _tournamentRulesSetting.TryHandleMouseClick(point, getDisplayNameCaretIndex, getNumericCaretIndex);
        if (handledByGtpEngineEditPanel || handledByGtpEngineSelectionDialog || handledByTournamentRulesSetting)
        {
            _previousMouse = mouse;
            return;
        }

        if (_playingScene.IsInitialPositionConciergeVisible)
        {
            _playingScene.TryHandleMouseClick(point);
            _previousMouse = mouse;
            return;
        }

        if (isBoardEditing && TryHandleBoardEditingClick(point))
        {
            _previousMouse = mouse;
            return;
        }

        if (_session.CurrentMode.Kind == GoAppModeKind.GameOver && TryHandlePostGameReviewClick(point))
        {
            _previousMouse = mouse;
            return;
        }

        if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing && TryHandleReviewClick(point))
        {
            _previousMouse = mouse;
            return;
        }

        int? localCommentPageStep = _session.CurrentMode.Kind switch
        {
            GoAppModeKind.Playing => MoveCommentPanelRenderer.GetLocalCommentPageStepButtonHit(point),
            GoAppModeKind.GameOver => MoveCommentPanelRenderer.GetCompletedLocalGameCommentPageStepButtonHit(point),
            _ => null,
        };
        if (_session.MoveInformationDisplayMode == MoveInformationDisplayMode.Comment &&
            _session.CurrentMode.Kind is GoAppModeKind.Playing or GoAppModeKind.GameOver)
        {
            int? localCommentMoveStep = _session.CurrentMode.Kind switch
            {
                GoAppModeKind.Playing => MoveCommentPanelRenderer.GetLocalCommentMoveStepButtonHit(point),
                GoAppModeKind.GameOver => MoveCommentPanelRenderer.GetCompletedLocalGameCommentMoveStepButtonHit(point),
                _ => null,
            };
            if (localCommentMoveStep is { } selectedLocalCommentMoveStep)
            {
                TrySeekReadOnlyAdjacentComment(selectedLocalCommentMoveStep);
                _previousMouse = mouse;
                return;
            }
        }

        if (_session.MoveInformationDisplayMode == MoveInformationDisplayMode.Comment &&
            localCommentPageStep is { } selectedLocalCommentPageStep)
        {
            _session.ChangeCommentPage(selectedLocalCommentPageStep);
            _previousMouse = mouse;
            return;
        }

        if (_session.MoveInformationDisplayMode == MoveInformationDisplayMode.Comment &&
            CanEditCompletedLocalGameComment() &&
            MoveCommentPanelRenderer.GetCompletedLocalGameCommentEditButtonHit(point))
        {
            OpenCommentEditor(_session, _session.LocalDisplayMoveIndex);
            _previousMouse = mouse;
            return;
        }

        if (_session.CurrentMode.Kind == GoAppModeKind.Playing &&
            LocalMatchPlayPage.Default.RightSidePanel.GetBoardLensButtonHit(point, _session.IsRenParseDisplayEnabled) is { } boardLensButton)
        {
            switch (boardLensButton)
            {
                case BoardLensButton.Toggle:
                    ToggleBoardLens();
                    break;
                case BoardLensButton.Previous:
                    TryStepBoardLens(-1);
                    break;
                case BoardLensButton.Next:
                    TryStepBoardLens(1);
                    break;
                case BoardLensButton.Exit:
                    TryDeactivateBoardLens();
                    break;
            }

            _previousMouse = mouse;
            return;
        }

        MoveInformationDisplayMode? localInformationMode = _session.CurrentMode.Kind switch
        {
            GoAppModeKind.Playing => MoveTrendChartRenderer.GetLocalMoveInformationDisplayModeButtonHit(point),
            GoAppModeKind.GameOver => MoveTrendChartRenderer.GetCompletedLocalGameMoveInformationDisplayModeButtonHit(point, _session),
            _ => null,
        };
        if (localInformationMode is { } selectedLocalInformationMode)
        {
            _session.SetMoveInformationDisplayMode(selectedLocalInformationMode);
            GuiOperationLog.User("Changed local move information display", $"mode={selectedLocalInformationMode}");
            _previousMouse = mouse;
            return;
        }

        MoveTrendDisplayMode? localTrendMode = _session.CurrentMode.Kind switch
        {
            GoAppModeKind.Playing => MoveTrendChartRenderer.GetLocalTrendDisplayModeButtonHit(point, _session.MoveTrendDisplayMode),
            GoAppModeKind.GameOver => MoveTrendChartRenderer.GetCompletedLocalGameTrendDisplayModeButtonHit(point, _session, _session.MoveTrendDisplayMode),
            _ => null,
        };
        if (localTrendMode is { } selectedLocalTrendMode)
        {
            _session.SetMoveTrendDisplayMode(selectedLocalTrendMode);
            GuiOperationLog.User("Changed local trend display", $"mode={selectedLocalTrendMode}");
            _previousMouse = mouse;
            return;
        }

        var localChartPopupOpenHit = _session.CurrentMode.Kind switch
        {
            GoAppModeKind.Playing => PopupTrendChartRenderer.GetLocalLiveChartPopupOpenHit(point),
            GoAppModeKind.GameOver => PopupTrendChartRenderer.GetCompletedLocalGameChartPopupOpenHit(point),
            _ => false,
        };
        if (_session.CanOpenLocalChartPopup && localChartPopupOpenHit)
        {
            ResetReadOnlyChartPopupDoubleClick();
            _session.OpenLocalChartPopup();
            _previousMouse = mouse;
            return;
        }

        if (isLocalAppsIntermission && _session.IsAppProviderGameSettingsDialogOpen)
        {
            TryHandleAppProviderGameSettingsClick(point);
            _previousMouse = mouse;
            return;
        }
        if (isLocalAppsIntermission &&
            RandomSeedRowComponent.Ponnuki.GetHit(point,
                LocalMatchIntermissionPage.Default.CreateRandomSeedModel(_session)) is { } ponnukiSeedTarget)
        {
            EditPonnukiRandomSeed(ponnukiSeedTarget switch
            {
                RandomSeedRowTarget.Provider => PonnukiRandomSeedRole.Provider,
                RandomSeedRowTarget.Black => PonnukiRandomSeedRole.Player1,
                _ => PonnukiRandomSeedRole.Player2,
            });
            _previousMouse = mouse;
            return;
        }
        if (isLocalAppsIntermission && localMatchScreen.BackToTitleButton.IsHit(point))
        {
            _session.ReturnToUseSelection();
        }
        else if (isLocalAppsIntermission && LocalMatchIntermissionPage.Default.AppProviderGameSettingsButton.IsHit(point))
        {
            OpenAppProviderGameSettings();
        }
        else if (isLocalAppsIntermission && LocalMatchIntermissionPage.Default.ChangeAppProviderButton.IsHit(point))
        {
            _session.ReturnToUseSelection();
            _lobbyInput.TryOpenCasualApp(GoLobbyPages.CaptureGame);
            GuiOperationLog.User("Returned to App Provider selection", "app=ponnuki");
        }
        else if (isLocalAppsIntermission &&
                 _session.CanStartPlaying &&
                 localMatchScreen.StartPlayingButton.IsHit(point))
        {
            StartPonnukiApp();
        }
        else if (isSetupMode && localMatchScreen.GetSetupAction(point, LocalMatchSetupPresentation.Create(_session)) is { } setupAction)
        {
            switch (setupAction)
            {
                case LocalMatchSetupAction.Back:
                    _session.ReturnToUseSelection();
                    break;
                case LocalMatchSetupAction.ImportRecord:
                    ImportSgf();
                    break;
                case LocalMatchSetupAction.ClearRecord:
                    _session.ClearSgfGameRecord();
                    break;
                case LocalMatchSetupAction.ReviewRecord:
                    StartReviewingStoredGameRecord();
                    break;
                case LocalMatchSetupAction.EditBoard:
                    StartWhiteboardFromLocalSetup();
                    break;
                case LocalMatchSetupAction.EditBlackSeed:
                    EditLocalMatchRandomSeed(GoStone.Black);
                    break;
                case LocalMatchSetupAction.EditWhiteSeed:
                    EditLocalMatchRandomSeed(GoStone.White);
                    break;
                case LocalMatchSetupAction.StartMatch:
                    StartLocalMatch();
                    break;
            }
        }
        else if (isPlayerSelectionIntermission &&
                 localMatchScreen.GetHandleHit(point, _session.UseKind == GoAppUseKind.LocalApps) is { } handleStone)
        {
            BeginOrMoveLocalMatchHandleEdit(point, handleStone);
        }
        else if (isPlayerSelectionIntermission &&
                 localMatchScreen.GetPlayerSelectorBounds(GoStone.Black, isLocalAppsIntermission).Contains(point))
        {
            EndHumanPlayerNameEdit(commit: true);
            _session.OpenPlayerSelectionDialog(GoStone.Black);
        }
        else if (isPlayerSelectionIntermission &&
                 localMatchScreen.GetPlayerSelectorBounds(GoStone.White, isLocalAppsIntermission).Contains(point))
        {
            EndHumanPlayerNameEdit(commit: true);
            _session.OpenPlayerSelectionDialog(GoStone.White);
        }
        else if (isPlayerSelectionIntermission &&
                 localMatchScreen.GetPlayerKindRow(GoStone.Black, isLocalAppsIntermission).GetPlayerKindHit(point) is { } blackPlayerKind)
        {
            EndHumanPlayerNameEdit(commit: true);
            _session.SetPlayerKind(GoStone.Black, blackPlayerKind);
        }
        else if (isPlayerSelectionIntermission && _session.BlackPlayerKind == GoPlayerKind.Computer &&
                 (isLocalAppsIntermission
                     ? GtpEngineRenderer.GetPonnukiBlackGtpEngineBrowseButtonHit(point)
                     : GtpEngineRenderer.GetBlackGtpEngineBrowseButtonHit(point)))
        {
            OpenGtpEngineSelectionDialog(GoStone.Black);
        }
        else if (isPlayerSelectionIntermission &&
                 localMatchScreen.GetPlayerKindRow(GoStone.White, isLocalAppsIntermission).GetPlayerKindHit(point) is { } whitePlayerKind)
        {
            EndHumanPlayerNameEdit(commit: true);
            _session.SetPlayerKind(GoStone.White, whitePlayerKind);
        }
        else if (isPlayerSelectionIntermission && _session.WhitePlayerKind == GoPlayerKind.Computer &&
                 (isLocalAppsIntermission
                     ? GtpEngineRenderer.GetPonnukiWhiteGtpEngineBrowseButtonHit(point)
                     : GtpEngineRenderer.GetWhiteGtpEngineBrowseButtonHit(point)))
        {
            OpenGtpEngineSelectionDialog(GoStone.White);
        }
        else if (humanPlayerNameHit is { } playerNameStone)
        {
            BeginHumanPlayerNameEdit(point, playerNameStone);
        }
        else if (PlayersComponent.Default.GetEngineErrorLogHit(point, _session))
        {
            OpenEngineLog();
        }
        else
        {
            _playingScene.TryHandleMouseClick(point);
        }
    }

    private bool TryHandlePlayRoomModalClick(Point point)
    {
        switch (_session.ActiveWindowId)
        {
            case ActiveWindowId.GtpEngineEdit:
                return TryHandleGtpEngineEditPanelClick(point);
            case ActiveWindowId.GtpEngineSelection:
                return TryHandleGtpEngineSelectionDialogClick(point);
            case ActiveWindowId.PlayerSelection:
            case ActiveWindowId.PlayerEdit:
            case ActiveWindowId.ClientIdentitySelection:
            case ActiveWindowId.ClientIdentityEdit:
                TryHandlePlayerSelectionDialogClick(point);
                return true;
            case ActiveWindowId.QuickClientIdentitySelection:
                return TryHandleQuickClientIdentitySelectionClick(point);
            case ActiveWindowId.GtpEngineGuiOptions:
            case ActiveWindowId.GtpEngineComboSelection:
                if (_session.IsAppProviderGameSettingsDialogOpen)
                    TryHandleAppProviderGameSettingsClick(point);
                else
                    TryHandleGtpEngineEditPanelClick(point);
                return true;
            case ActiveWindowId.GtpEngineDeleteConfirmation:
                return TryHandleGtpEngineDeleteConfirmationClick(point);
            case ActiveWindowId.TournamentRulesSelection:
            case ActiveWindowId.TournamentRulesEdit:
                return _tournamentRulesSetting.TryHandleMouseClick(
                    point,
                    _goPresentationServices is null ? null : (caretPoint, text) => TournamentRuleRenderer.GetDisplayNameCaretIndex(_goPresentationServices.Stationery, caretPoint, text),
                    _goPresentationServices is null ? null : (caretPoint, field, text) => TournamentRuleEditorLayout.GetNumericCaretIndex(caretPoint, field, text, _goPresentationServices.Stationery.GetTextCaretIndex));
            case ActiveWindowId.TournamentRulesDeleteConfirmation:
                return _tournamentRulesSetting.TryHandleMouseClick(point);
            case ActiveWindowId.CgosAdminPlayerSelection:
                return TryHandleCgosAdminPlayerSelectionDialogClick(point);
            case ActiveWindowId.CgosConnectionEdit:
                return TryHandleCgosConnectionEditPanelClick(point);
            case ActiveWindowId.CatalogOrderEditor:
                return TryHandleCatalogOrderEditorClick(point);
            case ActiveWindowId.ReviewChartPopup:
                if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
                    HandleReviewChartPopupClick(point);
                else
                    HandleReadOnlyChartPopupClick(point);
                return true;
            case ActiveWindowId.InitialPositionConcierge:
                return _playingScene.TryHandleMouseClick(point);
            case ActiveWindowId.BoardEditing:
                return TryHandleBoardEditingClick(point);
            case ActiveWindowId.VariationEditing:
                return TryHandleVariationEditingClick(point);
            case ActiveWindowId.CgosMatchNotification:
                return TryHandleCgosMatchNotificationClick(point);
            default:
                return false;
        }
    }

    private bool TryHandleBundledReviewMouse(MouseState mouse, Point point)
    {
        if (_isCommentEditorOpen)
        {
            var commentDialog = TextAreaDialog.Default;
            Mouse.SetCursor(commentDialog.IsTextBoxHit(point) ? MouseCursor.IBeam : MouseCursor.Arrow);
            if (_previousMouse.LeftButton == ButtonState.Released && mouse.LeftButton == ButtonState.Pressed)
            {
                commentDialog.SetHasChanges(_commentTextArea.Text != _commentEditorInitialText);
                if (commentDialog.IsTextBoxHit(point) && _goPresentationServices is not null)
                {
                    _commentTextArea.BeginMouseSelection(
                        commentDialog.GetCaretIndex(_goPresentationServices.Stationery, point, _commentTextArea.Text),
                        IsShiftDown());
                }
                else if (commentDialog.ApplyButton.IsHit(point))
                {
                    if (_commentTextArea.Text != _commentEditorInitialText) CommitCommentEditor(saveToFile: true);
                    else CancelCommentEditor();
                }
                else if (commentDialog.DiscardButton.IsHit(point))
                {
                    CancelCommentEditor();
                    BeginDiscardTransition();
                }
            }
            else if (mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Pressed &&
                     _commentTextArea.IsMouseSelecting && _goPresentationServices is not null)
            {
                _commentTextArea.UpdateMouseSelection(
                    commentDialog.GetCaretIndex(_goPresentationServices.Stationery, point, _commentTextArea.Text));
            }
            else if (mouse.LeftButton == ButtonState.Released)
            {
                _commentTextArea.EndMouseSelection();
            }
            return true;
        }
        if (_isReviewUnsavedChangesConfirmationOpen)
        {
            if (_previousMouse.LeftButton == ButtonState.Released && mouse.LeftButton == ButtonState.Pressed)
            {
                if (HeadUpDisplayComponent.Default.ReviewUnsavedChangesConfirmation.SaveButton.IsHit(point) == true) SavePendingReviewExit();
                else if (HeadUpDisplayComponent.Default.ReviewUnsavedChangesConfirmation.DiscardButton.IsHit(point) == true) CompletePendingReviewExit(discardChanges: true);
                else if (HeadUpDisplayComponent.Default.ReviewUnsavedChangesConfirmation.CancelButton.IsHit(point) == true) CancelPendingReviewExit();
            }
            return true;
        }
        return false;
    }

    private void UpdateBundledPlayRoomMouseHover(MouseState mouse, Point point)
    {
        UpdateTextBoxMouseDrag(mouse, point);
        var isGtpEngineOptionInputPopupOpen =
            _activeGtpEngineIntegerOption is not null ||
            _activeGtpEngineStringOption is not null;
        if (isGtpEngineOptionInputPopupOpen)
        {
            Mouse.SetCursor(MouseCursor.Arrow);
        }
        else
        {
            UpdateCatalogOrderDrag(mouse, point);
            var engineErrorLogHovered = _session.UseKind == GoAppUseKind.LocalPlay &&
                PlayersComponent.Default.GetEngineErrorLogHit(point, _session);
            var boardLensButtonHovered = _session.CurrentMode.Kind == GoAppModeKind.Reviewing &&
                BoardAndReviewScreen.Default.Review.BoardLensButton.IsHit(point);
            var boardLensFamilyButtonHovered = _session.CurrentMode.Kind == GoAppModeKind.Reviewing &&
                BoardAndReviewScreen.Default.Review.BoardLensNextButton.IsHit(point);
            var boardLensExitButtonHovered = _session.CurrentMode.Kind == GoAppModeKind.Reviewing &&
                BoardAndReviewScreen.Default.Review.BoardLensExitButton.IsHit(point);
            var boardLensPreviousButtonHovered = _session.CurrentMode.Kind == GoAppModeKind.Reviewing &&
                BoardAndReviewScreen.Default.Review.BoardLensPreviousButton.IsHit(point);
            Mouse.SetCursor(engineErrorLogHovered || boardLensButtonHovered || boardLensFamilyButtonHovered || boardLensExitButtonHovered || boardLensPreviousButtonHovered
                ? MouseCursor.Hand
                : MouseCursor.Arrow);
            if (_variationSession is null)
            {
                UpdateReviewMouseRepeat(mouse, point);
                UpdateReviewPopupSeekDrag(mouse, point);
            }
        }
    }

    private bool TryHandleBundledInputPopupClick(Point point)
    {
        if (_tournamentRulesSetting.IsTimeInputOpen)
        {
            if (HeadUpDisplayComponent.Default.PopupTimeUnderline.IsTextBoxHit(point, out var part) == true)
                _tournamentRulesSetting.BeginTimeInputSelection(part,
                    HeadUpDisplayComponent.Default.PopupTimeUnderline.GetCaretIndex(_goPresentationServices!.Stationery, part, point, _tournamentRulesSetting.TimeInputTexts[part]));
            else
            {
                var spinHandled = false;
                if (_goPresentationServices is not null)
                {
                    for (var index = 0; index < 3; index++)
                    {
                        var spin = HeadUpDisplayComponent.Default.PopupTimeUnderline.SpinButtons[index];
                        var step = index == 0 ? 1 : 1;
                        if (spin.UpButton.IsHit(point)) { _tournamentRulesSetting.ChangeTimeInput(index, step); spinHandled = true; break; }
                        if (spin.DownButton.IsHit(point)) { _tournamentRulesSetting.ChangeTimeInput(index, -step); spinHandled = true; break; }
                    }
                }
                if (!spinHandled && HeadUpDisplayComponent.Default.PopupTimeUnderline.OkButton.IsHit(point) == true)
                    _tournamentRulesSetting.CommitTimeInput();
                else if (!spinHandled && HeadUpDisplayComponent.Default.PopupTimeUnderline.CancelButton.IsHit(point) == true)
                    _tournamentRulesSetting.CancelTimeInput();
            }
            return true;
        }

        if (_tournamentRulesSetting.IsMoveLimitInputOpen)
        {
            if (HeadUpDisplayComponent.Default.PopupNumberUnderline.IsTextBoxHit(point) == true)
                _tournamentRulesSetting.BeginMoveLimitInputSelection(
                    HeadUpDisplayComponent.Default.PopupNumberUnderline.GetCaretIndex(_goPresentationServices!.Stationery, point, _tournamentRulesSetting.MoveLimitInputText), IsShiftDown());
            else
            {
                var spinHandled = false;
                if (HeadUpDisplayComponent.Default.PopupNumberUnderline.SpinButtons.Count >= 3)
                for (var index = 0; index < 3; index++)
                {
                    var step = index switch { 0 => 100, 1 => 10, _ => 1 };
                    var spinButton = HeadUpDisplayComponent.Default.PopupNumberUnderline.SpinButtons[index];
                    if (spinButton.UpButton.IsHit(point))
                    {
                        _tournamentRulesSetting.ChangeMoveLimitInput(step);
                        spinHandled = true;
                        break;
                    }
                    if (spinButton.DownButton.IsHit(point))
                    {
                        _tournamentRulesSetting.ChangeMoveLimitInput(-step);
                        spinHandled = true;
                        break;
                    }
                }
                if (!spinHandled && HeadUpDisplayComponent.Default.PopupNumberUnderline.OkButton.IsHit(point) == true)
                    _tournamentRulesSetting.CommitMoveLimitInput();
                else if (!spinHandled && HeadUpDisplayComponent.Default.PopupNumberUnderline.CancelButton.IsHit(point) == true)
                    _tournamentRulesSetting.CancelMoveLimitInput();
            }
            return true;
        }

        if (_tournamentRulesSetting.IsKomiInputOpen)
        {
            if (HeadUpDisplayComponent.Default.PopupNumberUnderline.IsTextBoxHit(point) == true)
                _tournamentRulesSetting.BeginKomiInputSelection(
                    HeadUpDisplayComponent.Default.PopupNumberUnderline.GetCaretIndex(_goPresentationServices!.Stationery, point, _tournamentRulesSetting.KomiInputText), IsShiftDown());
            else if (HeadUpDisplayComponent.Default.PopupNumberUnderline.StepUpButton?.IsHit(point) == true)
                _tournamentRulesSetting.ChangeKomiInput(0.5m);
            else if (HeadUpDisplayComponent.Default.PopupNumberUnderline.StepDownButton?.IsHit(point) == true)
                _tournamentRulesSetting.ChangeKomiInput(-0.5m);
            else if (HeadUpDisplayComponent.Default.PopupNumberUnderline.OkButton.IsHit(point) == true)
                _tournamentRulesSetting.CommitKomiInput();
            else if (HeadUpDisplayComponent.Default.PopupNumberUnderline.CancelButton.IsHit(point) == true)
                _tournamentRulesSetting.CancelKomiInput();
            return true;
        }
        if (_activeGtpEngineIntegerOption is not null)
        {
            if (HeadUpDisplayComponent.Default.PopupNumberUnderline.IsTextBoxHit(point) == true)
            {
                _gtpEngineIntegerOptionTextBox.BeginMouseSelection(
                    HeadUpDisplayComponent.Default.PopupNumberUnderline.GetCaretIndex(_goPresentationServices!.Stationery, point, _gtpEngineIntegerOptionTextBox.Text),
                    IsShiftDown());
            }
            else if (HeadUpDisplayComponent.Default.PopupNumberUnderline.OkButton.IsHit(point) == true)
                CommitGtpEngineIntegerInput();
            else if (HeadUpDisplayComponent.Default.PopupNumberUnderline.ClearButton.IsHit(point) == true &&
                     (_activeLocalMatchRandomSeedStone is not null || _activePonnukiRandomSeedRole is not null || _activeCgosRandomSeedStone is not null))
            {
                _gtpEngineIntegerOptionTextBox.Begin("");
                _gtpEngineIntegerInputMessage = "EMPTY: AUTO";
            }
            else if (HeadUpDisplayComponent.Default.PopupNumberUnderline.CancelButton.IsHit(point) == true)
                CancelGtpEngineIntegerInput();
            return true;
        }
        if (_activeGtpEngineStringOption is not null)
        {
            if (_goPresentationServices is not null && TextInputDialog.IsTextBoxHit(point))
            {
                _gtpEngineStringOptionTextBox.BeginMouseSelection(
                    HeadUpDisplayComponent.Default.TextInputDialog.GetCaretIndex(_goPresentationServices!.Stationery, point, _gtpEngineStringOptionTextBox.Text),
                    IsShiftDown());
            }
            else if (TextInputDialog.IsDefaultButtonHit(point))
                RestoreGtpEngineStringInputDefault();
            else if (TextInputDialog.IsOkButtonHit(point))
                CommitGtpEngineStringInput();
            else if (TextInputDialog.IsCancelButtonHit(point))
                CancelGtpEngineStringInput();
            return true;
        }
        return false;
    }

    private void UpdateCatalogOrderDrag(MouseState mouse, Point point)
    {
        if (_session.ActiveWindowId != ActiveWindowId.CatalogOrderEditor)
            return;

        UpdateCatalogOrderDrag(_session.TournamentRulesOrderEditor, mouse, point);
        UpdateCatalogOrderDrag(_session.GtpEngineOrderEditor, mouse, point);
        UpdateCatalogOrderDrag(_session.CgosConnectionOrderEditor, mouse, point);
        UpdateCatalogOrderDrag(_session.PlayerOrderEditor, mouse, point);
    }

    private void UpdateCatalogOrderDrag<T>(CatalogOrderEditor<T> editor, MouseState mouse, Point point)
    {
        if (!editor.IsOpen || editor.DraggedIndex < 0)
        {
            return;
        }

        if (mouse.LeftButton == ButtonState.Released)
        {
            editor.EndDrag();
            return;
        }

        if (CatalogOrderPresenter.GetCatalogOrderCardHit(point, editor) is { } index)
        {
            editor.DragTo(index);
        }
    }

    private bool IsLocalPlayUseKind() =>
        _session.UseKind is GoAppUseKind.LocalPlay or GoAppUseKind.LocalApps;

    private void RouteBundledPlayRoomTextInput(char character)
    {
        if (_isCommentEditorOpen)
        {
            _commentTextArea.TryInputCharacter(character);
            return;
        }
        if (_activeGtpEngineIntegerOption is not null)
        {
            if (char.IsDigit(character) || (character == '-' && _gtpEngineIntegerOptionTextBox.CaretIndex == 0))
                _gtpEngineIntegerOptionTextBox.TryInputCharacter(character);
            return;
        }
        if (_activeGtpEngineStringOption is not null)
        {
            if (!_gtpEngineStringOptionTextBox.TryInputCharacter(character))
                _gtpEngineStringInputMessage = $"TEXT IS TOO LONG (MAX {GtpEngineGuiOptionSpec.MaximumTextLength})";
            return;
        }
        if (!IsActive || !_inputArmed) return;

        // モーダル表示中の入力欄を、背後の画面に残った編集状態より優先します。
        if (_session.IsGtpEngineEditPanelOpen && TryInputGtpEngineEditCharacter(character))
        {
            return;
        }

        if (TryInputPlayerEditCharacter(character)) return;

        if (TryInputClientIdentityProfileEditCharacter(character))
        {
            _receivedClientIdentityTextInput = true;
            return;
        }

        if (TryInputHumanPlayerNameCharacter(character)) return;

        if (TryInputLocalMatchHandleCharacter(character)) return;

        if (TryInputCgosCredentialCharacter(character)) return;

        if (TryInputCgosConnectionEditCharacter(character))
        {
            return;
        }

        if (TryInputGtpEngineEditCharacter(character))
        {
            return;
        }

        _tournamentRulesSetting.TryInputCharacter(character);
    }

    private void OnTextCompositionChanged(TextCompositionState composition)
    {
        if (_isCommentEditorOpen)
        {
            _commentEditorComposition = composition;
            return;
        }
        if (_session.IsPlayerEditPanelOpen && _session.ActivePlayerEditField is not null)
        {
            _session.SetPlayerEditComposition(composition);
            return;
        }
        _session.SetPlayerEditComposition(TextCompositionState.Empty);
        _gtpEngineStringComposition = _activeGtpEngineStringOption is null
            ? TextCompositionState.Empty
            : composition;
    }

    private enum ReviewExitAction { BackToHome, UsePosition }
}
