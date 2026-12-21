namespace OasisGo.LocalMatch;

using System.Text.Json;
using GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.GameOasis.Contracts.PlayRoom;
using KifuwarabeGo2026.GameOasis.Gui.Application.GameOasis;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using OasisGo.TournamentRules;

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
    public TournamentRules Rule { get; init; } = new() { DisplayName = "Default 9-ro", Rule = GoRuleKind.Chinese,
        BoardSize = 9, Komi = 7m, MoveLimit = 0 };
    public int BoardSize => Rule.BoardSize;
    public LocalMatchInitialPosition InitialPosition { get; init; } = new(9, GoStone.Black, []);

    public GoMatchSettings WithRule(TournamentRules rule) => this with
    {
        Rule = rule,
        InitialPosition = rule.BoardSize == BoardSize ? InitialPosition : new(rule.BoardSize, GoStone.Black, []),
    };

    public PlayRoomLaunchRequest CreateRequest() => new(1, Guid.NewGuid().ToString("N"), PlayRoomIds.Match,
        GameOasisOfficialNames.Go, new PlaySpaceTypeId(GameOasisOfficialNames.Go),
        LocalMatchGameOasisConfiguration.Create(InitialPosition, Rule.Komi, Rule.MainTime, Rule.MoveLimit),
        null, [Black.CreateParticipant("black"), White.CreateParticipant("white")]);
}
