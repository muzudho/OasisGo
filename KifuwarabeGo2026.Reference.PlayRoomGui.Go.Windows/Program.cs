using System.Text.Json;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows;
using GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.FormalAdapter.Gtp;

if (args is ["--cgos-watch", var snapshotPath, var parent] && int.TryParse(parent, out var ownerPid))
{
    using var watcher = new CgosWatchGame(snapshotPath, ownerPid);
    watcher.Run();
    return 0;
}

if (args is [EngineProtocolServiceRequest.Command, var protocolRequest])
    return LocalApplicationEngineProtocolService.RunAsync(protocolRequest, GoEngineProtocol.Id, GoEngineProtocol.CheckAsync).GetAwaiter().GetResult();

if (args is [LeagueGameRequest.Command, var leagueRequest])
    return LocalLeague.RunMatch(leagueRequest, GoLeagueMatchService.Play).GetAwaiter().GetResult();

if (args.SequenceEqual(new[] { "--stdio" }) || args.SequenceEqual(new[] { "--stdio-contract-smoke" }))
    return GoStdioHost.Run(args[0] == "--stdio-contract-smoke");

var result = GoPlayRoomHostStartup.Load(args);
var output = JsonSerializer.Serialize(new
{
    ready = result.IsReady,
    code = result.Code,
    message = result.Message,
    requestId = result.Plan?.RequestId,
    roomTypeId = result.Plan?.RoomTypeId,
    boardSize = result.Plan?.BoardSize,
});
if (!result.IsReady || result.Plan is null)
{
    Console.Error.WriteLine(output);
    return result.ExitCode;
}

var contractSmoke = args.Length == 3;
if (result.Ponnuki is null || contractSmoke)
{
    Console.Out.WriteLine(output);
    Console.Out.Flush();
}
if (args.Length == 3 && args[2] == "--contract-smoke-fail-after-ready")
{
    Console.Error.WriteLine("contract-smoke-failure-after-ready");
    return GoPlayRoomHostExitCodes.ContractSmokeFailed;
}
if (args.Length == 3 && args[2] == "--contract-smoke")
    return GoPlayRoomHostExitCodes.Success;
if (result.ReviewSession is { } review)
{
    using var reviewer = new GoStdioGame(review, () => { });
    reviewer.Run();
}
else if (result.Ponnuki is { } ponnuki)
{
    var provider = ponnuki.CreateProvider();
    try
    {
        var record = provider.StartAsync().GetAwaiter().GetResult();
        record.BlackPlayerName = ponnuki.Players.Participants.Single(p => p.RoleId == "black").DisplayName;
        record.WhitePlayerName = ponnuki.Players.Participants.Single(p => p.RoleId == "white").DisplayName;
        record.RootComment = ponnuki.DescribeSeeds(provider.Seed);
        var plan = ponnuki.ApplyPosition(record);
        using var game = new GoInitialBoardGame(plan, provider, record);
        Console.Out.WriteLine(JsonSerializer.Serialize(new { ready = true, code = "ready", message = "Ponnuki provider initialized.",
            requestId = plan.RequestId, roomTypeId = plan.RoomTypeId, boardSize = plan.BoardSize }));
        Console.Out.Flush();
        game.Run();
    }
    catch (Exception error)
    {
        Console.Error.WriteLine(error.Message);
        return 1;
    }
    finally { provider.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
}
else
{
    using var game = new GoInitialBoardGame(result.Plan);
    game.Run();
}
return GoPlayRoomHostExitCodes.Success;
