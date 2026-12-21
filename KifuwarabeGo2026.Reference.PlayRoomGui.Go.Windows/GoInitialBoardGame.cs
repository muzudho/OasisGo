namespace KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows;

using KifuwarabeGo2026.Reference.PlayRoomGui.Go;
using KifuwarabeGo2026.Reference.MatchRunner.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go.MonoGame;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Casual.Ponnuki;
using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

/// <summary>保存済み起動Planの初期盤面を表示する、囲碁Play Room専用の最小画面ループです。</summary>
public sealed class GoInitialBoardGame : Game
{
    private readonly GoPlayRoomLaunchPlan _plan;
    private readonly GoLocalMatchSession _session;
    private readonly GoLocalMatchGtpController _gtp;
    private readonly PonnukiProviderGameSession? _provider;
    private readonly GoGameRecord? _record;
    private Task<PonnukiMoveResult?>? _providerMoveTask;
    private readonly CancellationTokenSource _cancellation = new();
    private SpriteBatch? _spriteBatch;
    private GoInitialBoardRenderer? _renderer;
    private GoMatchEvaluationPanel? _controls;
    private Task? _initializationTask;
    private bool _initialized;
    private bool _engineFailed;
    private Task<GoLocalMatchAction>? _actionTask;
    private MouseState _previousMouse;
    private KeyboardState _previousKeyboard;
    private string _status = "STARTING";

    public GoInitialBoardGame(GoPlayRoomLaunchPlan plan, PonnukiProviderGameSession? provider = null, GoGameRecord? record = null)
    {
        _plan = plan ?? throw new ArgumentNullException(nameof(plan));
        _session = new GoLocalMatchSession(plan);
        _provider = provider;
        _record = record;
        _gtp = provider is null ? new GoLocalMatchGtpController(plan) :
            new GoLocalMatchGtpController(plan, collectAnalysis: true, appId: "ponnuki", commandTimeout: TimeSpan.FromSeconds(75));
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1080,
            PreferredBackBufferHeight = 1080,
            SynchronizeWithVerticalRetrace = true,
        };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        UpdateWindowTitle();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _renderer = new GoInitialBoardRenderer(GraphicsDevice);
        if (_provider is not null) _controls = new GoMatchEvaluationPanel(GraphicsDevice);
        _initializationTask = _gtp.InitializeAsync(_cancellation.Token);
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        var viewport = GraphicsDevice.Viewport.Bounds;
        var clicked = IsActive && mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
        if (keyboard.IsKeyDown(Keys.Escape) || (_provider is not null && clicked && CloseBounds(viewport).Contains(mouse.Position)))
        { Exit(); return; }

