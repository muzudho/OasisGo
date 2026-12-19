namespace KifuwarabeGo2026.GameOasis.Gui.Presentation;

using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.ConnectionTarget;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.Board;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.EditTournamentRule;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.GtpEngine;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.LocalMatch.Intermission;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.GameOasis;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.MoveTrendChart;
using OasisGo.Connectors.Cgos.Gui;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.OnlineMatch.Cgos.Watch;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.PopupTrendChart;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.PonnukiProviderSelection;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.Title;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.EditEntryProfile;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.EntryProfiles;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.HeadUpDisplay;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.LiveBoardPreview;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.RightSidePanel;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.PlayersComponent;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.SelectEntry;
using StationeryUI.MonoGame;
using KifuwarabeGo2026.LobbyGui.Application;
using Microsoft.Xna.Framework;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.Reference.PlayRoomGui.Common;

/// <summary>各画面 Renderer の所有と、盤面・レビュー画面の描画順序を担当します。</summary>
public sealed class GoPresentationRenderer : System.IDisposable
{
    private readonly KfwStationeryDrawingTools _drawingContext;
    private readonly BoardRenderer _boardRenderer;
    private readonly MoveTrendChartRenderer _moveTrendChartRenderer;
    private readonly PopupTrendChartRenderer _popupTrendChartRenderer;
    private readonly SgfAutoSaveCheckBox _cgosSgfAutoSaveCheckBox = new();
    private readonly GtpEngineRenderer _gtpEngineRenderer;
    private readonly System.Func<ICgosGuiPresentation?> _cgosPresentation;
    private readonly CgosSharedUi _cgosSharedUi;
    private readonly TitleScreenRenderer _titleScreenRenderer;
    private readonly PonnukiProviderSelectionRendererAdapter _ponnukiProviderSelectionRenderer = new();

    public GoPresentationRenderer(KfwStationeryDrawingTools drawingContext, BoardRenderer boardRenderer,
        MoveTrendChartRenderer moveTrendChartRenderer, PopupTrendChartRenderer popupTrendChartRenderer,
        GtpEngineRenderer gtpEngineRenderer,
        System.Func<ICgosGuiPresentation?> cgosPresentation, CgosSharedUi cgosSharedUi, TitleScreenRenderer titleScreenRenderer)
    {
        _drawingContext = drawingContext;
        _boardRenderer = boardRenderer;
        _moveTrendChartRenderer = moveTrendChartRenderer;
        _popupTrendChartRenderer = popupTrendChartRenderer;
        _gtpEngineRenderer = gtpEngineRenderer;
        _cgosPresentation = cgosPresentation;
        _cgosSharedUi = cgosSharedUi;
        _titleScreenRenderer = titleScreenRenderer;
    }

    public void DrawTitle(GoAppSession session, Point mousePosition, LobbyScreenPresentation lobby,
        int appProviderTabIndex, bool isAppProviderLoading)
    {
        var mousePoint = _drawingContext.ToVirtualPoint(mousePosition);
        _drawingContext.Begin();
        _drawingContext.DrawBackground();
        _titleScreenRenderer.Draw(_drawingContext, mousePoint, lobby,
            () => _ponnukiProviderSelectionRenderer.Draw(
                _drawingContext, session, mousePoint, appProviderTabIndex, isAppProviderLoading));
        SelectEntryPresenter.Default.Draw(_drawingContext, session, mousePoint);
        EditEntryProfile.Default.Draw(
            _drawingContext, session, mousePoint, HeadUpDisplayComponent.Default.StickyNoteScreen);
        EntryProfilesPresenter.Default.DrawPanels(_drawingContext, session, mousePoint);
        _gtpEngineRenderer.Draw(_drawingContext, session, mousePoint);
        _drawingContext.End();
    }

