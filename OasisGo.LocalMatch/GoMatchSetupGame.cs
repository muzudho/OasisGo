namespace OasisGo.LocalMatch;

using GameOasis.Shared.EngineSelector;
using GameOasis.Shared.Gui.EngineSelector;
using GameOasis.Shared.LocalApplications;
using GameOasis.Shared.UniversalForms;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StationeryUI.MonoGame;
using StationeryUI.Windows;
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
    private readonly string _message;
    private ScreenCanvas? _canvas;
    private KfwStationeryDrawingTools? _drawing;
    private Texture2D? _fontTexture;
    private EngineSelectorController? _selector;
    private MouseState _previousMouse;
    private KeyboardState _previousKeyboard;
    private readonly PlayerSelectorRenderer _playerRenderer = new();
    private readonly Rectangle _black = new(400, 466, 1120, 86);
    private readonly Rectangle _white = new(400, 574, 1120, 86);
    private readonly Button _size = new(new Rectangle(1100, 250, 420, 60), "CHANGE", .5f);
    private readonly Button _komiMinus = new(new Rectangle(1110, 336, 120, 60), "-", .6f);
    private readonly Button _komiPlus = new(new Rectangle(1400, 336, 120, 60), "+", .6f);
    private readonly Button _close = new(new Rectangle(400, 820, 220, 64), "CLOSE", .55f);
    private readonly Button _start = new(new Rectangle(1260, 820, 260, 64), "START", .55f);

    public GoMatchSettings? Accepted { get; private set; }

    public GoMatchSetupGame(LocalApplicationRequest? request, GoMatchSettings settings, string? message)
    {
        _players = GoMatchPlayer.FromRequest(request);
        _settings = settings;
        _message = message ?? "";
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720 };
        Window.Title = "Oasis Go - 囲碁ローカルマッチ";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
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
        if (IsActive && keyboard.IsKeyDown(Keys.Escape) && _previousKeyboard.IsKeyUp(Keys.Escape))
        {
            if (_selector is not null) _selector = null;
            else Exit();
        }
        if (IsActive && mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released)
        {
            var pointer = _drawing!.ToVirtualPoint(mouse.Position);
            if (_selector is not null) _selector.Click(pointer);
            else if (_black.Contains(pointer)) OpenPlayer(true);
            else if (_white.Contains(pointer)) OpenPlayer(false);
            else if (_size.IsHit(pointer)) _settings = _settings with { BoardSize = _settings.BoardSize switch { 9 => 13, 13 => 19, _ => 9 } };
            else if (_komiMinus.IsHit(pointer)) _settings = _settings with { Komi = Math.Max(-99.5m, _settings.Komi - .5m) };
            else if (_komiPlus.IsHit(pointer)) _settings = _settings with { Komi = Math.Min(99.5m, _settings.Komi + .5m) };
            else if (_close.IsHit(pointer)) Exit();
            else if (_start.IsHit(pointer) && _settings.Black.CanSelect && _settings.White.CanSelect)
            {
                Accepted = _settings;
                Exit();
            }
        }
        _previousKeyboard = keyboard;
        _previousMouse = mouse;
        base.Update(time);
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
        var pointer = draw.ToVirtualPoint(Mouse.GetState().Position);
        draw.Begin();
        if (_selector is not null) EngineSelectorScreen.Draw(draw, _selector.Session, pointer);
        else
        {
            draw.DrawDynamicText("囲碁ローカルマッチ", new Rectangle(400, 110, 1120, 80), Color.White, .8f);
            draw.DrawDynamicText($"中国ルール / {_settings.BoardSize} × {_settings.BoardSize}", new Rectangle(400, 250, 650, 60), Color.White, .55f);
            draw.DrawDynamicText("コミ", new Rectangle(400, 336, 650, 60), Color.White, .55f);
            draw.DrawDynamicText($"{_settings.Komi:0.0}", new Rectangle(1250, 336, 130, 60), Color.White, .55f);
            draw.DrawDynamicText("PLAYERS", new Rectangle(400, 420, 1120, 40), new Color(142, 220, 191), .45f);
            _playerRenderer.DrawEntryField(draw, new(_black, "BLACK", _settings.Black.Name, IsComputer: _settings.Black.IsComputer), pointer, true);
            _playerRenderer.DrawEntryField(draw, new(_white, "WHITE", _settings.White.Name, IsComputer: _settings.White.IsComputer), pointer, false);
            draw.DrawDynamicText(_message, new Rectangle(400, 718, 1120, 62), Color.White, .42f);
            _start.IsEnabled = _settings.Black.CanSelect && _settings.White.CanSelect;
            foreach (var button in new[] { _size, _komiMinus, _komiPlus, _close, _start }) button.Draw(pointer, draw);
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
            _drawing?.Dispose();
            _canvas?.Dispose();
            _fontTexture?.Dispose();
        }
        base.Dispose(disposing);
    }
}
