namespace OasisGo.LocalMatch;

using GameOasis.Shared.EngineSelector;
using GameOasis.Shared.Gui.EngineSelector;
using GameOasis.Shared.Gui.TournamentRules;
using GameOasis.Shared.LocalApplications;
using GameOasis.Shared.TournamentRules;
using GameOasis.Shared.UniversalForms;
using KifuwarabeGo2026.Reference.MatchRunner.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StationeryUI.MonoGame;
using StationeryUI.Windows;
using OasisGo.TournamentRules;
using Button = StationeryUI.MonoGame.Controls.Button.Button;
using ButtonState = Microsoft.Xna.Framework.Input.ButtonState;
using Color = Microsoft.Xna.Framework.Color;
using Point = Microsoft.Xna.Framework.Point;
using Rectangle = Microsoft.Xna.Framework.Rectangle;
using Keys = Microsoft.Xna.Framework.Input.Keys;

internal sealed class GoMatchSetupGame : Game
{
    private readonly IReadOnlyList<GoMatchPlayer> _players;
    private GoMatchSettings _settings;
    private string _message;
    private readonly GoTournamentRulesFile _tournamentFile;
    private readonly WindowsClipboardService _clipboard = new();
    private ScreenCanvas? _canvas;
    private KfwStationeryDrawingTools? _drawing;
    private Texture2D? _fontTexture;
    private EngineSelectorController? _selector;
    private TournamentRuleController? _rules;
    private GoBoardSetupEditor? _boardEditor;
    private MouseState _previousMouse;
    private KeyboardState _previousKeyboard;
    private readonly PlayerSelectorRenderer _playerRenderer = new();
    private readonly Rectangle _black = new(400, 466, 1120, 86);
    private readonly Rectangle _white = new(400, 574, 1120, 86);
    private readonly Button _tournament = new(new Rectangle(1100, 250, 420, 60), "TOURNAMENT SELECT", .42f);
    private readonly Button _editBoard = new(new Rectangle(950, 820, 280, 64), "EDIT BOARD", .5f);
    private readonly Button _review = new(new Rectangle(650, 820, 270, 64), "KIFU REVIEW", .5f);
    private readonly Button _close = new(new Rectangle(400, 820, 220, 64), "CLOSE", .55f);
    private readonly Button _start = new(new Rectangle(1260, 820, 260, 64), "START", .55f);

    public GoMatchSettings? Accepted { get; private set; }
    public GoMatchSettings Settings => _settings;
    public GoStdioSession? ReviewSession { get; private set; }

