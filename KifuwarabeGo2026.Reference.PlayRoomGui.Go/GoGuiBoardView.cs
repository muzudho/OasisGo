namespace KifuwarabeGo2026.Reference.PlayRoomGui.Go;

using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.Reference.PlayRoomGui.Common;

/// <summary>囲碁とポン抜きの固有盤面情報を追加した表示モデルです。</summary>
public sealed record GoGuiBoardView(
    GameOasisSessionId SessionId,
    PlaySpaceTypeId PlaySpaceTypeId,
    long Revision,
    int BoardSize,
    IReadOnlyList<GuiBoardPoint> Black,
    IReadOnlyList<GuiBoardPoint> White,
    string NextToPlay,
    int BlackCaptures,
    int WhiteCaptures,
    GuiBoardPoint? KoPoint,
    bool IsTerminal,
    ContractDocument? Outcome,
    IReadOnlyList<GuiBoardPoint> SetupBlack,
    IReadOnlyList<GuiBoardPoint> SetupWhite,
    IReadOnlyList<GuiBoardMove> MoveHistory,
    TimeSpan? MainTime,
    TimeSpan? BlackTimeLeft,
    TimeSpan? WhiteTimeLeft)
    : GuiBoardView(SessionId, PlaySpaceTypeId, Revision, BoardSize, Black, White, NextToPlay,
        IsTerminal, Outcome, SetupBlack, SetupWhite, MoveHistory, MainTime, BlackTimeLeft, WhiteTimeLeft);
