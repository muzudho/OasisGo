namespace KifuwarabeGo2026.Reference.MatchRunner.Go;

using KifuwarabeGo2026.FormalAdapter.Gtp.Client;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.GameOasis.Contracts.PlayRoom;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Casual.Ponnuki;
using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go;

/// <summary>Interprets a Ponnuki launch without relying on the lobby session.</summary>
public sealed record PonnukiMatchLaunchPlan(GoPlayRoomLaunchPlan Players, GoPlayerConnectionPlan Provider)
{
    public static bool TryCreate(PlayRoomLaunchRequest request, out PonnukiMatchLaunchPlan? plan, out string error)
    {
        plan = null;
        if (request.Version != 1 || request.GameId != GameOasisOfficialNames.Ponnuki ||
            request.PlaySpaceTypeId.Value != GameOasisOfficialNames.Ponnuki || request.RoomTypeId != PlayRoomIds.Match ||
            request.Participants.Count != 3 || request.Participants.Count(p => p.RoleId == "provider" && p.Kind == "provider") != 1 ||
            request.Participants.Count(p => p.RoleId == "black") != 1 || request.Participants.Count(p => p.RoleId == "white") != 1)
        {
            error = "Invalid Ponnuki participants or launch request.";
            return false;
        }
        // Board size and setup are supplied by the provider after its process starts.
        var goRequest = request with
        {
            GameId = GameOasisOfficialNames.Go,
            PlaySpaceTypeId = new(GameOasisOfficialNames.Go),
            Configuration = new("application/json", GameOasisOfficialNames.Go + ".configuration.v1",
                "{\"version\":1,\"boardSize\":9,\"komi\":0,\"ruleset\":\"chinese-area\",\"startingPlayer\":\"black\"}"),
            Participants = request.Participants.Select(p => p.RoleId == "provider" ? p with { Kind = "computer" } : p).ToArray(),
        };
        if (!GoPlayRoomLaunchInterpreter.TryCreate(goRequest, out var parsed, out _, out error) || parsed is null) return false;
        var provider = parsed.PlayerConnections.SingleOrDefault(p => p.RoleId == "provider");
        if (provider is null || parsed.Participants.Any(p => p.RoleId != "provider" &&
            (p.Kind is not ("human" or "computer") || p.Kind == "computer" && !parsed.PlayerConnections.Any(c => c.RoleId == p.RoleId))))
        {
            error = "Ponnuki requires a provider and valid player connections.";
            return false;
        }
        plan = new(parsed with
        {
            Participants = parsed.Participants.Where(p => p.RoleId != "provider").ToArray(),
            PlayerConnections = parsed.PlayerConnections.Where(p => p.RoleId != "provider").ToArray(),
        }, provider);
        return true;
    }

    public PonnukiProviderGameSession CreateProvider() => new(new GtpEngineSettings(Provider.DisplayName,
        Provider.ExecutablePath, Provider.WorkingDirectory, Provider.Arguments, Provider.EnableGtpLog,
        "app-provider", GoLocalMatchGtpController.ReadOptions(Provider), "ponnuki", "provider"));

    public GoPlayRoomLaunchPlan ApplyPosition(GoGameRecord record) => Players with
    {
        BoardSize = record.BoardSize,
        Komi = record.Komi,
        SetupStones = record.SetupStones.Select(stone => new GoLaunchSetupStone(stone.Point, stone.Stone)).ToArray(),
    };

    public string DescribeSeeds(int actualProviderSeed)
    {
        string PlayerSeed(string role)
        {
            var player = Players.PlayerConnections.FirstOrDefault(p => p.RoleId == role);
            return player is null ? "0" : GoLocalMatchGtpController.ReadOptions(player).GetValueOrDefault("RandomSeed", "0");
        }
        return $"PONNUKI RANDOM SEEDS\nProvider: {actualProviderSeed}\nBlack Player: {PlayerSeed("black")}\nWhite Player: {PlayerSeed("white")}";
    }
}
