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
    private bool TryHandleGtpEngineSelectionDialogClick(Point point)
    {
        if (!_session.IsGtpEngineSelectionDialogOpen)
        {
            return false;
        }

        if (_session.GtpEngineOrderEditor.IsOpen)
        {
            return TryHandleGtpEngineOrderEditorClick(point);
        }

        if (_session.IsGtpEngineDeleteConfirmationOpen)
        {
            return TryHandleGtpEngineDeleteConfirmationClick(point);
        }

        if (GtpEngineRenderer.TryGetGtpEngineSelectionDialogPathCopyText(point, _session, out var path))
        {
            _clipboardService.TrySetText(path);
            return true;
        }

        var selector = _session.GetEngineSelector();
        var command = SharedEngineSelectorScreen.Hit(point, selector);
        if (command is SharedEngineSelectorCommand.PreviousProperties or
            SharedEngineSelectorCommand.NextProperties)
        {
            selector.MovePropertiesPage(command == SharedEngineSelectorCommand.PreviousProperties ? -1 : 1);
            return true;
        }

        if (command == SharedEngineSelectorCommand.Cancel)
        {
            _session.CancelGtpEngineSelectionDialog();
            return true;
        }

        if (selector.IsLoading)
            return true;

        if (command == SharedEngineSelectorCommand.CheckProtocol && _session.GtpEngineDialogSelectionIndex >= 0)
        {
            BeginCgosEngineProtocolCheck(_session.GtpEngineProfiles[_session.GtpEngineDialogSelectionIndex]);
            return true;
        }

        if (!_session.IsGtpEngineManagement && command == SharedEngineSelectorCommand.Use)
        {
            if (BeginSelectedPonnukiPlayerCheck()) return true;
            if (_session.CanCommitGtpEngineSelection)
            {
                var selectionPurpose = _session.EngineSelectionPurpose;
                var selectedEngine = _session.GtpEngineProfiles[_session.GtpEngineDialogSelectionIndex];
                _session.CommitGtpEngineSelectionDialog();
                GuiOperationLog.User("Selected GTP engine",
                    $"purpose={selectionPurpose}; name={selectedEngine.DisplayName}; id={selectedEngine.Id}");
                if (_session.EngineSelectionPurpose == GtpEngineSelectionPurpose.AppProvider)
                {
                    ApplicationSettings.SaveLastSelectedAppProviderEngine(
                        _session.GtpEngineSelectionAppId,
                        _session.SelectedAppProviderEngine.ExecutablePath);
                    RecheckPonnukiProvider();
                }
            }
            return true;
        }

        if (_session.CanOpenLobbyEngineSettings && command == SharedEngineSelectorCommand.Settings)
        {
            _session.OpenLobbyEngineSettings();
            return true;
        }

        var canManage = _session.EngineSelectionPurpose != GtpEngineSelectionPurpose.PlayerEdit;
        if (canManage && command == SharedEngineSelectorCommand.Add)
        {
            _session.OpenGtpEngineAddPanel();
            return true;
        }

        if (canManage && command == SharedEngineSelectorCommand.Edit)
        {
            _session.OpenGtpEngineEditPanel();
            return true;
        }

        if (canManage && command == SharedEngineSelectorCommand.Duplicate)
        {
            _session.OpenGtpEngineDuplicatePanel();
            return true;
        }

        if (canManage && command == SharedEngineSelectorCommand.Delete)
        {
            _session.OpenGtpEngineDeleteConfirmation();
            return true;
        }

        if (canManage && _session.GtpEngineProfiles.Count > 1 &&
            command == SharedEngineSelectorCommand.Order)
        {
            _session.OpenGtpEngineOrderEditor();
            return true;
        }

        if (command == SharedEngineSelectorCommand.Previous)
        {
            _session.MoveGtpEngineSelectionPage(-1);
            return true;
        }

        if (command == SharedEngineSelectorCommand.Next)
        {
            _session.MoveGtpEngineSelectionPage(1);
            return true;
        }

        if (GtpEngineRenderer.GetGtpEngineSelectionDialogListItemHit(point, _session) is { } index)
        {
            _session.SelectGtpEngineDialogItem(index);
            return true;
        }

        return true;
    }

    private bool TryHandleGtpEngineOrderEditorClick(Point point)
    {
        var editor = _session.GtpEngineOrderEditor;
        if (CatalogOrderPresenter.GetCatalogOrderCancelButtonHit(point) && editor.HasChanges)
        {
            _session.CancelGtpEngineOrderEditor();
            BeginDiscardTransition();
            return true;
        }

        if (CatalogOrderPresenter.GetCatalogOrderSaveButtonHit(point))
        {
            if (editor.HasChanges)
            {
                _session.CommitGtpEngineOrderEditor();
                _lobbyGuiController.SaveEngines(_session.EngineRegistrations);
                RefreshCurrentGtpEngineAppCompatibilities();
            }
            else _session.CancelGtpEngineOrderEditor();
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

    private bool TryHandleGtpEngineDeleteConfirmationClick(Point point)
    {
        if (GtpEngineRenderer.GetGtpEngineDeleteConfirmationCancelButtonHit(point))
        {
            _session.CloseGtpEngineDeleteConfirmation();
            return true;
        }

        if (GtpEngineRenderer.GetGtpEngineDeleteConfirmationConfirmButtonHit(point))
        {
            _session.RemoveSelectedGtpEngine();
            _lobbyGuiController.SaveEngines(_session.EngineRegistrations);
            RefreshCurrentGtpEngineAppCompatibilities();
            return true;
        }

        return true;
    }

    private bool TryHandleGtpEngineEditPanelClick(Point point)
    {
        if (!_session.IsGtpEngineEditPanelOpen && !_session.IsEntryEngineOptionsDialogOpen)
        {
            return false;
        }

        if (_session.IsGtpEngineGuiOptionsDialogOpen)
        {
            if (_session.IsGtpEngineRandomMoveSelectionDialogOpen)
            {
                if (GtpEngineRenderer.GetGtpEngineRandomMoveSelectionDialogPagerStep(point) is { } comboPageStep)
                    _session.MoveGtpEngineRandomMoveSelectionPage(comboPageStep);
                else if (GtpEngineRenderer.GetGtpEngineRandomMoveSelectionDialogCancelButtonHit(point))
                    _session.CancelGtpEngineRandomMoveSelectionDialog();
                else if (GtpEngineRenderer.GetGtpEngineRandomMoveSelectionDialogSelectButtonHit(point))
                    _session.CommitGtpEngineRandomMoveSelectionDialog();
                else if (GtpEngineRenderer.GetGtpEngineRandomMoveSelectionDialogItemHit(point, _session) is { } itemIndex)
                    _session.SelectGtpEngineRandomMoveItem(itemIndex);

                return true;
            }

            if (GtpEngineRenderer.GetGtpEngineGuiOptionsDialogPagerStep(point) is { } optionPageStep)
            {
                _session.MoveGtpEngineGuiOptionsPage(optionPageStep);
                return true;
            }

            if (GtpEngineRenderer.GetGtpEngineGuiOptionsDialogCancelButtonHit(point) && _session.IsGtpEngineGuiOptionsDialogDirty)
            {
                _session.CancelGtpEngineGuiOptionsDialog();
                BeginDiscardTransition();
                return true;
            }

            if (GtpEngineRenderer.GetGtpEngineGuiOptionsDialogOkButtonHit(point))
            {
                if (_session.IsGtpEngineGuiOptionsDialogDirty) _session.CommitGtpEngineGuiOptionsDialog();
                else _session.CancelGtpEngineGuiOptionsDialog();
                return true;
            }

            if (GtpEngineRenderer.GetGtpEngineGuiOptionControlHit(point, _session) is { } optionHit)
            {
                var option = _session.ActiveGtpEngineGuiOptionSpecs[optionHit.Index];
                if (optionHit.Action == 3)
                {
                    _session.ResetGtpEngineGuiOptionDraft(option);
                    return true;
                }
                switch (option.Type)
                {
                    case "check":
                        _session.ToggleGtpEngineCheckOption(option);
                        break;
                    case "spin":
                        if (optionHit.Action == 2)
                            EditGtpEngineSpinOption(option);
                        else
                            _session.StepGtpEngineSpinOption(option, optionHit.Action == 0 ? -1 : 1);
                        break;
                    case "combo":
                        _session.OpenGtpEngineRandomMoveSelectionDialog(option);
                        break;
                    case "string":
                        EditGtpEngineStringOption(option);
                        break;
                    case "filename":
                        BrowseGtpEngineFilenameOption(option);
                        break;
                    case "button":
                        _session.ToggleGtpEngineButtonOption(option);
                        break;
                }
                return true;
            }

            return true;
        }

        if (GtpEngineRenderer.GetGtpEngineEditPanelCloseButtonHit(point) && _session.IsGtpEngineEditDirty)
        {
            EndGtpEngineEditField();
            _gtpEngineEditTextBox.Clear();
            RefreshCurrentGtpEngineAppCompatibilities();
            _session.CancelNewEngineProfileForPlayerEdit();
            _session.CloseGtpEngineEditPanel();
            BeginDiscardTransition();
            return true;
        }

        if (!_session.IsLobbyEngineSettings && GtpEngineRenderer.GetGtpEngineEditPanelFileBrowseButtonHit(point))
        {
            BrowseGtpEngineExecutablePath();
            return true;
        }

        if (!_session.IsLobbyEngineSettings && GtpEngineRenderer.GetGtpEngineEditPanelWorkingDirectoryBrowseButtonHit(point))
        {
            BrowseGtpEngineWorkingDirectory();
            return true;
        }

        if (_session.IsLobbyEngineSettings && GtpEngineRenderer.GetGtpEngineEditPanelLogButtonHit(point))
        {
            EndGtpEngineEditField();
            _session.ToggleGtpEngineEditLog();
            return true;
        }

        if (_session.IsLobbyEngineSettings && GtpEngineRenderer.GetGtpEngineEditPanelInitialPositionProfileButtonHit(point))
        {
            EndGtpEngineEditField();
            _session.CycleGtpEngineInitialPositionProfile();
            return true;
        }

        if (_session.IsLobbyEngineSettings && GtpEngineRenderer.GetGtpEngineEditPanelInitialPositionMethodButtonHit(point))
        {
            EndGtpEngineEditField();
            _session.CycleGtpEngineInitialPositionPreferredMethod();
            return true;
        }

        if (_session.IsLobbyEngineSettings && GtpEngineRenderer.GetGtpEngineEditPanelGuiOptionsButtonHit(point))
        {
            EndGtpEngineEditField();
            _session.OpenGtpEngineGuiOptionsDialog();
            return true;
        }

        if (GtpEngineRenderer.GetGtpEngineEditPanelSaveButtonHit(point))
        {
            if (_session.IsGtpEngineEditDirty)
            {
                if (SaveGtpEngineEditDraft()) CloseGtpEngineEditPanel();
            }
            else CloseGtpEngineEditPanel();
            return true;
        }

        if (!_session.IsLobbyEngineSettings && GtpEngineRenderer.GetGtpEngineEditPanelFieldHit(point) is { } field)
        {
            BeginOrMoveGtpEngineEditField(point, field);
            return true;
        }

        return true;
    }

    private void UpdateGtpEngineEditPanelByKeyboard(KeyboardState keyboard, GameTime gameTime)
    {
        if (!IsActive || !_inputArmed) return;

        if (!_session.IsGtpEngineEditPanelOpen)
        {
            _previousGtpEngineKeyboard = keyboard;
            return;
        }

        if (!_session.IsLobbyEngineSettings && keyboard.IsKeyDown(Keys.Tab) && _previousGtpEngineKeyboard.IsKeyUp(Keys.Tab))
        {
            MoveGtpEngineEditFocus(IsShiftDown(keyboard) ? -1 : 1);
            _previousGtpEngineKeyboard = keyboard;
            return;
        }

        if (_session.IsGtpEngineGuiOptionsDialogOpen)
        {
            _previousGtpEngineKeyboard = keyboard;
            return;
        }

        if (_session.ActiveGtpEngineEditField is { } field)
        {
            switch (_gtpEngineEditTextBox.HandleKeyboard(
                        keyboard,
                        _previousGtpEngineKeyboard,
                        gameTime,
                        _clipboardService,
                        allowClipboardExport: field != GtpEngineProfileEditField.DefaultCgosPlainTextPassword))
            {
                case TextBoxKeyboardAction.Commit:
                    EndGtpEngineEditField();
                    break;
                case TextBoxKeyboardAction.Cancel:
                    CancelGtpEngineEditField(field);
                    break;
                default:
                    SyncGtpEngineEditField(field);
                    break;
            }

            _previousGtpEngineKeyboard = keyboard;
            return;
        }

        if (IsNewGtpEngineKeyPress(keyboard, Keys.F5))
        {
            if (SaveGtpEngineEditDraft())
                CloseGtpEngineEditPanel();
        }

        _previousGtpEngineKeyboard = keyboard;
    }

    private bool TryInputGtpEngineEditCharacter(char character)
    {
        if (!_session.IsGtpEngineEditPanelOpen || _session.ActiveGtpEngineEditField is not { } field)
        {
            return false;
        }

        if (!_gtpEngineEditTextBox.TryInputCharacter(character))
        {
            _session.SetGtpEngineEditWarning("Text is too long.");
            return true;
        }

        SyncGtpEngineEditField(field);
        UpdateGtpEngineEditWarning();
        return true;
    }

    private void BeginOrMoveGtpEngineEditField(Point point, GtpEngineProfileEditField field)
    {
        var text = _session.ActiveGtpEngineEditField == field
            ? _gtpEngineEditTextBox.Text
            : _session.GetGtpEngineEditFieldText(field);
        var caretIndex = _presentationServices?.Presentation.GetGtpEngineEditPanelCaretIndex(point, field, text) ?? text.Length;

        if (_session.ActiveGtpEngineEditField == field)
        {
            _gtpEngineEditTextBox.BeginMouseSelection(caretIndex, IsShiftDown());
            SyncGtpEngineEditField(field);
            return;
        }

        _gtpEngineEditTextBox.Begin(text, caretIndex);
        _gtpEngineEditTextBox.BeginMouseSelection(caretIndex, extendSelection: false);
        SyncGtpEngineEditField(field);
        _session.BeginGtpEngineEditField(field, _gtpEngineEditTextBox.CaretIndex);
        UpdateGtpEngineEditWarning();
    }

    private void MoveGtpEngineEditFocus(int step)
    {
        var fields = new[]
        {
            GtpEngineProfileEditField.DisplayName,
            GtpEngineProfileEditField.ExecutablePath,
            GtpEngineProfileEditField.WorkingDirectory,
            GtpEngineProfileEditField.Arguments,
        };
        var currentIndex = _session.ActiveGtpEngineEditField is { } current
            ? Array.IndexOf(fields, current)
            : step > 0 ? -1 : 0;
        EndGtpEngineEditField();
        BeginGtpEngineEditField(fields[(currentIndex + step + fields.Length) % fields.Length]);
    }

    private void BeginGtpEngineEditField(GtpEngineProfileEditField field)
    {
        var text = _session.GetGtpEngineEditFieldText(field);
        _gtpEngineEditTextBox.Begin(text);
        _session.BeginGtpEngineEditField(field, _gtpEngineEditTextBox.CaretIndex);
        SyncGtpEngineEditField(field);
        UpdateGtpEngineEditWarning();
    }

    private void SyncGtpEngineEditField(GtpEngineProfileEditField field)
    {
        _session.SetGtpEngineEditField(field, _gtpEngineEditTextBox.Text, _gtpEngineEditTextBox.CaretIndex);
        _session.SetGtpEngineEditSelection(_gtpEngineEditTextBox.SelectionStart, _gtpEngineEditTextBox.SelectionLength);
    }

    private void EndGtpEngineEditField()
    {
        if (_session.ActiveGtpEngineEditField is not { })
        {
            return;
        }

        _session.EndGtpEngineEditField();
        _gtpEngineEditTextBox.Clear();
    }

    private void CancelGtpEngineEditField(GtpEngineProfileEditField field)
    {
        _gtpEngineEditTextBox.Begin(_session.GetGtpEngineEditFieldText(field));
        _session.EndGtpEngineEditField();
        _gtpEngineEditTextBox.Clear();
        _session.SetGtpEngineEditWarning("");
    }

    private void BrowseGtpEngineExecutablePath()
    {
        EndGtpEngineEditField();
        var source = _session.GtpEngineEditDraft;
        var fileName = _fileDialogService.OpenFile(new OpenFileDialogOptions
        {
            CheckFileExists = true,
            Filters = _platformExecutableService.SelectionFilters,
            InitialFileName = Path.GetFileName(source.ExecutablePath),
            InitialDirectory = GetInitialGtpEngineDirectory(source),
            Title = "Select engine executable",
        });

        if (fileName is null)
        {
            return;
        }

        _session.SetGtpEngineExecutablePathDraft(fileName);
    }

    private void EditGtpEngineStringOption(GtpEngineGuiOptionSpec option)
    {
        _activeGtpEngineStringOption = option;
        _session.ActivateModalWindow(ActiveWindowId.TextInput);
        _gtpEngineStringOptionTextBox.Begin(_session.GetGtpEngineGuiOptionDraft(option));
        _gtpEngineStringComposition = TextCompositionState.Empty;
        _previousGtpEngineStringKeyboard = Keyboard.GetState();
        _gtpEngineStringInputMessage = $"TEXT VALUE (MAX {GtpEngineGuiOptionSpec.MaximumTextLength})";
    }

    private void UpdateGtpEngineStringInputKeyboard(KeyboardState keyboard, GameTime gameTime)
    {
        var action = _gtpEngineStringOptionTextBox.HandleKeyboard(
            keyboard,
            _previousGtpEngineStringKeyboard,
            gameTime,
            _clipboardService);
        if (action == TextBoxKeyboardAction.Commit)
            CommitGtpEngineStringInput();
        else if (action == TextBoxKeyboardAction.Cancel)
            CancelGtpEngineStringInput();
        _previousGtpEngineStringKeyboard = keyboard;
    }

    private void CommitGtpEngineStringInput()
    {
        if (_activeGtpEngineStringOption is not { } option)
            return;

        _session.SetGtpEngineGuiOptionDraft(option, _gtpEngineStringOptionTextBox.Text);
        if (_session.IsAppProviderGameSettingsDialogOpen)
            QueueAppProviderSettingsEvaluation();
        CancelGtpEngineStringInput();
    }

    private void RestoreGtpEngineStringInputDefault()
    {
        if (_activeGtpEngineStringOption is not { } option)
            return;

        _gtpEngineStringOptionTextBox.Begin(option.DefaultValue);
        _gtpEngineStringInputMessage = "DEFAULT VALUE (PRESS OK TO APPLY)";
    }

    private void CancelGtpEngineStringInput()
    {
        _activeGtpEngineStringOption = null;
        _session.DeactivateModalWindow(ActiveWindowId.TextInput);
        _gtpEngineStringOptionTextBox.Clear();
        _gtpEngineStringComposition = TextCompositionState.Empty;
        _gtpEngineStringInputMessage = "";
        _gtpEngineStringInputMessage = "";
    }

    private void EditGtpEngineSpinOption(GtpEngineGuiOptionSpec option)
    {
        _activeLocalMatchRandomSeedStone = null;
        _activePonnukiRandomSeedRole = null;
        _activeCgosRandomSeedStone = null;
        _activeGtpEngineIntegerOption = option;
        _session.ActivateModalWindow(ActiveWindowId.IntegerInput);
        _gtpEngineIntegerOptionTextBox.Begin(_session.GetGtpEngineGuiOptionDraft(option));
        _previousGtpEngineIntegerKeyboard = Keyboard.GetState();
        _gtpEngineIntegerInputMessage = $"RANGE  {option.Min ?? int.MinValue} .. {option.Max ?? int.MaxValue}";
    }

    private void UpdateGtpEngineIntegerInputKeyboard(KeyboardState keyboard, GameTime gameTime)
    {
        var action = _gtpEngineIntegerOptionTextBox.HandleKeyboard(
            keyboard,
            _previousGtpEngineIntegerKeyboard,
            gameTime,
            _clipboardService,
            pasteCharacterFilter: character => char.IsDigit(character) || character == '-');
        if (action == TextBoxKeyboardAction.Commit)
            CommitGtpEngineIntegerInput();
        else if (action == TextBoxKeyboardAction.Cancel)
            CancelGtpEngineIntegerInput();
        _previousGtpEngineIntegerKeyboard = keyboard;
    }

    private void CommitGtpEngineIntegerInput()
    {
        if (_activeGtpEngineIntegerOption is not { } option)
            return;
        if (IsEditingEntryRandomSeed && string.IsNullOrWhiteSpace(_gtpEngineIntegerOptionTextBox.Text))
        {
            _session.SetGtpEngineGuiOptionDraft(option, "");
            CancelGtpEngineIntegerInput();
            return;
        }
        if (_activeLocalMatchRandomSeedStone is { } stone && string.IsNullOrWhiteSpace(_gtpEngineIntegerOptionTextBox.Text))
        {
            _session.SetLocalMatchRandomSeedText(stone, "");
            CancelGtpEngineIntegerInput();
            return;
        }
        if (_activePonnukiRandomSeedRole is { } role && string.IsNullOrWhiteSpace(_gtpEngineIntegerOptionTextBox.Text))
        {
            _session.SetPonnukiRandomSeedText(role, "");
            CancelGtpEngineIntegerInput();
            return;
        }
        if (_activeCgosRandomSeedStone is { } cgosStone && string.IsNullOrWhiteSpace(_gtpEngineIntegerOptionTextBox.Text))
        {
            _session.SetCgosRandomSeedText(cgosStone, "");
            CancelGtpEngineIntegerInput();
            return;
        }
        if (!int.TryParse(_gtpEngineIntegerOptionTextBox.Text, out var value))
        {
            _gtpEngineIntegerInputMessage = "ENTER A VALID INTEGER";
            return;
        }
        var minimum = option.Min ?? int.MinValue;
        var maximum = option.Max ?? int.MaxValue;
        if (value < minimum || value > maximum)
        {
            _gtpEngineIntegerInputMessage = $"OUT OF RANGE  {minimum} .. {maximum}";
            return;
        }
        if (_activeLocalMatchRandomSeedStone is { } localMatchStone)
            _session.SetLocalMatchRandomSeedText(localMatchStone, value.ToString());
        else if (_activePonnukiRandomSeedRole is { } ponnukiRole)
            _session.SetPonnukiRandomSeedText(ponnukiRole, value.ToString());
        else if (_activeCgosRandomSeedStone is { } fixedCgosStone)
            _session.SetCgosRandomSeedText(fixedCgosStone, value.ToString());
        else
        {
            _session.SetGtpEngineGuiOptionDraft(option, value.ToString());
            if (_session.IsAppProviderGameSettingsDialogOpen)
                QueueAppProviderSettingsEvaluation();
        }
        CancelGtpEngineIntegerInput();
    }

    private void CancelGtpEngineIntegerInput()
    {
        _activeGtpEngineIntegerOption = null;
        _activeLocalMatchRandomSeedStone = null;
        _activePonnukiRandomSeedRole = null;
        _activeCgosRandomSeedStone = null;
        _session.DeactivateModalWindow(ActiveWindowId.IntegerInput);
        _gtpEngineIntegerOptionTextBox.Clear();
        _gtpEngineIntegerInputMessage = "";
    }

    private void BrowseGtpEngineFilenameOption(GtpEngineGuiOptionSpec option)
    {
        var fileName = _fileDialogService.OpenFile(new OpenFileDialogOptions
        {
            CheckFileExists = false,
            InitialFileName = Path.GetFileName(_session.GetGtpEngineGuiOptionDraft(option)),
            Filters = [new FileDialogFilter("All files", ["*.*"])],
            Title = $"Select {option.Label}",
        });
        if (fileName is not null)
        {
            if (fileName.Length > GtpEngineGuiOptionSpec.MaximumTextLength)
                ShowMessage($"The file path exceeds {GtpEngineGuiOptionSpec.MaximumTextLength} characters.", "GTP engine option");
            else
                _session.SetGtpEngineGuiOptionDraft(option, fileName);
        }
    }

    private void BrowseGtpEngineWorkingDirectory()
    {
        EndGtpEngineEditField();
        var selectedPath = _fileDialogService.SelectFolder(new FolderDialogOptions
        {
            AllowCreateFolder = true,
            InitialDirectory = GetInitialGtpEngineDirectory(_session.GtpEngineEditDraft),
            Title = "Select engine working directory",
        });

        if (selectedPath is null)
        {
            return;
        }

        _session.SetGtpEngineWorkingDirectoryDraft(WorkingDirectoryModel.FromString(selectedPath));
    }

    private bool SaveGtpEngineEditDraft()
    {
        EndGtpEngineEditField();
        if (!ValidateGtpEngineEditDraft(out var profile, out var warning))
        {
            _session.SetGtpEngineEditWarning(warning);
            return false;
        }

        if (_session.IsLobbyEngineSettings) _session.SaveLobbyEngineSettings(profile);
        else
        {
            var copy = _session.PendingEngineRegistrationCopy;
            var registration = profile.ToRegistration();
            var registrations = _session.EngineRegistrations.ToList();
            if (_session.IsGtpEngineAddPanelMode) registrations.Add(registration);
            else
            {
                var index = registrations.FindIndex(item => item.Id == registration.Id);
                if (index < 0)
                {
                    _session.SetGtpEngineEditWarning("ENGINE PROFILE IS NO LONGER REGISTERED.");
                    return false;
                }
                registrations[index] = registration;
            }
            _lobbyGuiController.SaveEngines(registrations, copy);
            _session.SaveGtpEngineEditDraft(profile);
            _session.CompleteNewEngineProfileForPlayerEdit(profile.Id);
        }
        return true;
    }

    private void CloseGtpEngineEditPanel()
    {
        _gtpEngineEditTextBox.Clear();
        RefreshCurrentGtpEngineAppCompatibilities();
        _session.CloseGtpEngineEditPanel();
    }

    private bool ValidateGtpEngineEditDraft(out GtpEngineProfile profile, out string warning)
    {
        profile = _session.GtpEngineEditDraft.Clone();
        profile.DisplayName = profile.DisplayName.Trim();
        profile.ExecutablePath = profile.ExecutablePath.Trim();
        profile.WorkingDirectoryModel = WorkingDirectoryModel.FromString(profile.WorkingDirectoryModel.Value.Trim());
        profile.Arguments = profile.Arguments.Trim();

        if (string.IsNullOrWhiteSpace(profile.DisplayName))
        {
            warning = "Display name is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(profile.ExecutablePath))
        {
            warning = "Executable path is required.";
            return false;
        }

        if (profile.WorkingDirectoryModel.IsEmpty)
        {
            profile.WorkingDirectoryModel = WorkingDirectoryModel.FromString(Path.GetDirectoryName(profile.ExecutablePath) ?? string.Empty);
        }

        warning = "";
        return true;
    }

    private void UpdateGtpEngineEditWarning()
    {
        if (string.IsNullOrWhiteSpace(_session.GtpEngineEditDraft.DisplayName))
        {
            _session.SetGtpEngineEditWarning("Display name is required.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_session.GtpEngineEditDraft.ExecutablePath))
        {
            _session.SetGtpEngineEditWarning("Executable path is required.");
            return;
        }

        _session.SetGtpEngineEditWarning("");
    }

    private static string GetInitialGtpEngineDirectory(GtpEngineProfile profile)
    {
        // 実行ファイルの親ディレクトリー
        if (!string.IsNullOrWhiteSpace(profile.ExecutablePath))
        {
            var directory = Path.GetDirectoryName(profile.ExecutablePath);
            if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
            {
                return directory;
            }
        }

        // 作業ディレクトリー
        if (!profile.WorkingDirectoryModel.IsEmpty && Directory.Exists(profile.WorkingDirectoryModel.Value))
        {
            return profile.WorkingDirectoryModel.Value;
        }

        return AppContext.BaseDirectory;
    }

    private bool IsNewGtpEngineKeyPress(KeyboardState keyboard, Keys key) =>
        keyboard.IsKeyDown(key) && _previousGtpEngineKeyboard.IsKeyUp(key);
}