    public void DrawCgosWatch(ICgosGuiPresentation module, GoAppSession session, CgosGameObservation observation, Point mousePoint)
    {
        var drawing = new CgosWatchDrawing(
            session.IsReviewChartPopupOpen,
            session.IsSgfAutoSaveAvailable,
            !session.IsReviewChartPopupOpen && !observation.IsFinished && session.SelectedCgosBlackEntryProfile?.Kind == EntryProfileKind.Human
                ? session.GetCgosCredential(GoStone.Black, CgosPlayerCredentialField.LoginName) : null,
            RightSidePanelLayout.PrimaryValueX,
            state => DrawCgosBoard(session, state),
            DrawCgosPlayers,
            (state, mouse) => _moveTrendChartRenderer.DrawCgos(_drawingContext, session, state, mouse),
            (state, mouse) => _popupTrendChartRenderer.DrawCgos(_drawingContext, session, state, mouse),
            (state, mouse) => _popupTrendChartRenderer.DrawReplayNavigationControls(
                _drawingContext, state.DisplayMoveIndex, state.MoveCount, mouse,
                showBackToLive: !state.IsFinished, backToLiveLabel: "BACK TO LIVE"),
            mouse => _popupTrendChartRenderer.DrawReplayEditIconButton(_drawingContext, mouse),
            (bounds, mouse) => _cgosSgfAutoSaveCheckBox.Draw(bounds, session, mouse, _drawingContext));
        module.DrawWatch(_drawingContext, drawing, observation, mousePoint);
    }

    private void DrawCgosBoard(GoAppSession session, CgosGameObservation observation)
    {
        var surface = _boardRenderer.DrawBoardSurface(_drawingContext, observation.BoardSize);
        var viewState = CgosPlayRoomViewStateAdapter.Create(observation);
        var presentation = GoBoardPresenter.Create(
            viewState,
            BoardRenderer.CreateBoardGeometry(observation.BoardSize));
        _boardRenderer.DrawBoardRenAnalysis(
            session.RenParseDisplayMode,
            observation.BoardSize,
            observation.GetStone,
            observation.ParseRens,
            () => _boardRenderer.DrawStones(presentation),
            surface.Start,
            surface.Cell);
        if (!session.IsRenParseDisplayEnabled)
            _boardRenderer.DrawLastMoveMarker(presentation.LastMoveMarker);
        if (!observation.IsReplayMode)
            _boardRenderer.DrawKoMarker(presentation);

        _boardRenderer.DrawBoardFrameHighlights(surface.Outer);
    }

    private void DrawCgosPlayers(CgosGameObservation observation, int x, int y, int width)
    {
        PlayersComponent.Default.DrawBothPlayers(_drawingContext,
            x,
            y,
            width,
            observation.BlackPlayerName,
            observation.WhitePlayerName,
            observation.BlackElapsedTime,
            observation.WhiteElapsedTime,
            observation.MainTime,
            observation.BlackAgehama,
            observation.WhiteAgehama,
            observation.CurrentTurn,
            minimal: true,
            blackLiveElapsed: observation.BlackLiveElapsedTime,
            whiteLiveElapsed: observation.WhiteLiveElapsedTime);
    }

    public void DrawCgosLogin(ICgosGuiPresentation module, GoAppSession session, Point mousePoint) =>
        module.DrawLogin(_drawingContext, session, mousePoint, _cgosSharedUi);

    public int GetCgosConnectionEditPanelCaretIndex(Point point, CgosConnectionProfileEditField field, string text) =>
        _cgosPresentation()?.GetCgosConnectionEditPanelCaretIndex(point, field, text) ?? text.Length;

    public int GetCgosCredentialCaretIndex(Point point, GoStone stone, CgosPlayerCredentialField field, string text) =>
        _cgosPresentation()?.GetCgosCredentialCaretIndex(point, stone, field, text) ?? text.Length;

    public bool TryToggleCgosPasswordVisibility(Point point, bool player2Enabled) =>
        _cgosPresentation()?.TryToggleCgosPasswordVisibility(point, player2Enabled) ?? false;

    public int GetGtpEngineEditPanelCaretIndex(Point point, GtpEngineProfileEditField field, string text) =>
        _gtpEngineRenderer.GetGtpEngineEditPanelCaretIndex(point, field, text);

