namespace KifuwarabeGo2026.LobbyGui.Application;

public static partial class LobbyCasualAppPresenter
{
    static partial void AddBundledPresentations(List<LobbyCasualAppPresentation> presentations)
    {
        presentations.Add(new(LobbyPage.CaptureGame, "ポン抜きゲーム", "CAPTURE GAME",
            "HOME  >  CASUAL APPS  >  CAPTURE GAME", LobbyCasualAppContent.ProviderSelection, null, null));
        presentations.Add(ComingSoon(LobbyPage.Tsumego, "詰碁", "LIFE & DEATH"));
        presentations.Add(ComingSoon(LobbyPage.NextMove, "次の一手問題", "NEXT MOVE"));
    }

    private static LobbyCasualAppPresentation ComingSoon(LobbyPage page, string title, string caption) =>
        new(page, title, caption, $"HOME  >  CASUAL APPS  >  {caption}", LobbyCasualAppContent.ComingSoon,
            "COMING SOON", "問題集と問題一覧は、ここからディレクトリーのように開いていく予定です。");
}
