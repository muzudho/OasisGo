namespace KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows;

using KifuwarabeGo2026.GameOasis.Contracts.PlayRoom;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go.MonoGame;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

/// <summary>外部から渡された状態だけを描画し、入力を返す画面。</summary>
public sealed class GoStdioGame : Game
{
    private readonly GoStdioSession _session;
    private readonly Action _ready;
    private SpriteBatch? _batch;
    private GoInitialBoardRenderer? _renderer;
    private GoMatchEvaluationPanel? _analysisPanel;
    private bool _showAnalysis = true;
    private bool _reviewing;
    private MouseState _previousMouse;
    private KeyboardState _previousKeyboard;

    public GoStdioGame(GoStdioSession session, Action ready)
    {
        _session = session;
        _ready = ready;
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1080, PreferredBackBufferHeight = 900 };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Kifuwarabe Go - Local Match | Click: play, Tab: analysis, P: pass, R: resign, Esc: close";
        Window.KeyDown += OnReviewKeyDown;
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _renderer = new GoInitialBoardRenderer(GraphicsDevice);
        _analysisPanel = new GoMatchEvaluationPanel(GraphicsDevice);
        _ready();
    }

    protected override void Update(GameTime time)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        if (!_reviewing && _session.IsReviewing)
        {
            _reviewing = true;
            _showAnalysis = true;
            Window.Title = "Kifuwarabe Go - Kifu Review | Arrows: 1 / 10 moves, PgUp / PgDn: 50, Home / End: first / last";
        }
        if (_session.ShouldExit || keyboard.IsKeyDown(Keys.Escape)) Exit();
        else if (IsActive)
        {
            var viewport = GraphicsDevice.Viewport.Bounds;
            var click = mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
            var pointer = new Point(mouse.X, mouse.Y);
            bool Pressed(Keys key) => keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
            if (_reviewing && click && GoMatchEvaluationPanel.CloseBounds(viewport).Contains(pointer))
                Exit();
            else if (Pressed(Keys.Tab) ||
                (click && GoMatchEvaluationPanel.ToggleBounds(viewport, _reviewing).Contains(pointer)))
            {
                _showAnalysis = !_showAnalysis;
            }
            else if (!_reviewing)
            {
                if (click)
                {
                    var layout = GoMatchEvaluationPanel.Layout(viewport, _showAnalysis);
                    var geometry = GoInitialBoardRenderer.CreateGeometry(_session.Plan.BoardSize, layout.Board);
                    if (layout.Board.Contains(pointer) && geometry.TryGetIntersection(new GoBoardScreenPoint(mouse.X, mouse.Y), out var point))
                        _session.SubmitInput(MatchActionKind.PlayPoint, point.X, point.Y);
                }
                else if (Pressed(Keys.P)) _session.SubmitInput(MatchActionKind.Pass);
                else if (Pressed(Keys.R)) _session.SubmitInput(MatchActionKind.Resign);
            }
        }
        _previousMouse = mouse;
        _previousKeyboard = keyboard;
        base.Update(time);
    }

    private void OnReviewKeyDown(object? sender, InputKeyEventArgs input)
    {
        if (!_reviewing || !IsActive) return;
        var offset = input.Key switch
        {
            Keys.Home => int.MinValue,
            Keys.PageDown => -50,
            Keys.Down => -10,
            Keys.Left => -1,
            Keys.Right => 1,
            Keys.Up => 10,
            Keys.PageUp => 50,
            Keys.End => int.MaxValue,
            _ => 0,
        };
        if (offset != 0) _session.SeekReview(offset);
    }

    protected override void Draw(GameTime time)
    {
        GraphicsDevice.Clear(new Color(31, 37, 43));
        var viewport = GraphicsDevice.Viewport.Bounds;
        var layout = GoMatchEvaluationPanel.Layout(viewport, _showAnalysis);
        var display = _session.CaptureDisplay();
        var pointer = Mouse.GetState().Position;
        var toggle = GoMatchEvaluationPanel.ToggleBounds(viewport, _reviewing);
        _batch!.Begin(samplerState: SamplerState.PointClamp);
        _renderer!.Draw(_batch, display.Board, layout.Board);
        if (_showAnalysis)
            _analysisPanel!.Draw(_batch, layout.Panel,
                _reviewing ? _session.View.PlayedMoveCount : display.Board.PlayedMoveCount, display.Evaluations,
                _reviewing ? display.Board.PlayedMoveCount : null);
        _analysisPanel!.DrawButton(_batch, toggle, _showAnalysis ? "Hide analysis [Tab]" : "Show analysis [Tab]", toggle.Contains(pointer));
        if (_reviewing)
        {
            var close = GoMatchEvaluationPanel.CloseBounds(viewport);
            _analysisPanel.DrawButton(_batch, close, "Close", close.Contains(pointer));
        }
        _batch.End();
        base.Draw(time);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Window.KeyDown -= OnReviewKeyDown;
            _analysisPanel?.Dispose();
            _renderer?.Dispose();
            _batch?.Dispose();
        }
        base.Dispose(disposing);
    }
}
