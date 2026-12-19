namespace StationeryUI.MonoGame.Controls.StickyNote;

using Microsoft.Xna.Framework;
using System.Collections.Generic;

public static partial class StickyNotePlacementStrategies
{
    static partial void AddBundledPlacements(Dictionary<(string Screen, string Kind), IStickyNotePlacementStrategy> strategies)
    {
        strategies.Add(Key(StickyNoteScreenId.TitleHome, StickyNoteKind.TitlePonnukiPreview),
            Fixed(new Rectangle(1412, 390, 420, 174), bounds => new Vector2(bounds.Left, bounds.Center.Y)));
        strategies.Add(Key(StickyNoteScreenId.TitlePonnukiProviderSelection, StickyNoteKind.AppProviderEngineHint),
            Fixed(new Rectangle(1412, 420, 420, 146), bounds => new Vector2(bounds.Left, bounds.Center.Y)));
        strategies.Add(Key(StickyNoteScreenId.CgosConnection, StickyNoteKind.CgosEngineCommandHint),
            Fixed(new Rectangle(1650, 390, 240, 210), bounds => new Vector2(bounds.Left, bounds.Center.Y)));
        strategies.Add(Key(StickyNoteScreenId.GtpEngineSelection, StickyNoteKind.GtpEnginePathHint), AtScreenBottom());
    }
}
