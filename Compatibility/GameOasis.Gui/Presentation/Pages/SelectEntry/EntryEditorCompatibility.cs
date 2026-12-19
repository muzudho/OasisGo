using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.LocalMatch;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using Microsoft.Xna.Framework;
using StationeryUI.MonoGame;
using StationeryUI.MonoGame.Controls.StickyNote;

namespace KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.EditEntryProfile
{
    public sealed partial class EditEntryProfile
    {
        public void Draw(KfwStationeryDrawingTools drawingContext, GoAppSession session, Point mousePoint,
            StickyNoteScreenId stickyNoteScreen) => Draw(drawingContext, (IEntryEditorView)session, mousePoint, stickyNoteScreen);
        public void Draw(GoAppSession session, Point mousePoint, StickyNoteScreenId stickyNoteScreen,
            EditEntryProfileDrawingCallbacks draw) => Draw((IEntryEditorView)session, mousePoint, stickyNoteScreen, draw);
    }
}

namespace KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.EntryProfiles
{
    public sealed partial class EntryProfilesPresenter
    {
        public void DrawPanels(KfwStationeryDrawingTools drawingContext, GoAppSession session, Point mousePoint) =>
            DrawPanels(drawingContext, (IClientIdentityEditorView)session, mousePoint);

    public int GetLocalMatchHandleCaretIndex(KfwStationeryDrawingTools drawingContext, Point point, GoStone stone, string text, bool isPonnuki) =>
        drawingContext.GetTextCaretIndex(point.X, text, LocalMatchScreen.Default.GetHandleTextBounds(stone, isPonnuki), 0.32f);
    }
}
