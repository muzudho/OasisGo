namespace KifuwarabeGo2026.LobbyGui.MonoGame;

using Microsoft.Xna.Framework;
using StationeryUI.MonoGame.Controls.StickyNote;

public sealed partial class LobbyPageRenderer
{
    partial void DrawBuiltInRoomIcon(string? iconId, Rectangle bounds, Color color, ref bool drawn)
    {
        if (iconId is not ("oasis-go.board" or "oasis-go.cgos" or "oasis-go.ponnuki" or "oasis-go.reference")) return;
        drawn = true;

        if (iconId == "oasis-go.reference")
        {
            DrawLine(new(bounds.X + 19, bounds.Y + 10), new(bounds.X + 4, bounds.Center.Y), 4, color);
            DrawLine(new(bounds.X + 4, bounds.Center.Y), new(bounds.X + 19, bounds.Bottom - 10), 4, color);
            DrawLine(new(bounds.Right - 19, bounds.Y + 10), new(bounds.Right - 4, bounds.Center.Y), 4, color);
            DrawLine(new(bounds.Right - 4, bounds.Center.Y), new(bounds.Right - 19, bounds.Bottom - 10), 4, color);
            DrawLine(new(bounds.Center.X + 5, bounds.Y + 8), new(bounds.Center.X - 5, bounds.Bottom - 8), 3, color);
            return;
        }

        DrawRect(bounds, 2, color);
        for (var i = 1; i < 4; i++)
        {
            DrawLine(new(bounds.X + i * 14, bounds.Y), new(bounds.X + i * 14, bounds.Bottom), 1, color);
            DrawLine(new(bounds.X, bounds.Y + i * 14), new(bounds.Right, bounds.Y + i * 14), 1, color);
        }
        _drawingContext.DrawStone(new(bounds.X + 14, bounds.Y + 28), 8, true);
        _drawingContext.DrawStone(new(bounds.X + 42, bounds.Y + 14), 8, false);
        if (iconId == "oasis-go.ponnuki") _drawingContext.DrawStone(new(bounds.X + 28, bounds.Y + 42), 8, true);
        if (iconId == "oasis-go.cgos")
            DrawLine(new(bounds.Right - 8, bounds.Bottom - 8), new(bounds.Right + 8, bounds.Bottom + 8), 3, color);
    }

    private void DrawCaptureGamePreview()
    {
        var accent = new Color(255, 190, 92);
        DrawStickyNote(
            StickyNoteKind.TitlePonnukiPreview,
            new Vector2(1390, 432),
            accent,
            new Color(142, 105, 57),
            "ポン抜きゲームとは？",
            ["とにかく相手よりアゲハマを", "多く取った方が勝ち！"]);
    }
}
