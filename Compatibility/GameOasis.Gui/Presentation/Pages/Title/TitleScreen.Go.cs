namespace KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.Title;

using KifuwarabeGo2026.LobbyGui.Application;
using KifuwarabeGo2026.LobbyGui.MonoGame;
using Microsoft.Xna.Framework;
using StationeryUI.MonoGame.Controls.Button;

public sealed partial class TitleScreen
{
    public Button LocalMatchButton { get; } = new(LobbyPortalLayout.Card(0), "囲碁ローカルマッチ", 0.46f);
    public Button CgosClientButton { get; } = new(LobbyPortalLayout.Card(1), "囲碁オンラインマッチ（CGOS）", 0.42f);
    public Button CaptureGameButton { get; } = new(LobbyPortalLayout.Card(2), "ポン抜き", 0.40f);
    public Button GameOasisButton { get; } = new(LobbyPortalLayout.Card(3), "コンピューター囲碁サンプル", 0.44f);
    public Button GameOasisGoButton { get; } = new(new Rectangle(560, 430, 380, 180), "GO", 0.62f);
    public Button GameOasisPonnukiButton { get; } = new(new Rectangle(980, 430, 380, 180), "PONNUKI", 0.52f);
}

public sealed partial class TitleScreenLayoutAdapter
{
    partial void ResolveBuiltInHomeAlias(LobbyHomeTarget target, ref Rectangle? bounds)
    {
        if (target == LobbyHomeTarget.GamePlatform) bounds = _screen.GameOasisButton.Bounds;
    }
}
