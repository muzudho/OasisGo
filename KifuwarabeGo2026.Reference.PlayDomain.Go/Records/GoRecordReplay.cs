namespace KifuwarabeGo2026.Reference.PlayDomain.Go;

using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using System.Diagnostics.CodeAnalysis;

/// <summary>Reconstructs positions from a Go record without a lobby or a GUI session.</summary>
public sealed class GoRecordReplay
{
    private readonly GoGameRecord _record;
    public GoBoard Board { get; }
    public int MoveIndex { get; private set; }
    public int BlackCaptures { get; private set; }
    public int WhiteCaptures { get; private set; }
    public int ConsecutivePasses { get; private set; }
    public GoPoint? KoPoint { get; private set; }
    private TimeSpan? _blackTimeLeft;
    private TimeSpan? _whiteTimeLeft;

    private GoRecordReplay(GoGameRecord record, GoBoard board)
    {
        _record = record;
        Board = board;
    }

    public GoStone CurrentTurn => MoveIndex < _record.Moves.Count ? _record.Moves[MoveIndex].Stone :
        MoveIndex > 0 && _record.Moves[MoveIndex - 1].Stone == GoStone.Black ? GoStone.White : GoStone.Black;
    public TimeSpan? BlackUsedTime => UsedTime(_blackTimeLeft);
    public TimeSpan? WhiteUsedTime => UsedTime(_whiteTimeLeft);

    public static bool TryCreate(GoGameRecord record, [NotNullWhen(true)] out GoRecordReplay? replay, out string warning)
    {
        ArgumentNullException.ThrowIfNull(record);
        replay = null;
        var board = new GoBoard(record.BoardSize);
        foreach (var setup in record.SetupStones)
        {
            if (!board.TrySetSetupStone(setup.Point, setup.Stone))
            {
                warning = $"Invalid SGF setup stone at {setup.Point.X + 1},{setup.Point.Y + 1}.";
                return false;
            }
        }
        replay = new(record, board);
        warning = "";
        return true;
    }

    public bool TryAdvance(out string warning)
    {
        warning = "";
        if (MoveIndex >= _record.Moves.Count) return false;
        var move = _record.Moves[MoveIndex];
        if (move.Point is { } point)
        {
            if (!Board.TryPlaceStone(point.X, point.Y, move.Stone, KoPoint, out var captured, out var nextKo))
            {
                warning = $"Illegal SGF move at {point.X + 1},{point.Y + 1}.";
                return false;
            }
            if (move.Stone == GoStone.Black) BlackCaptures += captured;
            else WhiteCaptures += captured;
            KoPoint = nextKo;
            ConsecutivePasses = 0;
        }
        else
        {
            KoPoint = null;
            ConsecutivePasses++;
        }
        if (move.TimeLeftAfterMove is { } remaining)
        {
            if (move.Stone == GoStone.Black) _blackTimeLeft = remaining;
            else _whiteTimeLeft = remaining;
        }
        MoveIndex++;
        return true;
    }

    public static bool TryReplay(GoGameRecord record, int moveCount, [NotNullWhen(true)] out GoRecordReplay? replay, out string warning)
    {
        if (!TryCreate(record, out replay, out warning)) return false;
        var count = Math.Clamp(moveCount, 0, record.Moves.Count);
        while (replay.MoveIndex < count)
        {
            if (replay.TryAdvance(out warning)) continue;
            replay = null;
            return false;
        }
        return true;
    }

    private TimeSpan? UsedTime(TimeSpan? left) => _record.TimeLimit > TimeSpan.Zero && left is { } remaining
        ? (remaining >= _record.TimeLimit ? TimeSpan.Zero : _record.TimeLimit - remaining) : null;
}
