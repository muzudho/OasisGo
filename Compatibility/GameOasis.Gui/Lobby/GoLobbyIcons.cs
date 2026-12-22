namespace KifuwarabeGo2026.GameOasis.Gui;

using Microsoft.Xna.Framework;
using StationeryUI.MonoGame;

internal static class GoLobbyIcons
{
    public static bool TryDraw(KfwStationeryDrawingTools draw, string? iconId, Rectangle bounds, Color color)
    {
        if (iconId is not ("oasis-go.board" or "oasis-go.cgos" or "oasis-go.ponnuki" or "oasis-go.reference")) return false;

        if (iconId == "oasis-go.reference")
        {
            draw.DrawLine(new(bounds.X + 19, bounds.Y + 10), new(bounds.X + 4, bounds.Center.Y), 4, color);
            draw.DrawLine(new(bounds.X + 4, bounds.Center.Y), new(bounds.X + 19, bounds.Bottom - 10), 4, color);
            draw.DrawLine(new(bounds.Right - 19, bounds.Y + 10), new(bounds.Right - 4, bounds.Center.Y), 4, color);
            draw.DrawLine(new(bounds.Right - 4, bounds.Center.Y), new(bounds.Right - 19, bounds.Bottom - 10), 4, color);
            draw.DrawLine(new(bounds.Center.X + 5, bounds.Y + 8), new(bounds.Center.X - 5, bounds.Bottom - 8), 3, color);
            return true;
        }

        draw.DrawRectangle(bounds, 2, color);
        for (var i = 1; i < 4; i++)
        {
            draw.DrawLine(new(bounds.X + i * 14, bounds.Y), new(bounds.X + i * 14, bounds.Bottom), 1, color);
            draw.DrawLine(new(bounds.X, bounds.Y + i * 14), new(bounds.Right, bounds.Y + i * 14), 1, color);
        }
        draw.DrawStone(new(bounds.X + 14, bounds.Y + 28), 8, true);
        draw.DrawStone(new(bounds.X + 42, bounds.Y + 14), 8, false);
        if (iconId == "oasis-go.ponnuki") draw.DrawStone(new(bounds.X + 28, bounds.Y + 42), 8, true);
        if (iconId == "oasis-go.cgos")
            draw.DrawLine(new(bounds.Right - 8, bounds.Bottom - 8), new(bounds.Right + 8, bounds.Bottom + 8), 3, color);
        return true;
    }

}
