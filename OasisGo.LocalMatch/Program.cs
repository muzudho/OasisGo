using System.Diagnostics;
using GameOasis.Shared.GameRecords;
using GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.FormalAdapter.Gtp;
using KifuwarabeGo2026.Reference.MatchRunner.Go;
using KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows;
using OasisGo.LocalMatch;
using OasisGo.TournamentRules;

const string appId = "io.github.muzudho.oasisgo.local-match";
const string roomId = "local-app:" + appId;
const string report = "reports/oasisgo-local/record-folders.json";
var recordDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "OasisGo", "LocalMatch", "Records");

bool ReportFolders(string? root = null) => RecordFolderReportWriter.TryPublish(report,
    [("default", "ローカル対局", recordDirectory)], root);

try
{
    if (args is ["--stdio"] || args is ["--stdio-contract-smoke"])
        return GoStdioHost.Run(args[0] == "--stdio-contract-smoke");
    if (args is ["--review", var sgfPath])
    {
        using var reviewer = new GoStdioGame(GoStdioSession.CreateReview(GoRecordArchive.Read(sgfPath)), () => { });
        reviewer.Run();
        return 0;
    }
    if (args is [EngineProtocolServiceRequest.Command, var protocolRequest])
        return LocalApplicationEngineProtocolService.RunAsync(protocolRequest, GoEngineProtocol.Id, GoEngineProtocol.CheckAsync).GetAwaiter().GetResult();
    if (args is [LeagueGameRequest.Command, var leagueRequest])
        return LocalLeague.RunMatch(leagueRequest, GoLeagueMatchService.Play).GetAwaiter().GetResult();
    if (args is ["--register-with-game-oasis"] || args is ["--register-with-game-oasis", "--data-directory", _])
    {
        var root = args.Length == 3 ? Path.GetFullPath(args[2]) : GameRecordStorage.DataRoot;
        var catalog = new LocalApplicationCatalog(Path.Combine(root, "local-applications.local.json"));
        catalog.Register(Path.Combine(AppContext.BaseDirectory, "local-app.json"));
        ReportFolders(root);
        return 0;
    }
    if (args is ["--report-record-folders"])
        return ReportFolders() ? 0 : 1;

    LocalApplicationRequest? request = null;
    if (args is ["--game-oasis-launch", var requestPath])
    {
        request = LocalApplicationRequest.Read(requestPath);
        File.Delete(requestPath);
    }
    else if (args.Length != 0)
        throw new ArgumentException("Invalid Oasis Go local match arguments.");

    ReportFolders();
    var tournamentFile = GoTournamentRulesFile.OpenDefault();
    var settings = new GoMatchSettings();
    if (tournamentFile.Load().FirstOrDefault(rule => rule.Rule == GoRuleKind.Chinese) is { } firstRule)
        settings = settings.WithRule(firstRule);
    string? message = null;
    while (true)
    {
        GoStdioSession? review;
        using (var setup = new GoMatchSetupGame(request, settings, message, tournamentFile))
        {
            setup.Run();
            review = setup.ReviewSession;
            if (review is null && setup.Accepted is null) return 0;
            settings = setup.Settings;
        }
        if (review is not null)
        {
            using var reviewer = new GoStdioGame(review, () => { });
            reviewer.Run();
            continue;
        }

        var launcher = new GoStdioMatchLauncher(_ =>
        {
            var executable = Environment.ProcessPath ?? throw new IOException("OasisGo executable not found.");
            var start = new ProcessStartInfo(executable) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory };
            if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                start.ArgumentList.Add(typeof(GoMatchSetupGame).Assembly.Location);
            start.ArgumentList.Add("--stdio");
            return start;
        });
        var result = launcher.LaunchAsync(settings.CreateRequest()).GetAwaiter().GetResult();
        message = result.Message;
        if (result.GameRecord is { } record)
        {
            var fileName = $"{DateTime.Now:yyyyMMdd-HHmmss}-{result.RequestId}.sgf";
            var path = GoRecordArchive.TrySave(roomId, recordDirectory, fileName, record.Content,
                (directory, error) => Trace.TraceWarning("Go record save failed: {0}: {1}", directory, error.Message));
            message = path is null ? "棋譜を保存できませんでした。" : "棋譜を保存しました。";
        }
    }
}
catch (Exception error) when (error is not OutOfMemoryException)
{
    Console.Error.WriteLine(error);
    return 1;
}