        CompleteInitialization();
        CompleteAction();
        CompleteProviderMove();
        if (_initialized && !_engineFailed &&
            _actionTask is null && _providerMoveTask is null && !_session.IsGameOver)
        {
            if (_session.IsComputerTurn)
            {
                _status = $"{_session.CurrentTurn} ENGINE THINKING";
                _actionTask = _gtp.GenerateMoveAsync(_session.CurrentTurn, _cancellation.Token);
            }
            else if (IsActive && _provider is not null && (clicked && ResignBounds(viewport).Contains(mouse.Position) ||
                keyboard.IsKeyDown(Keys.R) && _previousKeyboard.IsKeyUp(Keys.R)))
            {
                _actionTask = Task.FromResult(new GoLocalMatchAction(GoLocalMatchActionKind.Resign, _session.CurrentTurn));
            }
            else if (IsActive && (keyboard.IsKeyDown(Keys.P) && _previousKeyboard.IsKeyUp(Keys.P) ||
                _provider is not null && clicked && PassBounds(viewport).Contains(mouse.Position)))
            {
                _status = $"{_session.CurrentTurn} PASS";
                _actionTask = _gtp.PassHumanAsync(_session.CurrentTurn, _cancellation.Token);
            }
            else if (clicked)
            {
                var geometry = GoInitialBoardRenderer.CreateGeometry(_session.Plan.BoardSize, BoardBounds(viewport));
                if (geometry.TryGetIntersection(new GoBoardScreenPoint(mouse.X, mouse.Y), out var point) && _session.CanPlay(point))
                {
                    _status = $"PLAYING {GoLocalMatchGtpController.Vertex(point, _session.Plan.BoardSize)}";
                    _actionTask = _gtp.PlayHumanAsync(_session.CurrentTurn, point, _cancellation.Token);
                }
            }
        }
        _previousMouse = mouse;
        _previousKeyboard = keyboard;
        UpdateWindowTitle();
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(31, 37, 43));
        var viewport = GraphicsDevice.Viewport.Bounds;
        _spriteBatch!.Begin(samplerState: SamplerState.LinearClamp);
        _renderer!.Draw(_spriteBatch, _session.CaptureViewState(), BoardBounds(viewport));
        if (_controls is not null)
        {
            var pointer = Mouse.GetState().Position;
            _controls.DrawButton(_spriteBatch, CloseBounds(viewport), "Close", CloseBounds(viewport).Contains(pointer));
            if (!(_session.IsGameOver || _engineFailed || _session.IsComputerTurn || !_initialized))
            {
                _controls.DrawButton(_spriteBatch, PassBounds(viewport), "Pass", PassBounds(viewport).Contains(pointer));
                _controls.DrawButton(_spriteBatch, ResignBounds(viewport), "Resign", ResignBounds(viewport).Contains(pointer));
            }
            _controls.DrawButton(_spriteBatch, new Rectangle(314, 10, Math.Max(0, viewport.Width - 326), 34),
                $"CAPTURES  B {_session.BlackCaptures}  W {_session.WhiteCaptures}  |  MOVE {_session.PlayedMoveCount}", false);
        }
        _spriteBatch.End();
        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cancellation.Cancel();
            try
            {
                var pending = new Task?[] { _initializationTask, _actionTask, _providerMoveTask }.Where(task => task is not null).Cast<Task>().ToArray();
                if (pending.Length > 0) Task.WhenAll(pending).GetAwaiter().GetResult();
            }
            catch { }
            try { _gtp.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
            catch { }
            _cancellation.Dispose();
            _renderer?.Dispose();
            _controls?.Dispose();
            _spriteBatch?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void CompleteInitialization()
    {
        var task = _initializationTask;
        if (task is null || !task.IsCompleted) return;
        _initializationTask = null;
        if (task.IsCompletedSuccessfully)
        {
            _initialized = true;
            _status = _session.IsComputerTurn ? $"{_session.CurrentTurn} ENGINE READY" : $"{_session.CurrentTurn} TO PLAY";
        }
        else
        {
            _engineFailed = true;
            _status = "ENGINE ERROR: " + (task.Exception?.GetBaseException().Message ?? "Initialization was cancelled.");
        }
    }

    private void CompleteAction()
    {
        var task = _actionTask;
        if (task is null || !task.IsCompleted) return;
        _actionTask = null;
        if (!task.IsCompletedSuccessfully)
        {
            _engineFailed = true;
            _status = "ENGINE ERROR: " + (task.Exception?.GetBaseException().Message ?? "The move was cancelled.");
            return;
        }

        var action = task.Result;
        var applied = action.Stone == _session.CurrentTurn && action.Kind switch
        {
            GoLocalMatchActionKind.Play when action.Point is { } point => _session.TryPlay(point),
            GoLocalMatchActionKind.Pass => _session.Pass(),
            GoLocalMatchActionKind.Resign => _session.Resign(action.Stone),
            _ => false,
        };
        _status = applied
            ? _session.IsGameOver ? _session.GameOverReason : $"{_session.CurrentTurn} TO PLAY"
            : "MOVE ERROR: The action was not legal in the Play Room state.";
        if (!applied) _engineFailed = true;
        else if (_record is not null && _provider is not null)
        {
            if (action.Kind == GoLocalMatchActionKind.Resign)
            {
                _record.Result = action.Stone == GoStone.Black ? "W+R" : "B+R";
                SavePonnukiRecord();
            }
            else
            {
                var analysis = action.Analysis is { } value ? new GoMoveAnalysis(value.WinRate, value.PrincipalVariation, value.Score, value.Visits) : null;
                _record.Moves.Add(new(action.Stone, action.Point, analysis: analysis));
                _providerMoveTask = _provider.ObserveMovesAsync(_record);
                _status = "CHECKING PONNUKI RESULT";
            }
        }
    }

    private void CompleteProviderMove()
    {
        if (_providerMoveTask is not { IsCompleted: true } task) return;
        _providerMoveTask = null;
        try
        {
            if (task.GetAwaiter().GetResult() is { } result)
            {
                _session.CompleteFromAppProvider(result.WinnerStone, result.Reason);
                _record!.Result = result.WinnerStone switch { GoStone.Black => "B+App", GoStone.White => "W+App", _ => "0" };
                _status = string.IsNullOrWhiteSpace(result.Reason) ? $"{result.Winner} APP COMPLETED" : $"{result.Winner} {result.Reason}".Trim();
                SavePonnukiRecord();
            }
            else if (_session.IsGameOver)
            {
                _status = _session.GameOverReason;
                SavePonnukiRecord();
            }
            else _status = $"{_session.CurrentTurn} TO PLAY";
        }
        catch (Exception error)
        {
            _engineFailed = true;
            _status = "PROVIDER ERROR: " + error.Message;
        }
    }

    private void SavePonnukiRecord()
    {
        var preferences = GoRecordPreferencesStore.OpenDefault().Current;
        if (!preferences.IsSgfAutoSaveEnabled || _record is null) return;
        _record.GameComment = global::GameOasis.Shared.GameRecords.RecordEngineOptions.AppendComment(
            global::GameOasis.Shared.GameRecords.RecordEngineOptions.Comment("black", _gtp.RecordOptions(GoStone.Black)),
            global::GameOasis.Shared.GameRecords.RecordEngineOptions.Comment("white", _gtp.RecordOptions(GoStone.White)));
        var file = $"ponnuki-{DateTime.Now:yyyyMMdd-HHmmss}-{_plan.RequestId}.sgf";
        var path = GoRecordArchive.TrySave("builtin.oasis-go.local-match", preferences.SgfSaveDirectory, file, _record);
        _status += path is null ? " | SGF SAVE FAILED" : " | SGF SAVED";
    }

    private void UpdateWindowTitle() =>
        Window.Title = $"{(_provider is null ? "Oasis Go" : "Oasis Go - Ponnuki")} - {_plan.BoardSize}x{_plan.BoardSize} | {_status} | Click: play, P: pass, Esc: close";

    private Rectangle BoardBounds(Rectangle viewport) => _provider is null ? viewport : GoMatchEvaluationPanel.Layout(viewport, false).Board;
    private static Rectangle CloseBounds(Rectangle viewport) => GoMatchEvaluationPanel.CloseBounds(viewport);
    private static Rectangle PassBounds(Rectangle viewport) => new(viewport.X + 106, viewport.Y + 10, 88, 34);
    private static Rectangle ResignBounds(Rectangle viewport) => new(viewport.X + 204, viewport.Y + 10, 100, 34);
}
