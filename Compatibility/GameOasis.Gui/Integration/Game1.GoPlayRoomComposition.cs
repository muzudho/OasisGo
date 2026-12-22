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
    static partial void AddBundledLobbyContent(List<LobbyHomeItem> items, List<LobbyHomeHint> hints,
        List<LobbyCasualAppPresentation> pages)
    {
        items.AddRange(GoLobbyCatalog.HomeItems);
        hints.AddRange(GoLobbyCatalog.Hints);
        pages.AddRange(GoLobbyCatalog.Pages);
    }

    static partial void DrawBundledLobbyIcon(KfwStationeryDrawingTools draw, string? id, Rectangle bounds, Color color, ref bool drawn)
    {
        if (!drawn) drawn = GoLobbyIcons.TryDraw(draw, id, bounds, color);
    }

    static partial void AddBundledPlaySpaces(List<GameOasisPlaySpaceRegistration> registrations) =>
        registrations.AddRange(GoGuiPlaySpaces.Create());

    partial void InitializeBundledSession()
    {
        _session = new GoAppSession(_modalWindows);
        _bundledPlayRoom = new BundledPlayRoomCallbacks
        {
            IsOpen = () => IsBundledPlayRoomOpen,
            BackgroundMousePosition = GetBundledBackgroundMousePosition,
            TryUpdateTournamentSelector = TryUpdateBundledTournamentSelector,
            TryDrawTournamentSelector = TryDrawBundledTournamentSelector,
            TryClickTournamentSelector = TryClickBundledTournamentSelector,
            TryInputTournamentCharacter = TryInputBundledTournamentRuleCharacter,
            HideBreadcrumb = HideBreadcrumbForBundledPlayRoom,
            TryHandleReviewMouse = TryHandleBundledReviewMouse,
            TryHandleInputPopupClick = TryHandleBundledInputPopupClick,
            TryHandleLobbyEditorClick = TryHandleBundledLobbyEditorClick,
            TryHandleModalClick = TryHandlePlayRoomModalClick,
            TryHandleHomeAction = TryHandleBundledHomeAction,
            TryHandleLobbyPage = TryHandleBundledLobbyPage,
            TournamentScreenState = GetBundledTournamentRulesScreenState,
            ScreenState = GetBundledPlayRoomScreenState,
            UpdateFrame = UpdateBundledPlayRoomFrame,
            OpenEngineRegistration = OpenBundledEngineRegistration,
            OpenEntryRegistration = OpenBundledEntryRegistration,
            LoadEngineCatalog = LoadGoLobbyEngineCatalog,
            LoadStoredEngineCatalog = LoadStoredGoEngineCatalog,
            ReadConnectionNames = LoadGoConnectionNames,
            ReadLegacyIdentity = ReadLegacyGoEngineIdentity,
        };
    }

    partial void InitializeBundledPlayRoom() =>
        (_tournamentRulesSetting, _playingScene, _playRoomInstaller) = CreateBundledPlayRoom();

    partial void OnBundledCompositionReady()
    {
        AttachBundledPlayRoomBridges();
        if (_pendingLocalMatchRequest is { } request)
            HandlePlayRoomLaunchResult(_playRoomInstaller.Launch(request), "LOCAL MATCH");
    }

    partial void OnBundledCompositionFailed()
    {
        if (_pendingLocalMatchRequest is null) return;
        _pendingLocalMatchRequest = null;
        ShowMessage("Game Oasis could not be initialized. The queued local match was not started.", "LOCAL MATCH");
    }

    partial void OnBundledScreenChanged() => _boardLensBannerStartedAt = double.NegativeInfinity;

    private bool IsBundledPlayRoomOpen => _session.UseKind is not null;

    partial void InitializeBundledPresentation(LobbyPresentationServices lobby)
    {
        _goPresentationServices = GoPresentationFactory.Create(lobby, GraphicsDevice, Content, _textRasterizer, () => CgosUi);
        var presentation = _goPresentationServices.Presentation;
        _playSpaceBoardPresentations.Add(new(GameOasisOfficialNames.Go), presentation);
        _playSpaceBoardPresentations.Add(new(GameOasisOfficialNames.Ponnuki), presentation);
    }

    private Point GetBundledBackgroundMousePosition(Point mouse) =>
        _activeGtpEngineIntegerOption is not null || _activeGtpEngineStringOption is not null
            ? new Point(-1, -1)
            : mouse;

    private bool TryUpdateBundledTournamentSelector(KeyboardState keyboard, GameTime gameTime, bool acceptsInput)
    {
        if (_tournamentRuleSelector is null && _session.IsTournamentRulesSelectionDialogOpen)
        {
            _session.CancelTournamentRulesSelectionDialog();
            OpenGoTournamentRuleSelector();
        }
        if (_tournamentRuleSelector is not { } selector) return false;

        selector.UpdateKeyboard(keyboard, gameTime, _clipboardService, acceptsInput);
        if (acceptsInput) UpdateScreenshotKeyboardInput(keyboard);
        UpdateMouseInput();
        _previousKeyboard = keyboard;
        return true;
    }

    private bool TryDrawBundledTournamentSelector(Point mouse)
    {
        if (_tournamentRuleSelector is not { } selector || _goPresentationServices is null) return false;
        selector.Draw(_goPresentationServices.Stationery, mouse, _goPresentationServices.Stationery.DrawBackground);
        return true;
    }

    private bool TryClickBundledTournamentSelector(Point point, MouseState mouse)
    {
        if (_tournamentRuleSelector is not { } selector) return false;
        if (_previousMouse.LeftButton == ButtonState.Released && mouse.LeftButton == ButtonState.Pressed)
            selector.Click(point, _goPresentationServices!.Stationery);
        return true;
    }

    private bool TryInputBundledTournamentRuleCharacter(char character)
    {
        if (_tournamentRuleSelector is not { } selector) return false;
        selector.InputCharacter(character);
        return true;
    }

    partial void DrawBundledLobbyProviderSelection(Point mousePoint) =>
        _goPresentationServices?.Presentation.DrawLobbyProviderSelection(_session, mousePoint, _appProviderTabIndex, false);

    partial void DrawBundledLobbyEditorOverlays(Point mousePoint) =>
        _goPresentationServices?.Presentation.DrawLobbyEditorOverlays(_session, mousePoint);

    private readonly KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.TitleBackground.TitleGoEquipment _titleGoEquipment = new();

    partial void DrawBundledLobbyDecoration(ScreenCanvas canvas)
    {
        if (_lobbyInput.CurrentPage is GoLobbyPages.CaptureGame or GoLobbyPages.Tsumego or GoLobbyPages.NextMove)
            _titleGoEquipment.Draw(
                new(canvas.DrawEllipseWire, canvas.DrawCircumscribedCircleArc));
    }

    private bool HideBreadcrumbForBundledPlayRoom(Point mouse) =>
        _session.CurrentMode.Kind is GoAppModeKind.Reviewing or GoAppModeKind.GameOver &&
        PopupTrendChartRenderer.IsBottomNavigationControlsNearby(mouse);

    partial void MarkBundledPlayRoomFrameDrawn() => _playingScene.MarkFrameDrawn();

    partial void DisposeBundledPlayRoom()
    {
        _playingScene.Dispose();
        _goPresentationServices?.Dispose();
        _goPresentationServices = null;
    }

    private void AttachBundledPlayRoomBridges()
    {
        _playingScene.AttachGameOasisPlayerBridge(_gameOasisComposition!.PlayerParticipationBridge);
        _playingScene.AttachGameOasisPlayerBridge(_gameOasisComposition.SecondaryPlayerParticipationBridge);
        _playingScene.AttachGameOasisLocalMatchLifecycle(_gameOasisComposition.LocalMatchLifecycle);
    }

    private bool TryHandleBundledLobbyEditorClick(Point point)
    {
        if (_session.IsGtpEngineEditPanelOpen)
        {
            TryHandleGtpEngineEditPanelClick(point);
            return true;
        }
        if (_session.IsGtpEngineSelectionDialogOpen)
        {
            TryHandleGtpEngineSelectionDialogClick(point);
            return true;
        }
        return false;
    }

    private void OpenBundledEngineRegistration() => _session.OpenGtpEngineManagementDialog();

    private void OpenBundledEntryRegistration() => _session.OpenEntryProfileManagementDialog();

    partial void ReturnBundledPlayRoomToLobby() => _session.ReturnToLobbyKeepingConnections();

    private string? GetBundledTournamentRulesScreenState() =>
        _tournamentRuleSelector is { } selector
            ? selector.Session.IsEditing ? "TournamentRules/Properties" : "TournamentRules/Select"
            : null;

    private string? GetBundledPlayRoomScreenState() =>
        _session.UseKind switch
        {
            GoAppUseKind.LocalPlay => _playingScene.IsInitialPositionConciergeVisible
                ? "Formal/LocalMatch/InitialPositionConcierge"
                : $"Formal/LocalMatch/{_session.CurrentMode.Kind}",
            GoAppUseKind.LocalApps => $"Casual/Ponnuki/{_session.CurrentMode.Kind}",
            GoAppUseKind.CgosClient => $"Formal/OnlineMatch.Cgos/{_session.CgosConnectionFlowKind}/{_session.CurrentMode.Kind}",
            _ => null
        };

    partial void CompleteBundledPlayRoomOperations()
    {
        CompleteGtpEngineSelectionLoading();
        CompleteCgosEngineProtocolCheck();
        CompleteRestoredAppProviderCheck();
        CompleteAppProviderSettingsEvaluation();
    }

    partial void SynchronizeBundledPlayRoomKeyboard(KeyboardState keyboard)
    {
        _previousGtpEngineIntegerKeyboard = keyboard;
        _previousGtpEngineKeyboard = keyboard;
        _previousHumanPlayerNameKeyboard = keyboard;
        _previousLocalMatchHandleKeyboard = keyboard;
        _previousCgosConnectionKeyboard = keyboard;
        _previousCgosCredentialKeyboard = keyboard;
        _previousPlayerEditKeyboard = keyboard;
        _previousClientIdentityProfileEditKeyboard = keyboard;
        _tournamentRulesSetting.SynchronizeKeyboardState(keyboard);
    }

    private bool TryHandleBundledHomeAction(string action)
    {
        switch (action)
        {
            case GoLobbyActions.OpenLocalMatch:
                GuiOperationLog.User("Pressed Local Match button", "Navigate from title to local-match setup");
                _session.SelectUseKind(GoAppUseKind.LocalPlay);
                return true;
            case GoLobbyActions.OpenOnlineMatch:
                OpenBuiltInOnlineMatch();
                return true;
            case GoLobbyActions.OpenReferenceGo:
                GuiOperationLog.User("Opened reference Go sample", "source=lobby portal");
                BeginGameOasisSession(new PlaySpaceTypeId(GameOasisOfficialNames.Go));
                return true;
            case GoLobbyActions.OpenCaptureGame:
                GuiOperationLog.User("Opened Casual Apps entry", $"page={_lobbyInput.CurrentPage}");
                if (_session.AppProviderCapabilityStatus == "NOT CHECKED") RecheckPonnukiProvider();
                return true;
            default:
                return false;
        }
    }

    private bool TryHandleBundledLobbyPage(Point point)
    {
        if (_lobbyInput.CurrentPage != GoLobbyPages.CaptureGame) return false;
        if (PonnukiProviderSelectionScreen.Default.IsProviderLinkHit(point))
        {
            OpenAppProviderGtpEngineSelectionDialog("ponnuki");
            return true;
        }
        if (_session.CanUseSelectedAppProvider && !_session.IsAppProviderCapabilityCheckRunning &&
            PonnukiProviderSelectionScreen.Default.RecheckButton.IsHit(point))
        {
            RecheckPonnukiProvider();
            return true;
        }
        if (_session.CanStartSelectedAppProvider && PonnukiProviderSelectionScreen.Default.StartButton.IsHit(point))
        {
            _session.SelectUseKind(GoAppUseKind.LocalApps);
            GuiOperationLog.User("Entered Local Apps intermission", "app=ponnuki");
            return true;
        }
        return false;
    }
    private readonly TextBoxController _humanPlayerNameTextBox = new(80);
    private KeyboardState _previousHumanPlayerNameKeyboard;
    private readonly TextBoxController _localMatchHandleTextBox = new(240);
    private KeyboardState _previousLocalMatchHandleKeyboard;
    private readonly TextBoxController _playerEditTextBox = new(240);
    private KeyboardState _previousPlayerEditKeyboard;
    private readonly TextBoxController _targetProfileEditTextBox = new(240);
    private KeyboardState _previousClientIdentityProfileEditKeyboard;
    private bool _receivedClientIdentityTextInput;
    private string? _pendingLobbySettingsEngineId;
    private PlayRoomLaunchRequest? _pendingLocalMatchRequest;
    private GoAppSession _session = null!;
    private IPlayRoomLauncher _playRoomInstaller = null!;
    private TournamentRulesSetting _tournamentRulesSetting = null!;
    private PlayingScene _playingScene = null!;
    private GoAppSession? _variationSession;
    private GoPresentationServices? _goPresentationServices;
    private readonly KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.ReviewUnsavedChangesConfirmation.ReviewUnsavedChangesConfirmation _reviewUnsavedChangesConfirmation = new();
    private KeyboardState _previousGtpEngineKeyboard;
    private readonly TextBoxController _gtpEngineEditTextBox = new(520);
    private readonly TextBoxController _gtpEngineIntegerOptionTextBox = new(11);
    private GtpEngineGuiOptionSpec? _activeGtpEngineIntegerOption;
    private GoStone? _activeLocalMatchRandomSeedStone;
    private PonnukiRandomSeedRole? _activePonnukiRandomSeedRole;
    private GoStone? _activeCgosRandomSeedStone;
    private KeyboardState _previousGtpEngineIntegerKeyboard;
    private readonly TextBoxController _gtpEngineStringOptionTextBox = new(GtpEngineGuiOptionSpec.MaximumTextLength);
    private GtpEngineGuiOptionSpec? _activeGtpEngineStringOption;
    private KeyboardState _previousGtpEngineStringKeyboard;
    private string? _reviewSgfFilePath;
    private KeyboardState _previousCgosConnectionKeyboard;
    private readonly TextBoxController _cgosConnectionEditTextBox = new(240);
    private KeyboardState _previousCgosCredentialKeyboard;
    private readonly TextBoxController _cgosCredentialTextBox = new(240);
    private readonly global::OasisGo.Connectors.Cgos.Application.CgosRecordSaver _cgosRecordSaver = new();
    private PonnukiProviderGameSession? _ponnukiProviderGameSession;
    private Task<GtpEngineAppCompatibility[]>? _gtpEngineSelectionLoadTask;
    private Task<PonnukiPositionProvider.GameSettingsEvaluation>? _appProviderSettingsEvaluationTask;

    private (TournamentRulesSetting Rules, PlayingScene Playing, IPlayRoomLauncher Launcher) CreateBundledPlayRoom()
    {
        var tournamentRules = TournamentRulesCatalog.LoadFromDefaultLocation();
        _session.SetTournamentRules(tournamentRules.Rules);
        InitializePlayRoomEngineProfiles(_lobbyViewState.Engines);
        _session.SetEntryProfiles(_lobbyViewState.Entries);
        _session.SetClientIdentityProfiles(_lobbyViewState.ClientIdentities);
        ApplicationSettings.Current.LastSelectedAppProviderEnginePaths.TryGetValue("ponnuki", out var lastPonnukiProviderPath);
        _session.RestoreAppProviderEngine(lastPonnukiProviderPath);
        InitializePlayRoomConnectionProfiles();
        RefreshBuiltInRecordStorage();
        PublishBuiltInRecordFolders();
        var tournamentRulesSetting = new TournamentRulesSetting(
            _session,
            tournamentRules,
            OpenTournamentRulesSelectionDialog,
            BeginDiscardTransition,
            _clipboardService,
            point => TournamentRulesPresenter.Default.IsSettingsFileHit(point),
            OpenTournamentRulesSettingsFile);
        var playingScene = new PlayingScene(
            _session,
            PlayPlaceStoneSound,
            () => SaveGoParticipationProfiles(_session.GtpEngineProfiles),
            OpenGtpLog);
        var playRoomInstaller = GoPlayRoomComposition.CreateInProcessLauncher(
            LaunchLocalMatchInProcess,
            LaunchBoardEditorInProcess,
            LaunchReviewInProcess);
        playRoomInstaller.Register(PlayRoomIds.Match, GameOasisOfficialNames.Ponnuki, LaunchPonnukiInProcess);
        return (tournamentRulesSetting, playingScene, playRoomInstaller);
    }

    partial void ResolveBundledStickyNoteScreen(ref StickyNoteScreenId? screen)
    {
        if (_session.IsGtpEngineSelectionDialogOpen)
            screen = StickyNoteScreenId.GtpEngineSelection;
        else if (_session.IsTournamentRulesSelectionDialogOpen)
            screen = StickyNoteScreenId.TournamentRulesSelection;
        else if (_session.IsQuickClientIdentitySelectionPanelOpen)
            screen = StickyNoteScreenId.QuickClientIdentitySelection;
        else if (_session.IsGtpEngineEditPanelOpen)
            screen = StickyNoteScreenId.GtpEngineEdit;
        else if (_session.IsClientIdentityProfileSelectionPanelOpen)
            screen = StickyNoteScreenId.ClientIdentitySelection;
        else if (_session.IsClientIdentityProfileEditPanelOpen)
            screen = StickyNoteScreenId.ClientIdentityEdit;
        else if (_session.IsPlayerEditPanelOpen)
            screen = StickyNoteScreenId.EntryProfileEdit;
        else if (_session.UseKind == GoAppUseKind.CgosClient &&
                 _session.CgosConnectionFlowKind == CgosConnectionFlowKind.ConnectionStart)
            screen = StickyNoteScreenId.CgosConnection;
        else if (_session.UseKind is not null)
            screen = StickyNoteScreenId.Unknown;
        else if (!_isApplicationSettingsOpen && _lobbyInput.CurrentPage == GoLobbyPages.CaptureGame)
            screen = StickyNoteScreenId.TitlePonnukiProviderSelection;
    }

    partial void ResolveBundledPriorityBreadcrumb(ref string? breadcrumb)
    {
        if (_tournamentRuleSelector is { } selector)
            breadcrumb = "LOBBY  >  TOURNAMENT RULES" + (selector.Session.IsEditing ? "  >  PROPERTIES" : "");
    }

    partial void ResolveBundledPlayRoomBreadcrumb(ref string? breadcrumb)
    {
        if (_session.UseKind is null)
        {
            breadcrumb = _lobbyInput.CurrentPage switch
            {
                GoLobbyPages.CaptureGame => "LOBBY  >  CASUAL APPS  >  PONNUKI",
                GoLobbyPages.Tsumego => "LOBBY  >  CASUAL APPS  >  TSUMEGO",
                GoLobbyPages.NextMove => "LOBBY  >  CASUAL APPS  >  NEXT MOVE",
                _ => null,
            };
            return;
        }

        breadcrumb = _session.UseKind switch
        {
            GoAppUseKind.LocalPlay => GetLocalPlayBreadcrumb(),
            GoAppUseKind.LocalApps => GetLocalAppsBreadcrumb(),
            GoAppUseKind.CgosClient => GetCgosBreadcrumb(),
            _ => "LOBBY",
        };

        if (_session.IsReviewChartPopupOpen)
            breadcrumb += "  >  POPUP TREND CHART";
        else if (_session.IsGtpEngineSelectionDialogOpen)
            breadcrumb += "  >  COMPUTER SELECT";
        else if (_session.IsGtpEngineEditPanelOpen)
            breadcrumb += "  >  COMPUTER EDIT";
        else if (_session.IsTournamentRulesSelectionDialogOpen)
            breadcrumb += "  >  TOURNAMENT RULE SELECT";
        else if (_session.IsTournamentRulesAddPanelOpen)
            breadcrumb += "  >  TOURNAMENT RULE EDIT";
        else if (_session.IsTournamentRulesDeleteConfirmationOpen)
            breadcrumb += "  >  TOURNAMENT RULE DELETE";
    }

    private void UpdateBundledPlayRoomFrame(KeyboardState keyboard, GameTime gameTime, bool acceptsInput)
    {
        if (acceptsInput && _activeGtpEngineIntegerOption is not null)
        {
            UpdateGtpEngineIntegerInputKeyboard(keyboard, gameTime);
            UpdateMouseInput();
            return;
        }

        if (acceptsInput && _activeGtpEngineStringOption is not null)
        {
            UpdateGtpEngineStringInputKeyboard(keyboard, gameTime);
            UpdateMouseInput();
            return;
        }

        if (acceptsInput && _isCommentEditorOpen)
        {
            UpdateCommentEditorKeyboard(keyboard, gameTime);
            UpdateMouseInput();
            return;
        }

        if (acceptsInput && _isReviewUnsavedChangesConfirmationOpen)
        {
            UpdateMouseInput();
            return;
        }

        if (_session.UseKind is null)
        {
            UpdateLobbyPagingKeyboard(keyboard, acceptsInput);
            UpdateAppProviderSelectionKeyboard(keyboard);
            UpdatePlayerEditTextBox(keyboard, gameTime);
            UpdateClientIdentityProfileEditTextBox(keyboard, gameTime);
            UpdateGtpEngineEditPanelByKeyboard(keyboard, gameTime);
        }

        if (_session.UseKind is not (GoAppUseKind.LocalPlay or GoAppUseKind.LocalApps))
        {
            UpdatePlayRoomKeyboard(keyboard, gameTime);

            UpdateMouseInput();
            return;
        }

        _playingScene.Update();
        UpdatePonnukiProviderGame();
        _session.AddCurrentTurnElapsedTime(gameTime.ElapsedGameTime);
        UpdateGlobalKeyboardInput(keyboard);
        UpdatePlayerEditTextBox(keyboard, gameTime);
        UpdateClientIdentityProfileEditTextBox(keyboard, gameTime);
        UpdateHumanPlayerNameTextBox(keyboard, gameTime);
        UpdateLocalMatchHandleTextBox(keyboard, gameTime);

        if (acceptsInput && _session.CurrentMode.Kind != GoAppModeKind.Playing)
        {
            UpdateGtpEngineEditPanelByKeyboard(keyboard, gameTime);
            _tournamentRulesSetting.UpdateByKeyboard(keyboard, gameTime);
        }
        UpdateMouseInput();
        TryAutoSaveCompletedLocalGame();
    }

    partial void DrawBundledPlayRoom(Point backgroundMousePosition)
    {
        if (_variationSession is not null)
        {
            if (_goPresentationServices is not null)
            {
                _goPresentationServices.Presentation.Draw(
                    _variationSession,
                    backgroundMousePosition,
                    CreateLiveBoardPreview());
            }
        }
        else if (!TryDrawCgosScreen(backgroundMousePosition))
        {
            if (_goPresentationServices is not null)
            {
                _goPresentationServices.Presentation.Draw(
                    _session,
                    backgroundMousePosition,
                    initialPositionConcierge: _playingScene.InitialPositionConciergeView);
            }
        }
    }

    partial void DrawBundledPlayRoomOverlays(Point backgroundMousePosition)
    {
        if (_goPresentationServices is not null && _activeGtpEngineIntegerOption is { } integerOption)
            HeadUpDisplayComponent.Default.PopupNumberUnderline.Draw(_goPresentationServices.Stationery,
                backgroundMousePosition,
                integerOption.Label,
                _gtpEngineIntegerOptionTextBox.Text,
                _gtpEngineIntegerOptionTextBox.CaretIndex,
                _gtpEngineIntegerOptionTextBox.SelectionStart,
                _gtpEngineIntegerOptionTextBox.SelectionLength,
                _gtpEngineIntegerInputMessage,
                new PopupNumberUnderlineOptions(
                    Caption: _activeLocalMatchRandomSeedStone is null && _activePonnukiRandomSeedRole is null && _activeCgosRandomSeedStone is null ? null : "RANDOM SEED INPUT",
                    ShowTitle: _activeLocalMatchRandomSeedStone is null && _activePonnukiRandomSeedRole is null && _activeCgosRandomSeedStone is null,
                    AllowEmpty: IsEditingRandomSeed,
                    ShowClearButton: IsEditingRandomSeed));

        // ［大会ルール設定　＞　コミ］
        if (_goPresentationServices is not null && _tournamentRulesSetting.IsMoveLimitInputOpen)
            HeadUpDisplayComponent.Default.PopupNumberUnderline.Draw(_goPresentationServices.Stationery,
                backgroundMousePosition,
                "MOVES",
                _tournamentRulesSetting.MoveLimitInputText,
                _tournamentRulesSetting.MoveLimitInputCaretIndex,
                _tournamentRulesSetting.MoveLimitInputSelectionStart,
                _tournamentRulesSetting.MoveLimitInputSelectionLength,
                _tournamentRulesSetting.MoveLimitInputMessage,
                new PopupNumberUnderlineOptions(true, Caption: "MOVES INPUT", ShowTitle: false,
                    SpinButtons:
                    [
                        new SpinButton(new Rectangle(700, 516, 82, 100), "100"),
                        new SpinButton(new Rectangle(812, 516, 82, 100), "10"),
                        new SpinButton(new Rectangle(924, 516, 82, 100), "1"),
                    ]));

        if (_goPresentationServices is not null && _tournamentRulesSetting.IsTimeInputOpen)
            HeadUpDisplayComponent.Default.PopupTimeUnderline.Draw(_goPresentationServices.Stationery,
                backgroundMousePosition,
                _tournamentRulesSetting.TimeInputTexts,
                _tournamentRulesSetting.TimeInputCaretIndices,
                _tournamentRulesSetting.ActiveTimeInputPart,
                _tournamentRulesSetting.TimeInputMessage);

        if (_goPresentationServices is not null && _tournamentRulesSetting.IsKomiInputOpen)
            HeadUpDisplayComponent.Default.PopupNumberUnderline.Draw(_goPresentationServices.Stationery,
                backgroundMousePosition,
                "KOMI",
                _tournamentRulesSetting.KomiInputText,
                _tournamentRulesSetting.KomiInputCaretIndex,
                _tournamentRulesSetting.KomiInputSelectionStart,
                _tournamentRulesSetting.KomiInputSelectionLength,
                _tournamentRulesSetting.KomiInputMessage,
                new PopupNumberUnderlineOptions(true, "0.5", "KOMI INPUT", ShowTitle: false,
                    SpinButtons: [new SpinButton(new Rectangle(700, 516, 82, 100), "0.5")]));

        if (_goPresentationServices is not null && _activeGtpEngineStringOption is { } stringOption)
            HeadUpDisplayComponent.Default.TextInputDialog.Draw(_goPresentationServices.Stationery,
                Mouse.GetState().Position,
                stringOption.Label,
                _gtpEngineStringOptionTextBox.Text,
                _gtpEngineStringOptionTextBox.CaretIndex,
                _gtpEngineStringOptionTextBox.SelectionStart,
                _gtpEngineStringOptionTextBox.SelectionLength,
                _gtpEngineStringInputMessage,
                showDefaultButton: true,
                composition: _gtpEngineStringComposition,
                compositionDiagnostics: _textCompositionDiagnostics,
                showCompositionDiagnostics: _textCompositionService.SupportsDiagnosticAdornment);

        if (_goPresentationServices is not null && _isCommentEditorOpen)
            TextAreaDialog.Default.Draw(_goPresentationServices.Stationery,
                Mouse.GetState().Position,
                _commentEditorMoveIndex == 0 ? "ROOT COMMENT (INITIAL POSITION)" : $"MOVE {_commentEditorMoveIndex} COMMENT",
                _commentTextArea.Text,
                _commentTextArea.CaretIndex,
                _commentTextArea.SelectionStart,
                _commentTextArea.SelectionLength,
                "COMMENT IS SAVED AS STANDARD SGF C[] TEXT.",
                _commentTextArea.Text != _commentEditorInitialText,
                _commentEditorComposition,
                _textCompositionDiagnostics,
                _textCompositionService.SupportsDiagnosticAdornment,
                saveInstruction: "ENTER: NEW LINE   CTRL+ENTER: SAVE SGF");

        if (_goPresentationServices is not null && _isReviewUnsavedChangesConfirmationOpen)
            _reviewUnsavedChangesConfirmation.Draw(_goPresentationServices.Stationery, Mouse.GetState().Position);
    }

}
