namespace OasisGo.LocalMatch;

using System.Text.Json;
using GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.GameOasis.Contracts.PlayRoom;
using KifuwarabeGo2026.GameOasis.Gui.Application.GameOasis;
using KifuwarabeGo2026.Reference.PlayDomain.Go;

internal sealed record GoMatchPlayer(string Id, string Name, LocalApplicationEngine? Engine = null,
    IReadOnlyDictionary<string, string>? Options = null)
{
    public bool IsComputer => Engine is not null;
    public bool CanSelect => Engine is null || (File.Exists(Engine.Executable) &&
        (Engine.ConfirmedProtocols.Count == 0 || Engine.ConfirmedProtocols.Contains("gtp", StringComparer.OrdinalIgnoreCase)));

    public PlayRoomParticipant CreateParticipant(string role)
    {
        if (Engine is null) return new(role, Id, Name, "human", "", null);
        var options = new ContractDocument("application/json", GameOasisOfficialNames.Root + ".gtp-engine-options.v1",
            JsonSerializer.Serialize(Options ?? new Dictionary<string, string>()));
        var connection = new ContractDocument("application/json", PlayerConnectionSchemas.GtpProcessV1,
            JsonSerializer.Serialize(new { executablePath = Engine.Executable, workingDirectory = Engine.WorkingDirectory,
                arguments = Engine.Arguments, enableGtpLog = true, initialPositionProfileId = "auto" }));
        return new(role, Id, Name, "computer", Engine.Id, options, connection);
    }

    public static IReadOnlyList<GoMatchPlayer> FromRequest(LocalApplicationRequest? request)
    {
        var players = new List<GoMatchPlayer> { new("human", "Human") };
        if (request is null) return players;
        players.AddRange((request.HumanEntries ?? []).Select(entry => new GoMatchPlayer(entry.Id, entry.Name)));
        var engines = request.Engines.ToDictionary(engine => engine.Id);
        players.AddRange(request.Entries.Where(entry => engines.ContainsKey(entry.EngineId))
            .Select(entry => new GoMatchPlayer(entry.Id, entry.Name, engines[entry.EngineId], entry.Options)));
        return players.OrderByDescending(player => player.CanSelect)
            .ThenByDescending(player => !player.IsComputer || player.Engine!.ConfirmedProtocols.Count > 0).ToArray();
    }
}

internal sealed record GoMatchSettings
{
    public GoMatchPlayer Black { get; init; } = new("human", "Human");
    public GoMatchPlayer White { get; init; } = new("human", "Human");
    public int BoardSize { get; init; } = 9;
    public decimal Komi { get; init; } = 7m;

    public PlayRoomLaunchRequest CreateRequest() => new(1, Guid.NewGuid().ToString("N"), PlayRoomIds.Match,
        GameOasisOfficialNames.Go, new PlaySpaceTypeId(GameOasisOfficialNames.Go),
        LocalMatchGameOasisConfiguration.Create(new(BoardSize, GoStone.Black, []), Komi, TimeSpan.Zero),
        null, [Black.CreateParticipant("black"), White.CreateParticipant("white")]);
}
