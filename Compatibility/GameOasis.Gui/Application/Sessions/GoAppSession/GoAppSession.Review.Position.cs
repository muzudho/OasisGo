namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using System;

/// <summary>レビュー棋譜を指定手数まで再生し、表示用の盤面状態を作ります。</summary>
public sealed partial class GoAppSession
{
    private bool ApplyReviewPosition(int moveCount, out string warning)
    {
        if (_reviewGameRecord is null)
        {
            warning = "No SGF game record is loaded.";
            return false;
        }

        return ApplyRecordPosition(_reviewGameRecord, moveCount, out warning);
    }

    /// <summary>
    /// 指定した棋譜を指定手数まで再生し、現在の盤面・表示レコードを更新します。
    /// レビュー用正本を差し替えず、変化図編集からも安全に利用できます。
    /// </summary>
    private bool ApplyRecordPosition(GoGameRecord record, int moveCount, out string warning)
    {
        if (!GoRecordReplay.TryReplay(record, moveCount, out var replay, out warning)) return false;

        BoardSize = record.BoardSize;
        _currentTournamentRules.BoardSize = BoardSize;
        _currentTournamentRules.Komi = record.Komi;
        TournamentRulesSaveMessage = "UNSAVED";
        _board = replay.Board;
        CurrentTurn = replay.CurrentTurn;
        BlackAgehama = replay.BlackCaptures;
        WhiteAgehama = replay.WhiteCaptures;
        BlackElapsedTime = TimeSpan.Zero;
        WhiteElapsedTime = TimeSpan.Zero;
        KoPoint = replay.KoPoint;
        ConsecutivePasses = replay.ConsecutivePasses;
        PlayedMoveCount = replay.MoveIndex;
        ReviewMoveIndex = replay.MoveIndex;
        ReviewBlackUsedTime = replay.BlackUsedTime;
        ReviewWhiteUsedTime = replay.WhiteUsedTime;
        Winner = null;
        GameOverReason = "";
        IsEngineReady = true;
        IsEngineThinking = false;
        EngineErrorMessage = "";
        CurrentGameRecord = CreateReviewGameRecord(record, replay.MoveIndex);
        ResetPositionHistory();
        ClearBoardEditingHistory();
        warning = "";
        return true;
    }

    private static GoGameRecord CreateReviewGameRecord(GoGameRecord source, int moveCount)
    {
        var record = new GoGameRecord
        {
            GameName = source.GameName,
            RuleName = source.RuleName,
            BlackPlayerName = source.BlackPlayerName,
            WhitePlayerName = source.WhitePlayerName,
            BlackRank = source.BlackRank,
            WhiteRank = source.WhiteRank,
            PlayedDate = source.PlayedDate,
            Result = source.Result,
            Place = source.Place,
            BoardSize = source.BoardSize,
            Komi = source.Komi,
            TimeLimit = source.TimeLimit,
        };

        record.SetupStones.AddRange(source.SetupStones);
        for (var i = 0; i < Math.Clamp(moveCount, 0, source.Moves.Count); i++)
            record.Moves.Add(source.Moves[i]);

        return record;
    }
}
