namespace OasisGo.LocalMatch;

using KifuwarabeGo2026.GameOasis.Gui.Application.GameOasis;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go.MonoGame;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StationeryUI.MonoGame;
using Button = StationeryUI.MonoGame.Controls.Button.Button;
using Color = Microsoft.Xna.Framework.Color;
using Point = Microsoft.Xna.Framework.Point;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

/// <summary>Edits a position on the existing Go board renderer before a match begins.</summary>
internal sealed class GoBoardSetupEditor : IDisposable
{
    private static readonly Rectangle BoardArea = new(120, 100, 1050, 880);
    private readonly GoInitialBoardRenderer _renderer;
    private readonly Dictionary<GoPoint, GoStone> _stones;
    private readonly Stack<LocalMatchInitialPosition> _undo = new();
    private readonly Stack<LocalMatchInitialPosition> _redo = new();
    private readonly int _boardSize;
    private GoStone _turn;
    private GoStone _tool = GoStone.Black;
    private readonly Button _black = new(new(1220, 220, 280, 64), "BLACK STONE", .48f);
    private readonly Button _white = new(new(1520, 220, 280, 64), "WHITE STONE", .48f);
    private readonly Button _erase = new(new(1220, 310, 280, 64), "ERASE", .48f);
    private readonly Button _clear = new(new(1520, 310, 280, 64), "CLEAR BOARD", .42f);
    private readonly Button _undoButton = new(new(1220, 440, 280, 64), "UNDO", .48f);
    private readonly Button _redoButton = new(new(1520, 440, 280, 64), "REDO", .48f);
    private readonly Button _startingTurn = new(new(1220, 590, 580, 64), "", .48f);
    private readonly Button _cancel = new(new(1220, 820, 280, 64), "CANCEL", .48f);
    private readonly Button _accept = new(new(1520, 820, 280, 64), "APPLY", .48f);

    public GoBoardSetupEditor(GraphicsDevice graphicsDevice, LocalMatchInitialPosition position)
    {
        _renderer = new(graphicsDevice);
        _boardSize = position.BoardSize;
        _turn = position.StartingTurn;
        _stones = position.SetupStones.ToDictionary(stone => stone.Point, stone => stone.Stone);
    }

    public LocalMatchInitialPosition? Accepted { get; private set; }
    public bool Closed { get; private set; }

    public void Click(Point point)
    {
        if (_black.IsHit(point)) _tool = GoStone.Black;
        else if (_white.IsHit(point)) _tool = GoStone.White;
        else if (_erase.IsHit(point)) _tool = GoStone.Empty;
        else if (_clear.IsHit(point) && _stones.Count > 0) { Remember(); _stones.Clear(); }
        else if (_undoButton.IsHit(point) && _undo.TryPop(out var previous)) { _redo.Push(Capture()); Restore(previous); }
        else if (_redoButton.IsHit(point) && _redo.TryPop(out var next)) { _undo.Push(Capture()); Restore(next); }
        else if (_startingTurn.IsHit(point)) { Remember(); _turn = _turn == GoStone.Black ? GoStone.White : GoStone.Black; }
        else if (_cancel.IsHit(point)) Closed = true;
        else if (_accept.IsHit(point)) { Accepted = Capture(); Closed = true; }
        else if (BoardArea.Contains(point) && GoInitialBoardRenderer.CreateGeometry(_boardSize, BoardArea)
            .TryGetIntersection(new GoBoardScreenPoint(point.X, point.Y), out var intersection))
        {
            if (_stones.GetValueOrDefault(intersection) == _tool) return;
            Remember();
            if (_tool == GoStone.Empty) _stones.Remove(intersection);
            else _stones[intersection] = _tool;
        }
    }

    public void Draw(KfwStationeryDrawingTools draw, SpriteBatch batch, Point pointer)
    {
        var state = GoPlayRoomViewState.Capture(GoPlayRoomActivity.BoardEditing, _boardSize,
            (x, y) => _stones.GetValueOrDefault(new(x, y)), _turn, 0, 0, 0, null, null, "", 0, 0);
        _renderer.Draw(batch, state, BoardArea);
        draw.DrawDynamicText("盤面編集", new(1220, 110, 580, 70), Color.White, .72f);
        draw.DrawDynamicText($"選択中の石  {_tool switch { GoStone.Black => "黒", GoStone.White => "白", _ => "消去" }}",
            new(1220, 390, 580, 40), new Color(142, 220, 191), .48f);
        _undoButton.IsEnabled = _undo.Count > 0;
        _redoButton.IsEnabled = _redo.Count > 0;
        _clear.IsEnabled = _stones.Count > 0;
        _startingTurn.Label = _turn == GoStone.Black ? "STARTING TURN: BLACK" : "STARTING TURN: WHITE";
        foreach (var button in new[] { _black, _white, _erase, _clear, _undoButton, _redoButton, _startingTurn, _cancel, _accept })
            button.Draw(pointer, draw);
    }

    private LocalMatchInitialPosition Capture() => new(_boardSize, _turn,
        _stones.OrderBy(pair => pair.Key.Y).ThenBy(pair => pair.Key.X).Select(pair => new LocalMatchSetupStone(pair.Value, pair.Key)).ToArray());

    private void Remember() { _undo.Push(Capture()); _redo.Clear(); }
    private void Restore(LocalMatchInitialPosition position)
    {
        _stones.Clear();
        foreach (var stone in position.SetupStones) _stones.Add(stone.Point, stone.Stone);
        _turn = position.StartingTurn;
    }

    public void Dispose() => _renderer.Dispose();
}
