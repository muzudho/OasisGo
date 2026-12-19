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

    private void StartPonnukiApp() => HandlePlayRoomLaunchResult(
        _playRoomInstaller.Launch(PlayRoomLaunchRequestFactory.CreatePonnukiMatch(_session)),
        "PONNUKI APP");

    private PlayRoomLaunchResult LaunchPonnukiInProcess(PlayRoomLaunchRequest request)
    {
        _session.ClearLocalAppsError();
        try
        {
            var seeds = _session.ApplyPonnukiRandomSeedsAtStart();
            _lobbyGuiController.SaveGtpEngines(_session.GtpEngineProfiles);
            var provider = _session.GetPonnukiProviderProfileForStart(seeds.Provider);
            StopPonnukiProviderGame();
            _ponnukiProviderGameSession = new PonnukiProviderGameSession(provider);
            var record = _ponnukiProviderGameSession.StartAsync().GetAwaiter().GetResult();
            record.RootComment = $"PONNUKI RANDOM SEEDS\nProvider: {seeds.Provider}\nBlack Player: {_session.GetPonnukiPlayerSeedLabel(GoStone.Black)} / {seeds.Player1}\nWhite Player: {_session.GetPonnukiPlayerSeedLabel(GoStone.White)} / {seeds.Player2}";
            if (!_session.LoadGameRecordAsInitialPosition(record, out var warning))
                throw new InvalidOperationException(warning);
            _ponnukiProviderObservedMoveCount = 0;

            GuiOperationLog.User(
                "Started Local App",
                $"app=ponnuki; provider={provider.DisplayName}; board={record.BoardSize}; setupStones={record.SetupStones.Count}; seed={_ponnukiProviderGameSession.Seed}");
            _playingScene.StartPlaying();
            return PlayRoomLaunchResult.Started(request.RequestId);
        }
        catch (Exception ex)
        {
            StopPonnukiProviderGame();
            _session.SetLocalAppsError(ex.Message);
            ApplicationErrorLog.Write("PONNUKI APP", "Could not create the initial position with the App Provider engine.", ex);
            GuiOperationLog.App("Could not start Local App", $"app=ponnuki; error={ex.Message}");
            return PlayRoomLaunchResult.Failed(request.RequestId, "ponnuki-start-failed", ex.Message);
        }
    }

    private void UpdatePonnukiProviderGame()
    {
        if (_ponnukiProviderGameSession is null || _session.UseKind != GoAppUseKind.LocalApps)
            return;

        try
        {
            while (_ponnukiProviderObservedMoveCount < _session.CurrentGameRecord.Moves.Count)
            {
                var move = _session.CurrentGameRecord.Moves[_ponnukiProviderObservedMoveCount];
                var vertex = move.Point is { } point
                    ? GtpCoordinate.FormatVertex(point, _session.BoardSize)
                    : "pass";
                var result = _ponnukiProviderGameSession.ListenMoveAsync(vertex).GetAwaiter().GetResult();
                _ponnukiProviderObservedMoveCount++;
                if (!result.Accepted)
                    throw new InvalidOperationException("The App Provider rejected the move notification.");

                if (result.GameOver)
                {
                    _session.CompleteLocalApp(result.WinnerStone, result.Reason);
                    StopPonnukiProviderGame();
                    return;
                }
            }

            if (_session.CurrentMode.Kind != GoAppModeKind.Playing)
                StopPonnukiProviderGame();
        }
        catch (Exception ex)
        {
            _session.SetLocalAppsError(ex.Message);
            ApplicationErrorLog.Write("PONNUKI APP", "Could not notify the App Provider of a move.", ex);
            StopPonnukiProviderGame();
        }
    }

    private void StopPonnukiProviderGame()
    {
        var providerSession = _ponnukiProviderGameSession;
        _ponnukiProviderGameSession = null;
        if (providerSession is null) return;

        try
        {
            providerSession.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            ApplicationErrorLog.Write("PONNUKI APP", "Could not stop the App Provider engine.", ex);
        }
    }

    private void RecheckPonnukiProvider()
    {
        try
        {
            var provider = _session.SelectedAppProviderEngine;
            var result = PonnukiPositionProvider.CheckCapabilityAsync(provider).GetAwaiter().GetResult();
            _session.SetAppProviderCapability(result.IsSupported, result.Message);
            GuiOperationLog.User(
                "Rechecked App Provider",
                $"app=ponnuki; engine={provider.DisplayName}; supported={result.IsSupported}");
        }
        catch (Exception ex)
        {
            _session.SetAppProviderCapability(false, $"CHECK FAILED: {ex.Message}");
            ApplicationErrorLog.Write("APP PROVIDER CHECK", "Could not check the Ponnuki App Provider capability.", ex);
        }
    }

    private void UpdateAppProviderSelectionKeyboard(KeyboardState keyboard)
    {
        if (!IsActive || !_inputArmed || _lobbyInput.CurrentPage != LobbyPage.CaptureGame ||
            _session.IsGtpEngineSelectionDialogOpen || _session.IsGtpEngineEditPanelOpen)
        {
            return;
        }

        var enabled = new[]
        {
            _appProviderSelectionLoadTask is null,
            _session.CanUseSelectedAppProvider && !_session.IsAppProviderCapabilityCheckRunning,
            _session.CanStartSelectedAppProvider,
            true,
        };
        if (!enabled[_appProviderTabIndex])
        {
            _appProviderTabIndex = Array.FindIndex(enabled, value => value);
        }

        if (keyboard.IsKeyDown(Keys.Tab) && _previousKeyboard.IsKeyUp(Keys.Tab))
        {
            var step = IsShiftDown(keyboard) ? -1 : 1;
            do
            {
                _appProviderTabIndex = (_appProviderTabIndex + step + enabled.Length) % enabled.Length;
            }
            while (!enabled[_appProviderTabIndex]);

            _previousKeyboard = keyboard;
            return;
        }

        var activate = (keyboard.IsKeyDown(Keys.Enter) && _previousKeyboard.IsKeyUp(Keys.Enter)) ||
            (keyboard.IsKeyDown(Keys.Space) && _previousKeyboard.IsKeyUp(Keys.Space));
        if (!activate)
        {
            return;
        }

        switch (_appProviderTabIndex)
        {
            case 0:
                OpenAppProviderGtpEngineSelectionDialog("ponnuki");
                break;
            case 1:
                RecheckPonnukiProvider();
                break;
            case 2:
                _session.SelectUseKind(GoAppUseKind.LocalApps);
                GuiOperationLog.User("Entered Local Apps intermission", "app=ponnuki; input=keyboard");
                break;
            case 3:
                _lobbyInput.OpenHome();
                GuiOperationLog.User("Pressed title menu Back button", "page=Home; input=keyboard");
                break;
        }

        _previousKeyboard = keyboard;
    }

    private void OpenAppProviderGtpEngineSelectionDialog(string appId)
    {
        RefreshGtpEngineAppCompatibilities(appId, "provider");
        _session.OpenAppProviderGtpEngineSelectionDialog(appId);
    }

    private void BeginOpenAppProviderGtpEngineSelectionDialog(string appId)
    {
        if (_appProviderSelectionLoadTask is not null) return;
        _appProviderSelectionLoadAppId = appId;
        var checks = _session.GtpEngineProfiles
            .Select(profile => GtpEngineAppCompatibilityProbe.CheckAsync(profile, appId, "provider"))
            .ToArray();
        _appProviderSelectionLoadTask = Task.WhenAll(checks);
        GuiOperationLog.User("Loading App Provider engines", $"app={appId}; engines={checks.Length}");
    }

    private void CompleteAppProviderSelectionLoading()
    {
        var task = _appProviderSelectionLoadTask;
        if (task is null || !task.IsCompleted) return;
        _appProviderSelectionLoadTask = null;
        try
        {
            _session.SetGtpEngineAppCompatibilities(task.GetAwaiter().GetResult());
            if (_session.UseKind is null && _lobbyInput.CurrentPage == LobbyPage.CaptureGame)
                _session.OpenAppProviderGtpEngineSelectionDialog(_appProviderSelectionLoadAppId);
        }
        catch (Exception ex)
        {
            ApplicationErrorLog.Write("APP PROVIDER SELECTION", "Could not inspect App Provider engines.", ex);
            ShowMessage(ex.Message, "App Provider engines");
        }
    }

    private void CompleteRestoredAppProviderCheck()
    {
        var task = _restoredAppProviderCheckTask;
        if (task is null || !task.IsCompleted) return;
        _restoredAppProviderCheckTask = null;
        try
        {
            var result = task.GetAwaiter().GetResult();
            if (!_session.HasSelectedAppProviderEngine ||
                !string.Equals(_session.SelectedAppProviderEngine.ExecutablePath, _restoredAppProviderCheckPath, StringComparison.OrdinalIgnoreCase))
                return;
            _session.SetAppProviderCapability(result.IsSupported, result.Message);
            GuiOperationLog.App(
                "Automatically checked restored App Provider",
                $"app=ponnuki; engine={_session.SelectedAppProviderEngine.DisplayName}; supported={result.IsSupported}");
        }
        catch (Exception ex)
        {
            if (_session.HasSelectedAppProviderEngine &&
                string.Equals(_session.SelectedAppProviderEngine.ExecutablePath, _restoredAppProviderCheckPath, StringComparison.OrdinalIgnoreCase))
                _session.SetAppProviderCapability(false, $"CHECK FAILED: {ex.Message}");
            ApplicationErrorLog.Write("APP PROVIDER CHECK", "Could not automatically check the restored Ponnuki Provider.", ex);
        }
    }

    private void TryHandleAppProviderGameSettingsClick(Point point)
    {
        if (_session.IsGtpEngineRandomMoveSelectionDialogOpen)
        {
            if (GtpEngineRenderer.GetGtpEngineRandomMoveSelectionDialogPagerStep(point) is { } comboPageStep)
                _session.MoveGtpEngineRandomMoveSelectionPage(comboPageStep);
            else if (GtpEngineRenderer.GetGtpEngineRandomMoveSelectionDialogCancelButtonHit(point))
                _session.CancelGtpEngineRandomMoveSelectionDialog();
            else if (GtpEngineRenderer.GetGtpEngineRandomMoveSelectionDialogSelectButtonHit(point))
            {
                _session.CommitGtpEngineRandomMoveSelectionDialog();
                QueueAppProviderSettingsEvaluation();
            }
            else if (GtpEngineRenderer.GetGtpEngineRandomMoveSelectionDialogItemHit(point, _session) is { } itemIndex)
                _session.SelectGtpEngineRandomMoveItem(itemIndex);
            return;
        }

        if (GtpEngineRenderer.GetGtpEngineGuiOptionsDialogPagerStep(point) is { } pageStep)
        {
            _session.MoveGtpEngineGuiOptionsPage(pageStep);
            return;
        }

        if (GtpEngineRenderer.GetGtpEngineGuiOptionsDialogCancelButtonHit(point) && _session.IsGtpEngineGuiOptionsDialogDirty)
        {
            _appProviderSettingsEvaluationGeneration++;
            _session.CancelAppProviderGameSettingsDialog();
            BeginDiscardTransition();
            GuiOperationLog.User("Cancelled App Provider game settings", "app=ponnuki; role=provider");
            return;
        }

        if (GtpEngineRenderer.GetGtpEngineGuiOptionsDialogOkButtonHit(point))
        {
            if (_session.IsGtpEngineGuiOptionsDialogDirty)
            {
                var profiles = _session.CommitAppProviderGameSettingsDialog();
                _lobbyGuiController.SaveGtpEngines(profiles);
                GuiOperationLog.User("Saved App Provider game settings", "app=ponnuki; role=provider");
            }
            else _session.CancelAppProviderGameSettingsDialog();
            return;
        }

        if (GtpEngineRenderer.GetGtpEngineGuiOptionControlHit(point, _session) is not { } optionHit)
            return;

        var option = _session.ActiveGtpEngineGuiOptionSpecs[optionHit.Index];
        if (optionHit.Action == 3)
        {
            _session.SetGtpEngineGuiOptionDraft(option, option.DefaultValue);
            QueueAppProviderSettingsEvaluation();
            return;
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
                return;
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
        QueueAppProviderSettingsEvaluation();
    }

    private void OpenAppProviderGameSettings()
    {
        try
        {
            var specs = PonnukiPositionProvider.GetGameSettingSpecsAsync(_session.SelectedAppProviderEngine)
                .GetAwaiter().GetResult();
            _session.OpenAppProviderGameSettingsDialog(specs);
            QueueAppProviderSettingsEvaluation();
            GuiOperationLog.User("Opened App Provider game settings", $"app=ponnuki; role=provider; options={specs.Count}");
        }
        catch (Exception ex)
        {
            ApplicationErrorLog.Write("APP PROVIDER SETTINGS", "Could not load the Ponnuki Provider option schema.", ex);
            ShowMessage(ex.Message, "Ponnuki game settings");
        }
    }

    private void QueueAppProviderSettingsEvaluation()
    {
        if (!_session.IsAppProviderGameSettingsDialogOpen || !_session.CanUseSelectedAppProvider) return;
        _appProviderSettingsEvaluationGeneration++;
        if (_appProviderSettingsEvaluationTask is not null) return;

        _appProviderSettingsEvaluationTaskGeneration = _appProviderSettingsEvaluationGeneration;
        _appProviderSettingsEvaluationPath = _session.SelectedAppProviderEngine.ExecutablePath;
        var draft = new Dictionary<string, string>(_session.GtpEngineGuiOptionsDialogDraft, StringComparer.Ordinal);
        _appProviderSettingsEvaluationTask = PonnukiPositionProvider.EvaluateGameSettingsAsync(
            _session.SelectedAppProviderEngine,
            draft);
    }

    private void CompleteAppProviderSettingsEvaluation()
    {
        if (_appProviderSettingsEvaluationTask is not { IsCompleted: true } task) return;
        var completedGeneration = _appProviderSettingsEvaluationTaskGeneration;
        var completedPath = _appProviderSettingsEvaluationPath;
        _appProviderSettingsEvaluationTask = null;
        try
        {
            var evaluation = task.GetAwaiter().GetResult();
            if (_session.IsAppProviderGameSettingsDialogOpen &&
                completedGeneration == _appProviderSettingsEvaluationGeneration &&
                completedPath.Equals(_session.SelectedAppProviderEngine.ExecutablePath, StringComparison.OrdinalIgnoreCase))
            {
                _session.ApplyAppProviderGameSettingsEvaluation(evaluation.Specs, evaluation.Values);
                if (evaluation.Adjustments.Count > 0)
                    GuiOperationLog.User("App Provider adjusted tentative game settings", string.Join("; ", evaluation.Adjustments.Select(value => $"{value.Id}: {value.From.GetRawText()} -> {value.To.GetRawText()} ({value.Reason})")));
            }
        }
        catch (Exception ex)
        {
            ApplicationErrorLog.Write("APP PROVIDER SETTINGS", "Could not evaluate tentative Ponnuki Provider options.", ex);
        }

        if (_session.IsAppProviderGameSettingsDialogOpen && completedGeneration != _appProviderSettingsEvaluationGeneration)
            QueueAppProviderSettingsEvaluation();
    }

    private void EditPonnukiRandomSeed(PonnukiRandomSeedRole role)
    {
        var option = GtpEngineGuiOptions.Specs.First(spec => spec.Id == GtpEngineGuiOptions.RandomSeedId);
        _activeLocalMatchRandomSeedStone = null;
        _activePonnukiRandomSeedRole = role;
        _activeCgosRandomSeedStone = null;
        _activeGtpEngineIntegerOption = option;
        _session.ActivateModalWindow(ActiveWindowId.IntegerInput);
        _gtpEngineIntegerOptionTextBox.Begin(_session.GetPonnukiRandomSeedText(role));
        _previousGtpEngineIntegerKeyboard = Keyboard.GetState();
        _gtpEngineIntegerInputMessage = $"EMPTY: AUTO   RANGE  {option.Min ?? int.MinValue} .. {option.Max ?? int.MaxValue}";
    }

    private string GetLocalAppsBreadcrumb() => _session.CurrentMode.Kind switch
    {
        GoAppModeKind.Resting => "LOBBY  >  LOCAL APPS",
        GoAppModeKind.Playing => "PLAY ROOM  >  LOCAL APPS  >  PLAY",
        GoAppModeKind.GameOver => "PLAY ROOM  >  LOCAL APPS  >  RESULT",
        GoAppModeKind.BoardEditing => "PLAY ROOM  >  LOCAL APPS  >  EDIT BOARD",
        GoAppModeKind.VariationEditing => "PLAY ROOM  >  LOCAL APPS  >  EDIT BOARD",
        GoAppModeKind.Reviewing => "PLAY ROOM  >  LOCAL APPS  >  REVIEW",
        _ => "LOBBY  >  LOCAL APPS",
    };

}
