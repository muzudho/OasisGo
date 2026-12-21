namespace KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Casual.Ponnuki;

using KifuwarabeGo2026.FormalAdapter.Gtp.Client;
using KifuwarabeGo2026.FormalAdapter.Gtp.Go;
using KifuwarabeGo2026.FormalAdapter.Gtp.Options;
using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using System.Text.Json;

/// <summary>Provider protocol used by both the legacy GUI and independent Go applications.</summary>
public static class PonnukiProviderProtocol
{
    public sealed record GameSettingsEvaluation(IReadOnlyList<GtpOptionSchemaDefinition>? Options,
        IReadOnlyDictionary<string, string> Values, IReadOnlyList<GtpOptionAdjustment> Adjustments);

    public static async Task<IReadOnlyList<GtpOptionSchemaDefinition>> GetGameSettingSpecsAsync(GtpEngineSettings settings)
    {
        await using var client = new GtpEngineClient(settings, TimeSpan.FromSeconds(10));
        await client.StartAsync();
        var response = await client.SendCommandAsync("kfw-describe-options ponnuki provider");
        response.ThrowIfError("kfw-describe-options ponnuki provider");
        var schema = GtpOptionSchemaDocument.Parse(response.Payload);
        if (schema.Version != 1 || !schema.App.Equals("ponnuki", StringComparison.OrdinalIgnoreCase) ||
            !schema.Role.Equals("provider", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The App Provider returned an incompatible option schema.");
        return schema.Options;
    }

    public static async Task<GameSettingsEvaluation> EvaluateGameSettingsAsync(GtpEngineSettings settings,
        IReadOnlyDictionary<string, string> tentativeValues)
    {
        await using var client = new GtpEngineClient(settings, TimeSpan.FromSeconds(10));
        await client.StartAsync();
        var knownResponse = await client.SendCommandAsync("known_command kfw-evaluate-options");
        if (!knownResponse.IsSuccess || !knownResponse.Payload.Trim().Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            var legacyValues = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["BoardSize"] = "9",
                ["InitialMoveCount"] = Math.Clamp(int.TryParse(tentativeValues.GetValueOrDefault("InitialMoveCount"), out var count) ? count : 20, 0, 20).ToString(),
                ["RandomSeed"] = tentativeValues.GetValueOrDefault("RandomSeed", "0"),
            };
            return new GameSettingsEvaluation(null, legacyValues, []);
        }

        var typedValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var pair in tentativeValues)
        {
            if (pair.Key is "BoardSize" or "InitialMoveCount" or "RandomSeed" && int.TryParse(pair.Value, out var integerValue))
                typedValues[pair.Key] = integerValue;
        }
        var request = JsonSerializer.Serialize(new { version = 1, values = typedValues });
        const string command = "kfw-evaluate-options ponnuki provider";
        var response = await client.SendCommandAsync(command + " " + request);
        response.ThrowIfError(command);
        var evaluation = GtpOptionEvaluationDocument.Parse(response.Payload);
        if (evaluation.Version != 1 || !evaluation.App.Equals("ponnuki", StringComparison.OrdinalIgnoreCase) ||
            !evaluation.Role.Equals("provider", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The App Provider returned an incompatible option evaluation.");

        var values = evaluation.Values.ToDictionary(pair => pair.Key,
            pair => pair.Value.ValueKind == JsonValueKind.String ? pair.Value.GetString() ?? "" : pair.Value.GetRawText(), StringComparer.Ordinal);
        return new GameSettingsEvaluation(evaluation.Options, values, evaluation.Adjustments);
    }

    public static async Task<(bool IsSupported, string Message)> CheckCapabilityAsync(GtpEngineSettings settings)
    {
        await using var client = new GtpEngineClient(settings, TimeSpan.FromSeconds(75));
        await client.StartAsync();
        // If the engine advertises apps, confirm the provider role using this same process.
        var knownApps = await client.SendCommandAsync("known_command kfw-list-apps");
        if (knownApps.IsSuccess && knownApps.Payload.Trim().Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            var apps = await client.SendCommandAsync("kfw-list-apps provider");
            if (!apps.IsSuccess) apps = await client.SendCommandAsync("kfw-list-apps");
            if (!apps.IsSuccess || !apps.Payload.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Contains("ponnuki", StringComparer.Ordinal))
                return (false, "PONNUKI v1 NOT SUPPORTED");
        }
        var startResponse = await client.SendCommandAsync("known_command kfw-start-app");
        var endResponse = await client.SendCommandAsync("known_command kfw-end-app");
        var makePositionResponse = await client.SendCommandAsync("known_command kfw-make-position");
        var listenMoveResponse = await client.SendCommandAsync("known_command kfw-listen-move");
        listenMoveResponse.ThrowIfError("known_command kfw-listen-move");
        var supportsLifecycle = startResponse.IsSuccess && endResponse.IsSuccess &&
                                startResponse.Payload.Trim().Equals("true", StringComparison.OrdinalIgnoreCase) &&
                                endResponse.Payload.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
        var supportsLegacyStart = makePositionResponse.IsSuccess &&
                                  makePositionResponse.Payload.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
        var supported = (supportsLifecycle || supportsLegacyStart) &&
                        listenMoveResponse.Payload.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
        return supported
            ? (true, supportsLifecycle ? "PONNUKI v1 LIFECYCLE READY" : "PONNUKI v1 LEGACY READY")
            : (false, "PONNUKI v1 NOT SUPPORTED");
    }

    public static async Task<GoGameRecord> MakePositionAsync(GtpEngineSettings settings)
    {
        var app = CasualAppCatalog.Ponnuki;

        await using var client = new GtpEngineClient(settings, TimeSpan.FromSeconds(10));
        await client.StartAsync();
        var command = $"kfw-make-position {app.Id} {app.Version} {app.BoardSize} {app.InitialRandomMoveCount}";
        var response = await client.SendCommandAsync(command);
        response.ThrowIfError(command);

        return ParsePosition(response.Payload);
    }

    public static GoGameRecord ParsePosition(string payload)
    {
        var app = CasualAppCatalog.Ponnuki;
        var document = JsonSerializer.Deserialize<PonnukiPositionDocument>(
            payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("The App Provider returned an empty position.");
        if (!string.Equals(document.App, app.Id, StringComparison.OrdinalIgnoreCase) ||
            document.Version != app.Version || document.BoardSize is not (9 or 13 or 19))
            throw new InvalidOperationException("The App Provider returned an incompatible Ponnuki position.");

        var record = new GoGameRecord
        {
            GameName = "Ponnuki",
            RuleName = "Ponnuki v1",
            BoardSize = document.BoardSize,
            Komi = 0m,
        };
        AddStones(record, document.Black, GoStone.Black);
        AddStones(record, document.White, GoStone.White);
        return record;
    }

    public static int ParseSeed(string payload)
    {
        using var json = JsonDocument.Parse(payload);
        return json.RootElement.TryGetProperty("seed", out var seedElement) && seedElement.TryGetInt32(out var seed)
            ? seed
            : throw new InvalidOperationException("The App Provider did not return the random seed.");
    }

    private static void AddStones(GoGameRecord record, IReadOnlyList<string>? vertices, GoStone stone)
    {
        if (vertices is null) return;
        foreach (var vertex in vertices)
        {
            if (!GtpCoordinate.TryParseVertex(vertex, record.BoardSize, out var point))
                throw new InvalidOperationException($"The App Provider returned an invalid vertex: {vertex}");
            record.SetupStones.Add(new GoGameSetupStone(stone, point));
        }
    }

    private sealed class PonnukiPositionDocument
    {
        public string App { get; set; } = "";
        public int Version { get; set; }
        public int BoardSize { get; set; }
        public List<string> Black { get; set; } = [];
        public List<string> White { get; set; } = [];
        public string ToPlay { get; set; } = "black";
        public int Seed { get; set; }
    }
}
