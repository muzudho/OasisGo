namespace KifuwarabeGo2026.Reference.MatchRunner.Go;

using System.Globalization;
using System.Text.Json;
using KifuwarabeGo2026.FormalAdapter.Gtp.Client;
using KifuwarabeGo2026.FormalAdapter.Gtp.Protocol;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go;
using KifuwarabeGo2026.Reference.PlayRoomEngine.Go.Match;
using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.Capabilities;
using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.Engines;
using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.InitialPosition;
using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.Integration;

public enum GoLocalMatchActionKind { Play, Pass, Resign }

public sealed record GoLocalMatchAction(GoLocalMatchActionKind Kind, GoStone Stone, GoPoint? Point = null,
    CgosGtpMoveAnalysis? Analysis = null);

/// <summary>公開起動PlanのGTP接続を対局進行役と従来のファイル起動Hostで共用します。</summary>
public sealed class GoLocalMatchGtpController : IAsyncDisposable
{
    private readonly GoPlayRoomLaunchPlan _plan;
    private readonly Dictionary<GoStone, GtpEngineClient> _engines = [];
    private readonly Dictionary<GoStone, IReadOnlyDictionary<string, string>> _recordOptions = [];
    public IReadOnlyDictionary<string, string>? RecordOptions(GoStone stone) => _recordOptions.GetValueOrDefault(stone);
    private readonly bool _collectAnalysis;
    private readonly string _appId;
    private readonly TimeSpan _commandTimeout;
    private readonly HashSet<GoStone> _analysisEngines = [];

    public GoLocalMatchGtpController(GoPlayRoomLaunchPlan plan, bool collectAnalysis = false, string appId = "play", TimeSpan? commandTimeout = null)
    {
        _plan = plan;
        _collectAnalysis = collectAnalysis;
        _appId = appId;
        _commandTimeout = commandTimeout ?? TimeSpan.FromSeconds(10);
    }