    public GoMatchSetupGame(LocalApplicationRequest? request, GoMatchSettings settings, string? message, GoTournamentRulesFile tournamentFile)
    {
        _players = GoMatchPlayer.FromRequest(request);
        _settings = settings;
        _message = message ?? "";
        _tournamentFile = tournamentFile;
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720 };
        Window.Title = "Oasis Go - 囲碁ローカルマッチ";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        Window.TextInput += OnText;
    }

    protected override void LoadContent()
    {
        var surface = new ScreenCanvas(GraphicsDevice, CreateFont());
        _canvas = surface;
        _drawing = new KfwStationeryDrawingTools(surface, new WindowsTextRasterizer(),
            (center, radius, black) => surface.DrawCircle(center, radius,
                black ? new Color(20, 24, 28) : new Color(235, 235, 228)));
    }

    protected override void Update(GameTime time)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        if (_rules is not null) _rules.UpdateKeyboard(keyboard, time, _clipboard, IsActive);
        else if (IsActive && keyboard.IsKeyDown(Keys.Escape) && _previousKeyboard.IsKeyUp(Keys.Escape))
        {
            if (_selector is not null) _selector = null;
            else if (_boardEditor is not null) CloseBoardEditor();
            else Exit();
        }
        if (IsActive && mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released)
        {
            var pointer = _drawing!.ToVirtualPoint(mouse.Position);
            try
            {
                if (_rules is not null) _rules.Click(pointer, _drawing);
                else if (_boardEditor is not null)
                {
                    _boardEditor.Click(pointer);
                    if (_boardEditor.Accepted is { } position) _settings = _settings with { InitialPosition = position };
                    if (_boardEditor.Closed) CloseBoardEditor();
                }
                else if (_selector is not null) _selector.Click(pointer);
                else if (_black.Contains(pointer)) OpenPlayer(true);
                else if (_white.Contains(pointer)) OpenPlayer(false);
                else if (_tournament.IsHit(pointer)) OpenTournament();
                else if (_editBoard.IsHit(pointer)) _boardEditor = new(GraphicsDevice, _settings.InitialPosition);
                else if (_review.IsHit(pointer)) OpenReview();
                else if (_close.IsHit(pointer)) Exit();
                else if (_start.IsHit(pointer) && _settings.Black.CanSelect && _settings.White.CanSelect)
                {
                    Accepted = _settings;
                    Exit();
                }
            }
            catch (Exception error) when (error is not OutOfMemoryException) { _message = error.Message; }
        }
        _previousKeyboard = keyboard;
        _previousMouse = mouse;
        base.Update(time);
    }

    private void OnText(object? sender, TextInputEventArgs input) => _rules?.InputCharacter(input.Character);

    private void OpenReview()
    {
        var fallback = GoRecordPreferencesStore.OpenDefault().Current.SgfSaveDirectory;
        var directory = GoRecordArchive.Folders("local-app:io.github.muzudho.oasisgo.local-match", fallback).FirstOrDefault(Directory.Exists) ?? fallback;
        var owner = new DialogOwner(Window.Handle);
        var result = new TaskCompletionSource<string?>();
        // The native file dialog requires an STA thread, while the MonoGame host may be MTA.
        var thread = new Thread(() =>
        {
            try
            {
                using var dialog = new System.Windows.Forms.OpenFileDialog
                {
                    Filter = "SGF files (*.sgf)|*.sgf|All files (*.*)|*.*",
                    DefaultExt = "sgf",
                    CheckFileExists = true,
                    InitialDirectory = Directory.Exists(directory) ? directory : "",
                    Title = "Load SGF game record",
                };
                result.SetResult(dialog.ShowDialog(owner) == System.Windows.Forms.DialogResult.OK ? dialog.FileName : null);
            }
            catch (Exception error) { result.SetException(error); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var path = result.Task.GetAwaiter().GetResult();
        thread.Join();
        if (path is null) return;
        ReviewSession = GoStdioSession.CreateReview(GoRecordArchive.Read(path));
        Exit();
    }

    private sealed record DialogOwner(IntPtr Handle) : System.Windows.Forms.IWin32Window;

    private void OpenTournament()
    {
        var catalog = _tournamentFile.CreateCatalog();
        var controller = new TournamentRuleController(new TournamentRuleSession(catalog, _settings.Rule.Id));
        controller.Accepted += entry =>
        {
            var selected = GoTournamentRuleCatalog.FromEntry(entry);
            if (selected.Rule != GoRuleKind.Chinese)
            {
                controller.Session.Message = "この対局ホストは現在、中国ルールに対応しています。";
                return;
            }
            var boardChanged = selected.BoardSize != _settings.BoardSize && _settings.InitialPosition.SetupStones.Count > 0;
            _settings = _settings.WithRule(selected);
            _message = boardChanged ? "盤サイズの変更に伴い、初期配置をクリアしました。" : "";
            _rules = null;
        };
        controller.Closed += () =>
        {
            var current = _tournamentFile.Load().FirstOrDefault(rule => rule.Id == _settings.Rule.Id && rule.Rule == GoRuleKind.Chinese);
            if (current is not null) _settings = _settings.WithRule(current);
            _rules = null;
        };
        controller.StorageRequested += path => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        _rules = controller;
    }

    private void CloseBoardEditor()
    {
        _boardEditor?.Dispose();
        _boardEditor = null;
    }

    private void OpenPlayer(bool black)
    {
        var form = new FormDefinition(1, "go-local-player", [new("Executable", "EXECUTABLE", "string"),
            new("Directory", "DIRECTORY", "string"), new("Arguments", "ARGUMENTS", "string")]);
        var entries = _players.Select((player, index) => new EngineSelectorEntry(index.ToString(), player.Name,
            player.Engine is null ? "Human" : !File.Exists(player.Engine.Executable) ? "Executable missing" :
            player.Engine.ConfirmedProtocols.Count == 0 ? "GTP unconfirmed" : player.CanSelect ? "GTP confirmed" : "Different protocol",
            player.CanSelect, form, new Dictionary<string, string>
            {
                ["Executable"] = player.Engine?.Executable ?? "",
                ["Directory"] = player.Engine?.WorkingDirectory ?? "",
                ["Arguments"] = player.Engine?.Arguments ?? "",
            })).ToArray();
        var current = black ? _settings.Black : _settings.White;
        var selected = Array.FindIndex(_players.ToArray(), player => player.Id == current.Id);
        var session = new EngineSelectorSession { CanManage = false, InspectUnavailable = true,
            Title = black ? "SELECT BLACK PLAYER" : "SELECT WHITE PLAYER" };
        session.Synchronize(entries, selected, Math.Max(0, selected) / EngineSelectorSession.PageSize);
        var controller = new EngineSelectorController(session);
        controller.Accepted += entry =>
        {
            var player = _players[int.Parse(entry.Id)];
            _settings = black ? _settings with { Black = player } : _settings with { White = player };
            _selector = null;
        };
        controller.Closed += () => _selector = null;
        _selector = controller;
    }

    protected override void Draw(GameTime time)
    {
        GraphicsDevice.Clear(new Color(15, 23, 28));
        var draw = _drawing!;
        if (_rules is not null)
        {
            _rules.Draw(draw, Mouse.GetState().Position);
            base.Draw(time);
            return;
        }
        var pointer = draw.ToVirtualPoint(Mouse.GetState().Position);
        draw.Begin();
        if (_boardEditor is not null) _boardEditor.Draw(draw, _canvas!.SpriteBatch, pointer);
        else if (_selector is not null) EngineSelectorScreen.Draw(draw, _selector.Session, pointer);
        else
        {
            draw.DrawDynamicText("囲碁ローカルマッチ", new Rectangle(400, 110, 1120, 80), Color.White, .8f);
            draw.DrawDynamicText(_settings.Rule.DisplayName, new Rectangle(400, 250, 650, 60), Color.White, .55f);
            draw.DrawDynamicText($"中国ルール / {_settings.BoardSize} × {_settings.BoardSize} / コミ {_settings.Rule.Komi:0.0}", new Rectangle(400, 320, 1120, 40), Color.White, .5f);
            draw.DrawDynamicText($"持ち時間 {_settings.Rule.MainTime} / 上限 {(_settings.Rule.MoveLimit > 0 ? _settings.Rule.MoveLimit.ToString() : "なし")} 手", new Rectangle(400, 365, 1120, 40), Color.White, .45f);
            draw.DrawDynamicText("PLAYERS", new Rectangle(400, 420, 1120, 40), new Color(142, 220, 191), .45f);
            _playerRenderer.DrawEntryField(draw, new(_black, "BLACK", _settings.Black.Name, IsComputer: _settings.Black.IsComputer), pointer, true);
            _playerRenderer.DrawEntryField(draw, new(_white, "WHITE", _settings.White.Name, IsComputer: _settings.White.IsComputer), pointer, false);
            draw.DrawDynamicText($"初期配置 {_settings.InitialPosition.SetupStones.Count} 石 / 手番 {(_settings.InitialPosition.StartingTurn == KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.Black ? "黒" : "白")}", new Rectangle(400, 668, 1120, 42), Color.White, .46f);
            draw.DrawDynamicText(_message, new Rectangle(400, 718, 1120, 62), Color.White, .42f);
            _start.IsEnabled = _settings.Black.CanSelect && _settings.White.CanSelect;
            foreach (var button in new[] { _tournament, _review, _editBoard, _close, _start }) button.Draw(pointer, draw);
        }
        draw.End();
        base.Draw(time);
    }

    private SpriteFont CreateFont()
    {
        using var bitmap = new System.Drawing.Bitmap(1024, 384);
        using var graphics = System.Drawing.Graphics.FromImage(bitmap);
        using var font = new System.Drawing.Font("Meiryo", 38, System.Drawing.GraphicsUnit.Pixel);
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var bounds = new List<Rectangle>();
        var crop = new List<Rectangle>();
        var characters = new List<char>();
        var kerning = new List<Vector3>();
        for (var code = 32; code <= 126; code++)
        {
            var index = code - 32;
            var x = index % 16 * 64;
            var y = index / 16 * 64;
            var text = ((char)code).ToString();
            var width = Math.Min(63, (int)Math.Ceiling(graphics.MeasureString(text, font).Width));
            graphics.DrawString(text, font, System.Drawing.Brushes.White, x, y);
            bounds.Add(new(x, y, width, 64));
            crop.Add(new(0, 0, width, 64));
            characters.Add((char)code);
            kerning.Add(new(0, width, 0));
        }
        _fontTexture = new Texture2D(GraphicsDevice, bitmap.Width, bitmap.Height);
        var pixels = new Color[bitmap.Width * bitmap.Height];
        for (var y = 0; y < bitmap.Height; y++)
        for (var x = 0; x < bitmap.Width; x++)
        {
            var pixel = bitmap.GetPixel(x, y);
            pixels[y * bitmap.Width + x] = Color.FromNonPremultiplied(pixel.R, pixel.G, pixel.B, pixel.A);
        }
        _fontTexture.SetData(pixels);
        return new(_fontTexture, bounds, crop, characters, 64, 0, kerning, '?');
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Window.TextInput -= OnText;
            CloseBoardEditor();
            _drawing?.Dispose();
            _canvas?.Dispose();
            _fontTexture?.Dispose();
        }
        base.Dispose(disposing);
    }
}
