using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.FormalAdapter.Sgf.Go;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.GameOasis.Contracts.PlayRoom;
using KifuwarabeGo2026.PlayRoom.Launching;
using KifuwarabeGo2026.PlayRoomGui.JsonLines;
using KifuwarabeGo2026.Reference.MatchRunner.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Casual.Ponnuki;
using KifuwarabeGo2026.FormalAdapter.Gtp.Client;

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string Game = GameOasisOfficialNames.Go;
    private static async Task<int> Main(string[] args)
    {
        if (args.FirstOrDefault() == "--window") return Window(args[1]);
        if (args.FirstOrDefault() == "--gtp") return Gtp(args.Contains("--analysis"), args.Contains("--setup"), args.Contains("--ponnuki-provider"));
        try
        {
            CheckRecordOptions();
            if (args.FirstOrDefault() is "--real-host" or "--real-window")
            {
                var launcher = new GoStdioMatchLauncher(_ =>
                {
                    var start = new ProcessStartInfo("dotnet");
                    start.ArgumentList.Add(Path.GetFullPath(args[1]));
                    start.ArgumentList.Add(args[0] == "--real-window" ? "--stdio" : "--stdio-contract-smoke");
                    return start;
                });
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
                var completed = await launcher.LaunchAsync(Request(ai: true, analysis: true), cancellationToken: deadline.Token);
                Check(completed.IsNormalExit && completed.Match is { Status: MatchCompletionStatus.Finished, WinnerRoleId: "white" },
                    completed.Message + " " + completed.Diagnostic);
                Check(completed.GameRecord is not null && SgfGoGameRecordConverter.Parse(completed.GameRecord.Content).GameComment.Contains("EngineOptions v1 black: MaxDepth=2"), "local match returns recorded engine settings");
                Console.WriteLine("PASS official runner -> official host -> two GTP players -> scored completion");
                if (args[0] == "--real-host")
                {
                    var setup = Request(ai: true, setup: true) with
                    {
                        Configuration = new("application/json", Game + ".configuration.v1",
                            "{\"version\":1,\"boardSize\":9,\"komi\":6.5,\"ruleset\":\"chinese-area\",\"startingPlayer\":\"white\",\"moveLimit\":1,\"setupStones\":[{\"x\":0,\"y\":0,\"color\":\"black\"}]}")
                    };
                    var edited = await launcher.LaunchAsync(setup, cancellationToken: deadline.Token);
                    Check(edited.IsNormalExit && edited.Match?.Reason == "move-limit-area-score", "edited match reaches the tournament move limit: " + edited.Message);
                    var editedRecord = SgfGoGameRecordConverter.Parse(edited.GameRecord!.Content);
                    Check(editedRecord.StartingPlayer == KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.White &&
                        editedRecord.SetupStones.Count == 1 && editedRecord.Moves.Count == 1 &&
                        editedRecord.Moves[0].Stone == editedRecord.StartingPlayer, "edited position and first player are saved in SGF");
                    Console.WriteLine("PASS edited position -> GTP atomic setup -> move limit -> SGF");
                    await CheckPonnukiProviderAsync();
                    await CheckLeagueHostAsync(Path.GetFullPath(args[1]));
                }
                return 0;
            }
            foreach (var scenario in new[] { "passes", "capture", "resign", "close", "stale", "wrong-role", "bad-id", "startup-crash", "crash", "no-exit", "ai", "analysis", "review", "cancel" })
            {
                var launcher = new GoStdioMatchLauncher(_ => Child("--window", scenario));
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(scenario == "cancel" ? 3 : 30));
                var result = await launcher.LaunchAsync(Request(scenario is "ai" or "analysis", scenario == "analysis"), cancellationToken: timeout.Token);
                if (scenario == "cancel")
                    Check(result.Status == PlayRoomProcessCompletionStatus.Cancelled, "cancellation must close the session");
                else if (scenario == "startup-crash")
                    Check(result.Status == PlayRoomProcessCompletionStatus.StartFailed && result.Diagnostic?.Contains("fixture missing managed entry point") == true,
                        "Host startup failure must preserve child stderr.");
                else if (scenario is "bad-id" or "crash" or "no-exit")
                    Check(!result.IsNormalExit && result.Status != PlayRoomProcessCompletionStatus.Cancelled, scenario + " must fail");
                else if (scenario == "close")
                    Check(result.IsNormalExit && result.Match?.Status == MatchCompletionStatus.Closed, "close result");
                else
                {
                    Check(result.IsNormalExit && result.Match?.Status == MatchCompletionStatus.Finished,
                        scenario + ": " + result.Message + " " + result.Diagnostic);
                    Check(result.Match!.WinnerRoleId == (scenario is "passes" or "capture" ? "black" : "white"), scenario + " winner");
                    Check(result.Match.Reason == (scenario == "resign" ? "resignation" : "two-passes-area-score"), scenario + " reason");
                }
                Console.WriteLine("PASS " + scenario);
            }
            // Run again after failures: no stale session or child process should prevent reopening.
            var repeat = await new GoStdioMatchLauncher(_ => Child("--window", "passes")).LaunchAsync(Request());
            Check(repeat.IsNormalExit, "restart after failure");
            Console.WriteLine("PASS restart after failure");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static async Task CheckLeagueHostAsync(string host)
    {
        var directory = Path.Combine(Path.GetTempPath(), "oasis-go-league-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LeaguePlayer Player(string id) => new(id, id, "dotnet",
                "\"" + Assembly.GetExecutingAssembly().Location + "\" --gtp", AppContext.BaseDirectory,
                new Dictionary<string, string>());
            var requestPath = Path.Combine(directory, "match.json");
            var request = new LeagueGameRequest(LeagueGameRequest.Version, Environment.ProcessId,
                Player("black"), Player("white"), Path.Combine(directory, "records"));

            async Task<LeagueGameResult> Run(LeagueGameRequest job, int expectedExitCode)
            {
                LocalLeague.Write(requestPath, job);
                var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true };
                start.ArgumentList.Add(host);
                start.ArgumentList.Add(LeagueGameRequest.Command);
                start.ArgumentList.Add(requestPath);
                using var process = Process.Start(start) ?? throw new Exception("Could not start the Go league service.");
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(120));
                try { await process.WaitForExitAsync(deadline.Token); }
                finally
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                        await process.WaitForExitAsync();
                    }
                }
                Check(process.ExitCode == expectedExitCode, "Unexpected Go league host exit code: " + process.ExitCode);
                return LocalLeague.Read<LeagueGameResult>(LocalLeague.ResultPath(requestPath));
            }

            var result = await Run(request, 0);
            Check(result.Outcome == LeagueOutcome.SecondWin && !result.FileOperationFailed &&
                result.RecordPath == Path.Combine(request.RecordDirectory, "game.sgf"), "Go league result");
            var record = SgfGoGameRecordConverter.Parse(File.ReadAllText(result.RecordPath!));
            Check(record.BoardSize == 9 && record.Komi == 7m && record.RuleName == "Chinese" &&
                record.BlackPlayerName == "black" && record.WhitePlayerName == "white" &&
                record.Result == "W+7" && record.Moves.Count == 2 && record.Moves.All(move => move.Point is null),
                "Go league SGF must keep the league's rules, players, passes and result");
            Check(record.GameComment == "EngineOptions v1 black: MaxDepth=2\nEngineOptions v1 white: MaxDepth=2", "SGF GC stores both current options without private values");

            var blocked = Path.Combine(directory, "blocked");
            File.WriteAllText(blocked, "not a directory");
            var failure = await Run(request with { RecordDirectory = blocked }, 1);
            Check(failure.FileOperationFailed && failure.Outcome is null && failure.RecordPath is null,
                "The migrated league service must report file failures for discarded games.");
            Console.WriteLine("PASS official Go league service -> two GTP players -> SGF/result and file failure notification");
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    private static ProcessStartInfo Child(params string[] args)
    {
        var start = new ProcessStartInfo("dotnet");
        start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        foreach (var arg in args) start.ArgumentList.Add(arg);
        return start;
    }

    private static PlayRoomLaunchRequest Request(bool ai = false, bool analysis = false, bool setup = false)
    {
        var computer = new ContractDocument("application/json", PlayerConnectionSchemas.GtpProcessV1,
            JsonSerializer.Serialize(new { executablePath = "dotnet", workingDirectory = AppContext.BaseDirectory,
                arguments = "\"" + Assembly.GetExecutingAssembly().Location + "\" --gtp" + (analysis ? " --analysis" : "") + (setup ? " --setup" : ""), enableGtpLog = false }, Json));
        return new(1, Guid.NewGuid().ToString("N"), "match", Game, new(Game),
            new("application/json", Game + ".configuration.v1",
                "{\"version\":1,\"boardSize\":9,\"komi\":6.5,\"ruleset\":\"chinese-area\",\"startingPlayer\":\"black\",\"setupStones\":[]}"),
            new("application/x-go-sgf", Game + ".sgf.v1", "(;SZ[9])"),
            [new("black", "b", "黒", ai ? "computer" : "human", "", null, ai ? computer : null),
             new("white", "w", "白", ai ? "computer" : "human", "", null, ai ? computer : null)]);
    }

    // Independent process speaking only the public protocol. Scripted inputs are confined to this test host.
    private static int Window(string scenario)
    {
        if (scenario == "startup-crash")
        {
            Console.Error.WriteLine("fixture missing managed entry point");
            return 9;
        }
        const string session = "external-window";
        long revision = -1, eventId = 0;
        int actionIndex = 0;
        int reviewPolls = 0;
        bool reviewing = false;
        ContractDocument? displayed = null;
        string turn = "black";
        try
        {
            while (Console.ReadLine() is { } line)
            {
                var request = JsonSerializer.Deserialize<PlayRoomProcessRequest>(line, Json)!;
                T Read<T>() => request.Parameters!.Value.Deserialize<T>(Json)!;
                object result;
                bool exit = false;
                switch (request.Method)
                {
                    case "describe":
                        string[] capabilities = scenario == "review"
                            ? ["poll-input-events.v1", "go-display-state.v1", "post-game-review.v1"]
                            : ["poll-input-events.v1", "go-display-state.v1"];
                        result = new { capabilities, roomTypes = new[] { "match" } };
                        break;
                    case "open":
                        var launch = Read<PlayRoomLaunchRequest>();
                        Check(launch.InitialPosition is null && launch.Participants.All(p => p.PlayerConnection is null), "display must be self-contained");
                        result = new PlayRoomReady(launch.RequestId, session, "match");
                        break;
                    case "updateState":
                        Check(!reviewing, "Review must not receive further match updates.");
                        var update = Read<MatchStateUpdate>();
                        Check(update.SessionId == session && update.Revision > revision, "display revision");
                        displayed = update.State;
                        revision = update.Revision;
                        using (var doc = JsonDocument.Parse(displayed.Content))
                        {
                            turn = doc.RootElement.GetProperty("currentTurn").GetString()!;
                            if (scenario is "ai" or "analysis")
                            {
                                var moveCount = doc.RootElement.GetProperty("moveCount").GetInt32();
                                var evaluations = doc.RootElement.GetProperty("evaluations");
                                Check(evaluations.GetArrayLength() == (scenario == "analysis" ? moveCount : 0),
                                    "Only analyzed moves must have chart samples.");
                                if (scenario == "analysis" && moveCount > 0)
                                {
                                    var sample = evaluations[moveCount - 1];
                                    Check(sample.GetProperty("moveNumber").GetInt32() == moveCount &&
                                        sample.GetProperty("blackWinRate").GetDouble() == (moveCount == 1 ? 0.75 : 0.25) &&
                                        sample.GetProperty("blackScore").GetDouble() == (moveCount == 1 ? 2 : -2),
                                        "The chart must use Black's perspective for both players' evaluations.");
                                }
                            }
                            if (scenario == "passes" && actionIndex == 2)
                                Check(doc.RootElement.GetProperty("stones").GetArrayLength() == 1 && turn == "white", "occupied move must be rejected");
                            if (scenario == "capture" && actionIndex == 3)
                                Check(doc.RootElement.GetProperty("stones").GetArrayLength() == 2 &&
                                    doc.RootElement.GetProperty("stones").EnumerateArray().All(s => s.GetProperty("color").GetString() == "black"),
                                    "captured white stone must disappear from the projection");
                        }
                        result = new MatchViewState(session, revision, displayed);
                        break;
                    case "readEvents":
                        if (scenario == "crash") return 9;
                        if (scenario == "cancel") Thread.Sleep(20000);
                        if (reviewing && reviewPolls++ == 0)
                            result = new MatchInputEvents(session, [], false);
                        else if (scenario == "close" || reviewing)
                        {
                            result = new MatchInputEvents(session, [new(++eventId, "closed", revision,
                                Completion: new(session, MatchCompletionStatus.Closed, displayed))], true);
                            exit = true;
                        }
                        else if (scenario is "ai" or "analysis" || actionIndex >= (scenario == "resign" ? 1 : scenario == "passes" ? 4 : scenario == "capture" ? 5 : 3))
                            result = new MatchInputEvents(session, [], false);
                        else
                        {
                            var kind = scenario == "resign" ? MatchActionKind.Resign :
                                (scenario == "passes" && actionIndex < 2 || scenario == "capture" && actionIndex < 3) ? MatchActionKind.PlayPoint : MatchActionKind.Pass;
                            var x = scenario == "capture" ? (actionIndex == 0 ? 1 : 0) : 2;
                            var y = scenario == "capture" ? (actionIndex == 2 ? 1 : 0) : 3;
                            var role = scenario == "wrong-role" && actionIndex == 0 ? "white" : turn;
                            var inputRevision = scenario == "stale" && actionIndex == 0 ? revision - 1 : revision;
                            result = new MatchInputEvents(session, [new(++eventId, "action", inputRevision,
                                new(session, Guid.NewGuid().ToString("N"), role, kind, kind == MatchActionKind.PlayPoint ? x : null,
                                    kind == MatchActionKind.PlayPoint ? y : null))], false);
                            actionIndex++;
                        }
                        break;
                    case "complete":
                        var complete = Read<MatchCompletionCommand>();
                        Check(complete.KeepWindowOpen == (scenario == "review"), "Request review only for a host that advertises support.");
                        reviewing = complete.KeepWindowOpen;
                        result = new MatchCompletion(session, MatchCompletionStatus.Finished, complete.FinalState, complete.WinnerRoleId, complete.Reason);
                        exit = !reviewing;
                        break;
                    default: throw new Exception("Unexpected method " + request.Method);
                }
                Console.WriteLine(JsonSerializer.Serialize(new PlayRoomProcessResponse(1,
                    scenario == "bad-id" ? "wrong" : request.RequestId, true, JsonSerializer.SerializeToElement(result, Json), null), Json));
                Console.Out.Flush();
                if (exit)
                {
                    if (scenario == "no-exit") Thread.Sleep(20000);
                    return 0;
                }
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 8; }
    }

    private static async Task CheckPonnukiProviderAsync()
    {
        var settings = new GtpEngineSettings("provider", "dotnet", AppContext.BaseDirectory,
            "\"" + Assembly.GetExecutingAssembly().Location + "\" --gtp --ponnuki-provider", false,
            AppId: "ponnuki", Role: "provider");
        Check((await PonnukiProviderProtocol.CheckCapabilityAsync(settings)).IsSupported, "Ponnuki provider capability");
        var options = await PonnukiProviderProtocol.GetGameSettingSpecsAsync(settings);
        Check(options.Single().Id == "BoardSize", "Independent Ponnuki provider option metadata");
        var evaluated = await PonnukiProviderProtocol.EvaluateGameSettingsAsync(settings, new Dictionary<string, string> { ["InitialMoveCount"] = "30" });
        Check(evaluated.Options is null && evaluated.Values["InitialMoveCount"] == "20", "Legacy provider fallback preserves valid options");
        var ponnukiId = GameOasisOfficialNames.Ponnuki;
        var request = new PlayRoomLaunchRequest(1, "ponnuki-fixture", PlayRoomIds.Match, ponnukiId, new(ponnukiId),
            new("application/json", ponnukiId + ".configuration.v1", "{}"), null,
            [new("black", "b", "Black", "human", "", null), new("white", "w", "White", "human", "", null),
                new("provider", "p", "provider", "provider", "fixture", null,
                    new("application/json", PlayerConnectionSchemas.GtpProcessV1, JsonSerializer.Serialize(new
                    { executablePath = "dotnet", workingDirectory = AppContext.BaseDirectory, arguments = "\"" + Assembly.GetExecutingAssembly().Location + "\" --gtp --ponnuki-provider", enableGtpLog = false })))]);
        Check(PonnukiMatchLaunchPlan.TryCreate(request, out var launch, out _) && launch is not null, "Independent Ponnuki launch accepts provider and two players");
        await using var provider = launch!.CreateProvider();
        var position = await provider.StartAsync();
        Check(position.SetupStones.Count == 2 && provider.Seed == 42, "Ponnuki provider initial position and seed");
        var board = new GoLocalMatchSession(launch.ApplyPosition(position));
        Check(board.CaptureViewState().GetStone(0, 8) == KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.Black && board.TryPlay(new(2, 2)), "Independent Ponnuki board accepts provider setup and a legal move");
        position.Moves.Add(new(KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.Black, new(2, 2)));
        var move = await provider.ObserveMovesAsync(position);
        Check(move is { Accepted: true, GameOver: true, Winner: "black" }, "Ponnuki provider accepts a move and reports the result");
        board.CompleteFromAppProvider(move!.WinnerStone, move.Reason);
        Check(board.CaptureViewState().Winner == KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone.Black && board.IsGameOver, "Provider result ends the independent match");
        Check(ReferenceEquals(move, await provider.ObserveMovesAsync(position)), "Ponnuki does not notify a completed provider twice");
        Console.WriteLine("PASS independent Ponnuki provider lifecycle");
    }

    private static int Gtp(bool analysis, bool setup, bool ponnuki)
    {
        while (Console.ReadLine() is { } line)
        {
            var tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var id = int.TryParse(tokens[0], out _) ? tokens[0] : "";
            var command = tokens[id.Length > 0 ? 1 : 0];
            var payload = command switch
            {
                "known_command" => tokens[^1] == "kfw-options" || analysis && tokens[^1] == "cgos-genmove_analyze" ||
                    setup && tokens[^1] is "kfw-begin-position" or "kfw-add-black" or "kfw-add-white" or "kfw-set-to-play" or "kfw-commit-position" or "kfw-abort-position" ||
                    ponnuki && tokens[^1] is "kfw-list-apps" or "kfw-start-app" or "kfw-end-app" or "kfw-listen-move" ? "true" : "false",
                "list_commands" when setup => "\nkfw-begin-position\nkfw-add-black\nkfw-add-white\nkfw-set-to-play\nkfw-commit-position\nkfw-abort-position",
                "kfw-list-apps" when ponnuki => "ponnuki",
                "kfw-describe-options" when ponnuki => "{\"version\":1,\"app\":\"ponnuki\",\"role\":\"provider\",\"options\":[{\"id\":\"BoardSize\",\"type\":\"integer\",\"default\":9}]}",
                "kfw-start-app" when ponnuki => "{\"app\":\"ponnuki\",\"version\":1,\"boardSize\":9,\"black\":[\"A1\"],\"white\":[\"B2\"],\"seed\":42}",
                "kfw-listen-move" when ponnuki => "{\"accepted\":true,\"gameOver\":true,\"winner\":\"black\"}",
                "kfw-options" => "{\"version\":1,\"options\":[{\"id\":\"MaxDepth\",\"type\":\"spin\",\"value\":\"2\"},{\"id\":\"Password\",\"type\":\"spin\",\"value\":\"1234\"}]}",
                "cgos-genmove_analyze" when analysis => "\n{\"moves\":[{\"move\":\"pass\",\"winrate\":0.75,\"score\":2}]}\nplay pass",
                "genmove" => "pass",
                "name" => setup ? "Kifuwarabe Test" : "Test",
                "version" => "1",
                "protocol_version" => "2",
                _ => "",
            };
            Console.WriteLine($"={id} {payload}\n");
            Console.Out.Flush();
            if (command == "quit") return 0;
        }
        return 0;
    }

    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }

    private static void CheckRecordOptions()
    {
        var folder = Directory.CreateTempSubdirectory("oasis-public-options-").FullName;
        try
        {
            var options = Enumerable.Range(1, 14).ToDictionary(i => "Tactic" + i, _ => "true");
            options["AuthToken"] = "1234";
            var comment = global::GameOasis.Shared.GameRecords.RecordEngineOptions.Comment("black", options, folder);
            var reference = global::GameOasis.Shared.GameRecords.RecordEngineOptions.Definition(folder, options);
            Check(reference is not null && comment.Contains(reference) && !comment.Contains("AuthToken"), "large combinations have private-free content-addressed definitions");
            Check(Directory.GetFiles(Path.Combine(folder, "engine-options")).Length == 1, "same option combination reuses its definition");
            var record = new SgfGoGameRecord { RootComment = "root", GameComment = "existing ] \\" + "\n" + comment };
            var roundtrip = SgfGoGameRecordConverter.Parse(SgfGoGameRecordConverter.Write(record));
            Check(roundtrip.RootComment == record.RootComment && roundtrip.GameComment == record.GameComment, "SGF GC and C preserve comments and escapes");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
