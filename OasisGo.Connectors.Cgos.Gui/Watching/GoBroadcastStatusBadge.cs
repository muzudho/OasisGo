namespace OasisGo.Connectors.Cgos.Gui;

using Microsoft.Xna.Framework;
using StationeryUI.MonoGame;

public static class GoBroadcastStatusBadge
{
    public static void Draw(KfwStationeryDrawingTools drawingContext, string label, bool chartPopup = false)
    {
        var replay = label == "REPLAY";
        var bounds = chartPopup
            ? new Rectangle(850, 55, 164, 48)
            : replay
                ? new Rectangle(660, 72, 164, 54)
                : new Rectangle(842, 72, 164, 54);
        drawingContext.FillRectangle(bounds, replay ? new Color(43, 83, 126, 238) : new Color(137, 34, 41, 238));
        drawingContext.DrawRectangle(bounds, 2, replay ? new Color(137, 201, 255) : new Color(255, 145, 151));
        if (!replay)
        {
            drawingContext.DrawCircle(new Vector2(bounds.X + 25, bounds.Center.Y), 7, new Color(255, 225, 225));
        }
        DrawCenteredText(drawingContext,
            label,
            new Vector2(bounds.Center.X + (replay ? 0 : 10), bounds.Center.Y),
            Color.White,
            0.48f);
    }

    private static void DrawCenteredText(KfwStationeryDrawingTools drawingContext, string text, Vector2 center, Color color, float scale)
    {
        var size = drawingContext.MeasureText(text) * scale;
        drawingContext.DrawText(text, center - size / 2f, color, scale);
    }

}
