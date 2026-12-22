namespace KifuwarabeGo2026.LobbyGui.Application;

using System.Collections.Generic;

public static class GoLobbyPages
{
    public const string CaptureGame = "oasis-go.ponnuki";
    public const string Tsumego = "oasis-go.tsumego";
    public const string NextMove = "oasis-go.next-move";
}

public static class GoLobbyTargets
{
    public const string LocalMatch = "oasis-go.local-match";
    public const string OnlineMatch = "oasis-go.cgos";
    public const string CaptureGame = "oasis-go.ponnuki";
    public const string ReferenceGo = "oasis-go.reference";
}

public static class GoLobbyActions
{
    public const string OpenLocalMatch = "oasis-go.open-local-match";
    public const string OpenOnlineMatch = "oasis-go.open-cgos";
    public const string OpenCaptureGame = "oasis-go.open-ponnuki";
    public const string OpenReferenceGo = "oasis-go.open-reference";
}

/// <summary>OasisGoがロビーに登録するカード、遷移、画面内容です。</summary>
public static class GoLobbyCatalog
{
    public static IReadOnlyList<LobbyHomeItem> HomeItems { get; } =
    [
        new(GoLobbyTargets.LocalMatch, "囲碁ローカルマッチ", "GTP対応エンジンや人間で対局", LobbyHomeAccent.Formal)
        { Badge = "GTP", IconId = "oasis-go.board", BeforeLocalApplications = true, ActionId = GoLobbyActions.OpenLocalMatch },
        new(GoLobbyTargets.OnlineMatch, "CGOS コネクター", "囲碁エンジンをCGOSへ接続・対局・観戦", LobbyHomeAccent.Formal)
        { Badge = "CGOS", IconId = "oasis-go.cgos", ActionId = GoLobbyActions.OpenOnlineMatch },
        new(GoLobbyTargets.CaptureGame, "ポン抜き", "石を取る囲碁ゲーム", LobbyHomeAccent.Casual)
        { Badge = "CAPTURE GAME", IconId = "oasis-go.ponnuki", ActionId = GoLobbyActions.OpenCaptureGame, PageId = GoLobbyPages.CaptureGame },
        new(GoLobbyTargets.ReferenceGo, "コンピューター囲碁サンプル", "開発者向けのプレイルーム・リファレンス実装", LobbyHomeAccent.Platform)
        { Badge = "SAMPLE", IconId = "oasis-go.reference", ActionId = GoLobbyActions.OpenReferenceGo },
    ];

    public static IReadOnlyList<LobbyHomeHint> Hints { get; } =
    [
        new(LobbyHomeTarget.FormalApps, "FORMAL APPS とは？", ["他の人が作った GTP対応の", "コンピュータ碁の思考エンジンを", "動かせるよう、", "有名なエンジンの拡張仕様は", "取り込んでいます！"], LobbyHomeAccent.Formal),
        new(GoLobbyTargets.LocalMatch, "LOCAL MATCH とは？", ["ローカルPCで、人間や碁エンジンが", "対局！ など。"], LobbyHomeAccent.Formal) { AnchorToItem = true },
        new(GoLobbyTargets.OnlineMatch, "ONLINE MATCH とは？", ["インターネット上の碁サーバーにお邪魔して", "碁エンジンが対局！"], LobbyHomeAccent.Formal) { AnchorToItem = true },
    ];

    public static IReadOnlyList<LobbyCasualAppPresentation> Pages { get; } =
    [
        new(GoLobbyPages.CaptureGame, "ポン抜きゲーム", "CAPTURE GAME",
            "HOME  >  CASUAL APPS  >  CAPTURE GAME", LobbyCasualAppContent.ProviderSelection, null, null),
        ComingSoon(GoLobbyPages.Tsumego, "詰碁", "LIFE & DEATH"),
        ComingSoon(GoLobbyPages.NextMove, "次の一手問題", "NEXT MOVE"),
    ];

    private static LobbyCasualAppPresentation ComingSoon(string page, string title, string caption) =>
        new(page, title, caption, $"HOME  >  CASUAL APPS  >  {caption}", LobbyCasualAppContent.ComingSoon,
            "COMING SOON", "問題集と問題一覧は、ここからディレクトリーのように開いていく予定です。");
}
