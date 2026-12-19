namespace KifuwarabeGo2026.LobbyGui.Application;

public static partial class LobbyHomePresenter
{
    static partial void AddBuiltInHomeItems(List<LobbyHomeItem> items) => items.AddRange(
    [
        new(LobbyHomeTarget.LocalMatch, "囲碁ローカルマッチ", "GTP対応エンジンや人間で対局", LobbyHomeAccent.Formal)
        { Badge = "GTP", IconId = "oasis-go.board", BeforeLocalApplications = true },
        new(LobbyHomeTarget.OnlineMatch, "CGOS コネクター", "囲碁エンジンをCGOSへ接続・対局・観戦", LobbyHomeAccent.Formal)
        { Badge = "CGOS", IconId = "oasis-go.cgos" },
        new(LobbyHomeTarget.CaptureGame, "ポン抜き", "石を取る囲碁ゲーム", LobbyHomeAccent.Casual)
        { Badge = "CAPTURE GAME", IconId = "oasis-go.ponnuki" },
        new(LobbyHomeTarget.ReferenceGo, "コンピューター囲碁サンプル", "開発者向けのプレイルーム・リファレンス実装", LobbyHomeAccent.Platform)
        { Badge = "SAMPLE", IconId = "oasis-go.reference" },
    ]);

    static partial void AddBuiltInHomeHints(List<LobbyHomeHint> hints) => hints.AddRange(
    [
        new(LobbyHomeTarget.FormalApps, "FORMAL APPS とは？", ["他の人が作った GTP対応の", "コンピュータ碁の思考エンジンを", "動かせるよう、", "有名なエンジンの拡張仕様は", "取り込んでいます！"], LobbyHomeAccent.Formal),
        new(LobbyHomeTarget.LocalMatch, "LOCAL MATCH とは？", ["ローカルPCで、人間や碁エンジンが", "対局！ など。"], LobbyHomeAccent.Formal),
        new(LobbyHomeTarget.OnlineMatch, "ONLINE MATCH とは？", ["インターネット上の碁サーバーにお邪魔して", "碁エンジンが対局！"], LobbyHomeAccent.Formal),
    ]);
}
