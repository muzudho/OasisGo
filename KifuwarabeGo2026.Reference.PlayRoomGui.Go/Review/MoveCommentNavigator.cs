namespace KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;

using global::GameOasis.Shared.GameRecords;
using System.Collections.Generic;

/// <summary>囲碁棋譜の着手コメントを共通のナビゲーションへ接続します。</summary>
public static class MoveCommentNavigator
{
    public static int Count(IReadOnlyList<GoGameMove> moves, int maximumMoveNumber = int.MaxValue) =>
        CommentedMoveNavigation.Count(moves, move => move.Comment, maximumMoveNumber);

    public static int GetOrdinal(IReadOnlyList<GoGameMove> moves, int moveNumber, int maximumMoveNumber = int.MaxValue) =>
        CommentedMoveNavigation.GetOrdinal(moves, move => move.Comment, moveNumber, maximumMoveNumber);

    public static int? FindAdjacent(IReadOnlyList<GoGameMove> moves, int currentMoveNumber, int direction,
        int maximumMoveNumber = int.MaxValue) =>
        CommentedMoveNavigation.FindAdjacent(moves, move => move.Comment, currentMoveNumber, direction, maximumMoveNumber);
}
