namespace KifuwarabeGo2026.GameOasis.Gui;

using Microsoft.Xna.Framework;
using StationeryUI.MonoGame.Controls.StickyNote;

public partial class Game1
{
    static Game1()
    {
        StickyNotePlacementStrategies.RegisterFixed(StickyNoteScreenId.TitleHome.ToString(), StickyNoteKind.TitlePonnukiPreview.ToString(),
            new Rectangle(1412, 390, 420, 174), bounds => new Vector2(bounds.Left, bounds.Center.Y));
        StickyNotePlacementStrategies.RegisterFixed(StickyNoteScreenId.TitlePonnukiProviderSelection.ToString(), StickyNoteKind.AppProviderEngineHint.ToString(),
            new Rectangle(1412, 420, 420, 146), bounds => new Vector2(bounds.Left, bounds.Center.Y));
        StickyNotePlacementStrategies.RegisterFixed(StickyNoteScreenId.CgosConnection.ToString(), StickyNoteKind.CgosEngineCommandHint.ToString(),
            new Rectangle(1650, 390, 240, 210), bounds => new Vector2(bounds.Left, bounds.Center.Y));
        StickyNotePlacementStrategies.RegisterAtScreenBottom(StickyNoteScreenId.GtpEngineSelection.ToString(), StickyNoteKind.GtpEnginePathHint.ToString());
    }
}