    public bool HasEngine(GoStone stone) => _engines.ContainsKey(stone);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        foreach (var connection in _plan.PlayerConnections)
        {
            var stone = GoLocalMatchSession.RoleStone(connection.RoleId);
            if (stone is null || _engines.ContainsKey(stone.Value)) continue;
            var engine = new GtpEngineClient(new GtpEngineSettings(
                connection.DisplayName,
                connection.ExecutablePath,
                connection.WorkingDirectory,
                connection.Arguments,
                connection.EnableGtpLog,
                stone == GoStone.Black ? "[black-play-room]" : "[white-play-room]",
                ReadOptions(connection),
                _appId,
                "player"), _commandTimeout);
            _engines.Add(stone.Value, engine);
            await engine.StartAsync(cancellationToken);
            if (_collectAnalysis)
            {
                var supportsAnalysis = await engine.SendCommandAsync("known_command cgos-genmove_analyze", cancellationToken);
                if (supportsAnalysis.IsSuccess && supportsAnalysis.Payload.Trim().Equals("true", StringComparison.OrdinalIgnoreCase))
                    _analysisEngines.Add(stone.Value);
            }
            if (_plan.SetupStones.Count == 0 && _plan.StartingPlayer == GoStone.Black)
            {
                await engine.SendCommandExpectSuccessAsync($"boardsize {_plan.BoardSize}", cancellationToken);
                await engine.SendCommandExpectSuccessAsync("clear_board", cancellationToken);
                await engine.SendCommandExpectSuccessAsync($"komi {_plan.Komi.ToString(CultureInfo.InvariantCulture)}", cancellationToken);
            }
            else
            {
                var request = new InitialPositionRequest(_plan.BoardSize, _plan.Komi, _plan.StartingPlayer,
                    _plan.SetupStones.Select(stone => new MatchSetupStone(stone.Stone, stone.Point)));
                var capabilities = await new GtpCapabilityProbe().ProbeInitialPositionAsync(new GtpEngineClientCommandSession(engine), cancellationToken);
                var profile = BuiltInGtpProfiles.Resolve(capabilities, connection.InitialPositionProfileId);
                var result = await new InitialPositionConcierge().ExecuteAsync(new GtpInitialPositionExecutionHost(engine), request,
                    capabilities, profile, cancellationToken: cancellationToken);
                if (!result.IsVerified)
                    throw new InvalidOperationException($"{connection.DisplayName}: 初期局面をエンジンに正しく設定できたか確認できませんでした。");
            }
            // A switching wrapper selects the actual child on the first board command.
            _recordOptions[stone.Value] = await engine.ReadRecordOptionsAsync(cancellationToken);
        }
    }

    public async Task<GoLocalMatchAction> PlayHumanAsync(
        GoStone stone,
        GoPoint point,
        CancellationToken cancellationToken = default)
    {
        await SendToAllAsync($"play {Color(stone)} {Vertex(point, _plan.BoardSize)}", cancellationToken);
        return new(GoLocalMatchActionKind.Play, stone, point);
    }

    public async Task<GoLocalMatchAction> PassHumanAsync(
        GoStone stone,
        CancellationToken cancellationToken = default)
    {
        await SendToAllAsync($"play {Color(stone)} pass", cancellationToken);
        return new(GoLocalMatchActionKind.Pass, stone);
    }

    public async Task<GoLocalMatchAction> GenerateMoveAsync(
        GoStone stone,
        CancellationToken cancellationToken = default)
    {
        if (!_engines.TryGetValue(stone, out var engine))
            throw new InvalidOperationException($"No GTP Player Engine is connected for {stone}.");
        var includeAnalysis = _analysisEngines.Contains(stone);
        var command = includeAnalysis ? "cgos-genmove_analyze" : "genmove";
        var response = await engine.SendCommandAsync($"{command} {Color(stone)}", cancellationToken);
        response.ThrowIfError(command);
        var (move, analysisJson) = includeAnalysis
            ? CgosGtpMoveAnalysisParser.ParseResponse(response.Payload)
            : (response.Payload.Trim(), null);
        var action = move.Equals("pass", StringComparison.OrdinalIgnoreCase)
            ? new GoLocalMatchAction(GoLocalMatchActionKind.Pass, stone)
            : move.Equals("resign", StringComparison.OrdinalIgnoreCase)
                ? new GoLocalMatchAction(GoLocalMatchActionKind.Resign, stone)
                : TryParseVertex(move, _plan.BoardSize, out var point)
                    ? new GoLocalMatchAction(GoLocalMatchActionKind.Play, stone, point)
                    : throw new InvalidOperationException($"GTP returned invalid vertex '{move}'.");

        var synchronizationCommand = action.Kind switch
        {
            GoLocalMatchActionKind.Play => $"play {Color(stone)} {Vertex(action.Point!.Value, _plan.BoardSize)}",
            GoLocalMatchActionKind.Pass => $"play {Color(stone)} pass",
            _ => null,
        };
        if (synchronizationCommand is not null)
            await SendToAllExceptAsync(stone, synchronizationCommand, cancellationToken);
        return action with { Analysis = CgosGtpMoveAnalysisParser.Parse(analysisJson, move) };
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var engine in _engines.Values)
            await engine.DisposeAsync();
        _engines.Clear();
        _analysisEngines.Clear();
    }

    private async Task SendToAllAsync(string command, CancellationToken cancellationToken)
    {
        foreach (var engine in _engines.Values)
            await engine.SendCommandExpectSuccessAsync(command, cancellationToken);
    }

    private async Task SendToAllExceptAsync(GoStone excluded, string command, CancellationToken cancellationToken)
    {
        foreach (var pair in _engines)
            if (pair.Key != excluded)
                await pair.Value.SendCommandExpectSuccessAsync(command, cancellationToken);
    }

    internal static IReadOnlyDictionary<string, string> ReadOptions(GoPlayerConnectionPlan connection)
    {
        if (connection.EngineOptions is null) return new Dictionary<string, string>();
        using var document = JsonDocument.Parse(connection.EngineOptions.Content);
        return document.RootElement.ValueKind == JsonValueKind.Object
            ? document.RootElement.EnumerateObject().ToDictionary(
                property => property.Name,
                property => property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString() ?? ""
                    : property.Value.ToString(),
                StringComparer.Ordinal)
            : new Dictionary<string, string>();
    }

    public static string Vertex(GoPoint point, int boardSize)
    {
        var column = point.X >= 8 ? point.X + 1 : point.X;
        return $"{(char)('A' + column)}{boardSize - point.Y}";
    }

    public static bool TryParseVertex(string vertex, int boardSize, out GoPoint point)
    {
        point = default;
        if (vertex.Length < 2) return false;
        var column = char.ToUpperInvariant(vertex[0]);
        if (column is < 'A' or > 'T' || column == 'I') return false;
        var x = column - 'A' - (column > 'I' ? 1 : 0);
        if (!int.TryParse(vertex[1..], NumberStyles.None, CultureInfo.InvariantCulture, out var row)) return false;
        var y = boardSize - row;
        if (x < 0 || x >= boardSize || y < 0 || y >= boardSize) return false;
        point = new GoPoint(x, y);
        return true;
    }

    private static string Color(GoStone stone) => stone == GoStone.Black ? "black" : "white";
}
