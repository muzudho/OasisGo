namespace KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows;

using System.Diagnostics;
using OasisGo.Connectors.Cgos.Application;
using KifuwarabeGo2026.GameOasis.Gui.Sgf;
using KifuwarabeGo2026.Reference.MatchRunner.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go.MonoGame;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

/// <summary>Independent read-only CGOS live and replay window. The connector remains the owner of the match.</summary>
public sealed class CgosWatchGame : Game
{
    private readonly string _snapshotPath;
    private readonly Process _owner;
    private CgosWatchSnapshot? _snapshot;
    private GoStdioSession? _display;
    private bool _follow = true;
    private bool _analysis = true;
    private DateTimeOffset _nextRead;
    private SpriteBatch? _batch;
    private GoInitialBoardRenderer? _board;
    private GoMatchEvaluationPanel? _panel;
    private MouseState _previousMouse;
    private string _message = "";

    public CgosWatchGame(string snapshotPath, int ownerPid)
    {
        _snapshotPath = Path.GetFullPath(snapshotPath);
        _owner = Process.GetProcessById(ownerPid);
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1080, PreferredBackBufferHeight = 900 };
        Window.Title = "Oasis Go - CGOS WATCH";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        Window.KeyDown += OnKeyDown;
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _board = new GoInitialBoardRenderer(GraphicsDevice);
        _panel = new GoMatchEvaluationPanel(GraphicsDevice);
    }

    protected override void Update(GameTime time)
    {
        if (_owner.HasExited || !File.Exists(_snapshotPath) || Keyboard.GetState().IsKeyDown(Keys.Escape)) { Exit(); return; }
        if (DateTimeOffset.UtcNow >= _nextRead)
        {
            _nextRead = DateTimeOffset.UtcNow.AddMilliseconds(200);
            try { Refresh(CgosWatchSnapshot.Read(_snapshotPath)); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or SgfParseException)
            { _message = "Snapshot unavailable: " + error.Message; }
        }
        var mouse = Mouse.GetState();
        var viewport = GraphicsDevice.Viewport.Bounds;
        if (IsActive && mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released)
        {
            if (GoMatchEvaluationPanel.CloseBounds(viewport).Contains(mouse.Position)) Exit();
            else if (GoMatchEvaluationPanel.ToggleBounds(viewport, true).Contains(mouse.Position)) _analysis = !_analysis;
            else if (LiveBounds(viewport).Contains(mouse.Position)) FollowLive();
            else if (SaveBounds(viewport).Contains(mouse.Position)) SaveRecord();
            else if (DetailsBounds(viewport).Contains(mouse.Position)) RequestDetails();
        }
        _previousMouse = mouse;
        base.Update(time);
    }

    private void Refresh(CgosWatchSnapshot next)
    {
        if (_snapshot is { } old && old.UpdatedAt == next.UpdatedAt) return;
        var newGame = _snapshot is null || _snapshot.GameId != next.GameId || _snapshot.StartedAt != next.StartedAt;
        if (newGame) { _follow = true; _message = ""; }
        if (newGame || _snapshot?.Sgf != next.Sgf)
        {
            var previous = _display?.CaptureDisplay().Board.PlayedMoveCount ?? 0;
            var display = GoStdioSession.CreateReview(SgfGameRecordConverter.FromSgf(next.Sgf));
            display.SeekReview(_follow ? int.MaxValue : previous);
            _display = display;
        }
        _snapshot = next;
        var status = next.Finished ? next.Result : next.Interrupted ? "INTERRUPTED" : !next.Started ? "WAITING" : _follow ? "LIVE" : "REPLAY";
        Window.Title = $"Oasis Go - CGOS {status} | {next.BlackPlayer} ({Clock(next.BlackRemainingMilliseconds)}) vs {next.WhitePlayer} ({Clock(next.WhiteRemainingMilliseconds)}) | #{next.GameId}";
    }

    private static string Clock(long milliseconds) => TimeSpan.FromMilliseconds(milliseconds).ToString(@"hh\:mm\:ss");

    private void OnKeyDown(object? sender, InputKeyEventArgs input)
    {
        if (!IsActive || _display is null) return;
        if (input.Key == Keys.Tab) { _analysis = !_analysis; return; }
        if (input.Key == Keys.End) { FollowLive(); return; }
        var offset = input.Key switch
        {
            Keys.Home => int.MinValue, Keys.PageDown => -50, Keys.Down => -10, Keys.Left => -1,
            Keys.Right => 1, Keys.Up => 10, Keys.PageUp => 50, _ => 0,
        };
        if (offset == 0) return;
        _display.SeekReview(offset);
        _follow = _display.CaptureDisplay().Board.PlayedMoveCount == _snapshot?.MoveCount;
    }

    private void FollowLive()
    {
        _follow = true;
        _display?.SeekReview(int.MaxValue);
    }

    private void SaveRecord()
    {
        if (_snapshot is not { Started: true } snapshot) return;
        try
        {
            var directory = GoRecordPreferencesStore.OpenDefault().Current.SgfSaveDirectory;
            var record = SgfGameRecordConverter.FromSgf(snapshot.Sgf);
            var file = $"cgos-{snapshot.GameId}-{snapshot.StartedAt:yyyyMMdd-HHmmss}.sgf";
            var path = GoRecordArchive.TrySave(CgosRecordSaver.StorageId, directory, file, record);
            _message = path is null ? "SGF SAVE FAILED" : "SGF SAVED";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SgfParseException)
        { _message = error.Message; }
    }

    private void RequestDetails()
    {
        if (_snapshot is not { Started: true } snapshot) return;
        try { File.WriteAllText(_snapshotPath + ".details", snapshot.GameId.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { _message = error.Message; }
    }

    private static Rectangle LiveBounds(Rectangle bounds) => new(bounds.X + 106, bounds.Y + 10, 110, 34);
    private static Rectangle SaveBounds(Rectangle bounds) => new(bounds.X + 226, bounds.Y + 10, 140, 34);
    private static Rectangle DetailsBounds(Rectangle bounds) => new(bounds.X + 376, bounds.Y + 10, 155, 34);

    protected override void Draw(GameTime time)
    {
        GraphicsDevice.Clear(new Color(31, 37, 43));
        var viewport = GraphicsDevice.Viewport.Bounds;
        var layout = GoMatchEvaluationPanel.Layout(viewport, _analysis);
        var pointer = Mouse.GetState().Position;
        _batch!.Begin(samplerState: SamplerState.PointClamp);
        if (_display is not null && _snapshot is { } snapshot)
        {
            var frame = _display.CaptureDisplay();
            _board!.Draw(_batch, frame.Board, layout.Board);
            if (_analysis) _panel!.Draw(_batch, layout.Panel, snapshot.MoveCount, frame.Evaluations,
                _follow && !snapshot.Finished ? null : frame.Board.PlayedMoveCount);
        }
        _panel!.DrawButton(_batch, GoMatchEvaluationPanel.CloseBounds(viewport), "Close", GoMatchEvaluationPanel.CloseBounds(viewport).Contains(pointer));
        _panel.DrawButton(_batch, LiveBounds(viewport), _follow ? "LIVE" : "Back to live", LiveBounds(viewport).Contains(pointer));
        _panel.DrawButton(_batch, SaveBounds(viewport), "Save SGF", SaveBounds(viewport).Contains(pointer));
        _panel.DrawButton(_batch, DetailsBounds(viewport), "Detailed review", DetailsBounds(viewport).Contains(pointer));
        _panel.DrawButton(_batch, GoMatchEvaluationPanel.ToggleBounds(viewport, true), _analysis ? "Hide analysis [Tab]" : "Show analysis [Tab]", GoMatchEvaluationPanel.ToggleBounds(viewport, true).Contains(pointer));
        if (_message.Length > 0) _panel.DrawButton(_batch, new Rectangle(541, 10, Math.Max(0, viewport.Width - 770), 34), _message, false);
        _batch.End();
        base.Draw(time);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Window.KeyDown -= OnKeyDown;
            _owner.Dispose();
            _panel?.Dispose();
            _board?.Dispose();
            _batch?.Dispose();
        }
        base.Dispose(disposing);
    }
}