    public void Draw(GoAppSession session, Point mousePosition,
        LiveBoardPreviewModel? liveBoardPreview = null,
        InitialPositionConciergeView? initialPositionConcierge = null)
    {
        var mousePoint = _drawingContext.ToVirtualPoint(mousePosition);
        _drawingContext.Begin();
        _drawingContext.DrawBackground();
        var modalOpen = session.IsTournamentRulesSelectionDialogOpen || session.IsTournamentRulesAddPanelOpen ||
                        session.IsPlayerSelectionDialogOpen || session.IsPlayerEditPanelOpen ||
                        session.IsClientIdentityProfileSelectionPanelOpen || session.IsClientIdentityProfileEditPanelOpen ||
                        session.IsGtpEngineSelectionDialogOpen || session.IsGtpEngineEditPanelOpen ||
                        session.IsAppProviderGameSettingsDialogOpen;
        var backgroundMousePoint = modalOpen ? new Point(-1, -1) : mousePoint;
        if (session.CurrentMode.Kind != GoAppModeKind.Resting)
            _boardRenderer.Draw(_drawingContext, session, backgroundMousePoint);
        else if (session.UseKind != GoAppUseKind.LocalPlay)
            LocalMatchConciergePanel.Draw(_drawingContext, session);
        if (session.CurrentMode.Kind == GoAppModeKind.Playing && session.CanOpenLocalChartPopup)
            GoBroadcastStatusBadge.Draw(_drawingContext,
                session.IsLocalReplayMode ? "REPLAY" : "CURRENT", session.IsReviewChartPopupOpen);
        if (!session.IsReviewChartPopupOpen)
        {
            RightSidePanel.Default.Draw(_drawingContext, _moveTrendChartRenderer, session,
                backgroundMousePoint, liveBoardPreview, initialPositionConcierge);
            if (session.IsLocalReplayMode && session.CurrentMode.Kind == GoAppModeKind.Playing)
                _popupTrendChartRenderer.DrawReplayNavigationControls(_drawingContext,
                    session.LocalDisplayMoveIndex, session.CurrentGameRecord.Moves.Count, backgroundMousePoint,
                    showBackToLive: true, backToLiveLabel: "BACK TO CURRENT");
            else if (session.CanOpenLocalChartPopup || session.CurrentMode.Kind == GoAppModeKind.Reviewing)
                _popupTrendChartRenderer.DrawReplayEditIconButton(_drawingContext, backgroundMousePoint);
            TournamentRulesPresenter.Default.Draw(_drawingContext, session, mousePoint);
            SelectEntryPresenter.Default.Draw(_drawingContext, session, mousePoint);
            EditEntryProfile.Default.Draw(_drawingContext, session, mousePoint, HeadUpDisplayComponent.Default.StickyNoteScreen);
            EntryProfilesPresenter.Default.DrawPanels(_drawingContext, session, mousePoint);
            _gtpEngineRenderer.Draw(_drawingContext, session, mousePoint);
        }
        if (session.CurrentMode.Kind == GoAppModeKind.Reviewing && session.IsReviewChartPopupOpen)
            _popupTrendChartRenderer.DrawReview(_drawingContext, session, mousePoint);
        else if (session.CanOpenLocalChartPopup && session.IsReviewChartPopupOpen)
            _popupTrendChartRenderer.DrawLocal(_drawingContext, session, mousePoint);
        _drawingContext.End();
    }

    public void DrawGameOasis(GuiBoardView board, Point mousePosition, bool canPlayPoint, bool canPass, bool canResign, bool canClose, ProtocolError? error)
    {
        var mousePoint = _drawingContext.ToVirtualPoint(mousePosition);
        _drawingContext.Begin();
        _drawingContext.DrawBackground();
        _boardRenderer.Draw(_drawingContext, board, mousePoint, canPlayPoint);
        GameOasisBoardPanel.Draw(_drawingContext, board, mousePoint, canPlayPoint, canPass, canResign, canClose, error);
        _drawingContext.End();
    }

    public void Dispose() => _boardRenderer.Dispose();
}
