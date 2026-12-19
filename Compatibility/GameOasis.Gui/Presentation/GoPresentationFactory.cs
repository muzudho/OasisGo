using global::StationeryUI.MonoGame;
using global::StationeryUI.Platform;
namespace KifuwarabeGo2026.GameOasis.Gui.Presentation;

using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.BoardLens;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.Board;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.GtpEngine;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.MoveTrendChart;
using OasisGo.Connectors.Cgos.Gui;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.OnlineMatch.Cgos.Watch;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.PopupTrendChart;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.PopupTrendChart.MoveCommentPanel;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.Title;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.EditEntryProfile;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.HeadUpDisplay;
using StationeryUI.MonoGame;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

/// <summary>Canvas、共通UI道具、囲碁画面Rendererを生成して接続します。</summary>
internal static class GoPresentationFactory
{
    public static GoPresentationServices Create(GraphicsDevice graphicsDevice, ContentManager content,
        ITextRasterizer textRasterizer, System.Func<ICgosGuiPresentation?> cgosPresentation)
    {
        var canvas = new ScreenCanvas(graphicsDevice, content);
        BoardRenderer? boardRenderer = null;
        var boardLensModel = new BoardLensModel(
            BoardRenderer.BoardPoint,
            BoardRenderer.RenGraphCellColor,
            canvas.DrawLine,
            canvas.DrawCircle,
            canvas.FillRectangle,
            canvas.DrawRectangle,
            canvas.DrawEllipseWire,
            (number, center, scale) => boardRenderer!.DrawRenNumber(number, center, scale),
            (ren, value, color, start, cell, outline) => boardRenderer!.DrawRenMetricNumber(ren, value, color, start, cell, outline),
            (parse, metrics, start, cell) => boardRenderer!.DrawDeferredStrongMetrics(parse, metrics, start, cell));
        var coordinateFont = content.Load<SpriteFont>("Fonts/BoardCoordinate");
        boardRenderer = new BoardRenderer(
            boardLensModel,
            canvas.SpriteBatch,
            canvas.Font,
            coordinateFont,
            canvas.SoftCircle,
            graphicsDevice);

        var stationery = new KfwStationeryDrawingTools(canvas, textRasterizer, boardRenderer.DrawStone,
            () => HeadUpDisplayComponent.Default.StickyNoteScreen)
        {
            GameOasisLogo = content.Load<Texture2D>("Brand/GameOasisLogo"),
        };
        var moveCommentPanelRenderer = new MoveCommentPanelRenderer(
            graphicsDevice, canvas.SpriteBatch, textRasterizer, stationery);
        var moveTrendChartRenderer = new MoveTrendChartRenderer(moveCommentPanelRenderer);
        var popupTrendChartRenderer = new PopupTrendChartRenderer(moveTrendChartRenderer);
        var gtpEngineRenderer = new GtpEngineRenderer(graphicsDevice, canvas.SpriteBatch, canvas.Font, textRasterizer);
        var cgosSharedUi = new CgosSharedUi(
            (draw, state, mouse) => KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.SelectEntry.SelectEntryPresenter.Default.Draw(draw, (GoAppSession)state, mouse),
            (draw, state, mouse) => EditEntryProfile.Default.Draw(draw, (GoAppSession)state, mouse, HeadUpDisplayComponent.Default.StickyNoteScreen),
            (draw, state, mouse) => KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.EntryProfiles.EntryProfilesPresenter.Default.DrawPanels(draw, (GoAppSession)state, mouse),
            (draw, state, mouse) => gtpEngineRenderer.Draw(draw, (GoAppSession)state, mouse),
            (draw, state, mouse) => KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.CatalogOrder.CatalogOrderPresenter.Default.Draw(draw, state.CgosConnectionOrderEditor,
                "CGOS CONNECTIONS", mouse, profile => profile.DisplayName, profile => $"{profile.Host}:{profile.Port}  {profile.Event} {profile.Round}".Trim()),
            (draw, state, mouse) => KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.RandomSeedRow.RandomSeedRowComponent.Cgos.DrawCgos(draw, mouse,
                state.SupportsCgosRandomSeed(KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.Black), state.GetCgosRandomSeedText(KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.Black), !state.IsCgosBlackConnectionRunning,
                state.IsCgosPlayer2InputEnabled && state.SupportsCgosRandomSeed(KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.White), state.GetCgosRandomSeedText(KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.White), !state.IsCgosWhiteConnectionRunning));

        var titleScreenRenderer = new TitleScreenRenderer(canvas.DrawEllipseWire, canvas.DrawCircumscribedCircleArc);
        var presentation = new GoPresentationRenderer(stationery, boardRenderer,
            moveTrendChartRenderer, popupTrendChartRenderer,
            gtpEngineRenderer, cgosPresentation, cgosSharedUi, titleScreenRenderer);
        return new GoPresentationServices(canvas, stationery, presentation);
    }
}

internal sealed record GoPresentationServices(
    ScreenCanvas Canvas,
    KfwStationeryDrawingTools Stationery,
    GoPresentationRenderer Presentation) : System.IDisposable
{
    public void Dispose()
    {
        Presentation.Dispose();
        Stationery.Dispose();
        Canvas.Dispose();
    }
}
