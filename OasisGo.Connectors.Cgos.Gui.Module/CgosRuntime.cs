namespace OasisGo.Connectors.Cgos.Gui.Module;

using System.ComponentModel;
using System.Diagnostics;
using global::GameOasis.Shared.Gui.Connectors;
using global::GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.FormalAdapter.Gtp.Go;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Connect;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.Reference.PlayDomain.Go;

internal sealed partial class CgosRuntime : ICgosRuntime
{
    private readonly CgosGuiHost _gui;
    private readonly CgosRuntimeHost _host;
    private readonly ConnectorGuiContext _context;
    private readonly Connection _primary;
    private readonly Connection _practice;
    private readonly Connection _admin;
    private readonly Connection[] _connections;
    private int? _submittedGameId;
    private int _submittedMoveCount = -1;
    private bool _hasStarted;
    private readonly CgosExternalWatch _watch;
    private bool _externalWatchUnavailable;

    public CgosRuntime(CgosGuiHost gui, ConnectorGuiContext context, ICgosMatchNotification notification)
    {
        _gui = gui;
        _host = gui.Connections;
        _context = context;
        _watch = new(context.Log);
        _notification = notification;
        _primary = CreateConnection("cgos-primary", GoStone.Black, "BlackPlayer", "CGOS", Game);
        _practice = CreateConnection("cgos-practice", GoStone.White, "PracticePlayer", "CGOS 練習", PracticeGame);
        _admin = CreateConnection("cgos-admin", null, "Admin", "CGOS 管理", null);
        _connections = [_primary, _practice, _admin];
    }

    public CgosGameObservation Game { get; } = new();
    public CgosGameObservation PracticeGame { get; } = new();
    public bool HasActiveConnection => _connections.Any(connection => connection.Busy);
    public bool IsRunning(GoStone? player) => ForPlayer(player).Busy;
    public bool CanSubmitHumanMove => !Game.IsInterrupted &&
        (_submittedGameId != Game.GameId || _submittedMoveCount != Game.MoveCount);

    public bool OpenConnection(string id, bool watch)
    {
        var connection = _connections.FirstOrDefault(candidate => candidate.Id == id);
        if (connection is null) return false;
        if (watch && connection == _primary) OpenWatch();
        else _gui.ShowView(CgosView.Connection);
        return true;
    }

    private Connection CreateConnection(string id, GoStone? player, string logFolder, string label, CgosGameObservation? observation)
    {
        var process = new CgosConnectionProcess(_host.ProcessServices, logFolder, () => _context.FindConnector("CGOS")?.Executable);
        var connection = new Connection(id, player, label, process, observation);
        _context.RegisterConnection(id, () => Activity(connection), () => Stop(connection), process.Dispose);
        return connection;
    }

    private ConnectorActivity Activity(Connection connection)
    {
        if (connection.LifecycleStart is not null) return new(true, "Waiting", "STARTING");
        var observation = connection.Observation;
        var stopped = connection.StoppedByRequest;
        var phase = connection.Process.IsStopping || connection.StopTask is { IsCompleted: false } ? "Stopping"
            : stopped ? "Disconnected"
            : connection.Status.StartsWith("ERROR", StringComparison.OrdinalIgnoreCase) ? "Error"
            : connection.Status.StartsWith("RECONNECTING", StringComparison.Ordinal) ? "Reconnecting"
            : connection.Process.IsRunning ? observation is { IsStarted: true, IsFinished: false, IsInterrupted: false } ? "Playing" : "Waiting"
            : observation?.IsFinished == true ? "Finished" : "Disconnected";
        return new(connection.Busy, phase, stopped ? "STOPPED" : connection.Status, observation?.MoveCount ?? 0,
            connection == _primary && Game.IsStarted);
    }

    public void Toggle(GoStone? player)
    {
        var connection = ForPlayer(player);
        if (connection.Busy)
        {
            _ = StopFromToggle(connection);
            return;
        }
        if (!_context.CanStart(connection.Id) || !_host.AllowConnection()) return;
        connection.StoppedByRequest = false;
        connection.StopTask = null;
        connection.DrainSent = false;
        try
        {
            var profile = _host.Profile();
            connection.ResumeSelection = _host.CaptureResumeSelection?.Invoke(player);
            string status;
            if (player is { } stone)
            {
                var request = _host.PlayerStart(stone);
                connection.IsHuman = request.Human;
                status = connection.Process.Start(profile,
                    stone == GoStone.Black ? request.Engine : null, stone == GoStone.White ? request.Engine : null,
                    request.LoginName, request.Password, request.Human);
            }
            else status = connection.Process.StartAdmin(profile);

            connection.Observation?.Reset();
            if (connection == _primary) { _submittedGameId = null; _submittedMoveCount = -1; }
            var entry = player is { } entryStone ? _host.EntryName(entryStone) ?? "エントリー未指定" : "管理接続";
            connection.LifecycleInfo = new(connection.Label, "囲碁", $"{profile.DisplayName} ({profile.Host}:{profile.Port})", entry);
            _context.Started(connection.Id, connection.LifecycleInfo);
            _hasStarted = true;
            Publish(connection, status);
        }
        catch (Exception error) when (IsConnectionError(error))
        {
            Publish(connection, "ERROR: " + error.Message);
        }
    }

    private Task Stop(Connection connection) =>
        connection.StopTask is { IsCompleted: false } pending ? pending : connection.StopTask = StopCore(connection);

    private async Task StopFromToggle(Connection connection)
    {
        try { await Stop(connection); }
        catch (Exception error) when (IsConnectionError(error)) { /* StopCore publishes the error. */ }
    }

    private async Task StopCore(Connection connection)
    {
        try
        {
            if (!connection.Process.IsRunning) return;
            var stopping = connection.Process.StopAsync();
            if (!stopping.IsCompleted) Publish(connection, connection.Player is null ? "ADMIN STOPPING" : "STOPPING");
            await stopping;
            // The platform's shared process class can return before a force-terminated host exits.
            var deadline = Stopwatch.StartNew();
            while (connection.Process.IsRunning)
            {
                if (deadline.Elapsed >= TimeSpan.FromSeconds(3))
                    throw new TimeoutException("The CGOS host did not exit after a stop request.");
                await Task.Delay(25);
            }
            connection.StoppedByRequest = true;
            Publish(connection, "STOPPED");
        }
        catch (Exception error) when (IsConnectionError(error))
        {
            Publish(connection, "ERROR: " + error.Message);
            throw;
        }
    }

    public void OpenLog(GoStone? player, bool tail)
    {
        var connection = ForPlayer(player);
        TryCommand(connection, process => tail ? process.TailLogWithPowerShell(false) : process.OpenLog("code", false));
    }

    public void RequestAdminPlayers() => SendCommand(null, "who");
    public void RequestAdminMatch(string white, string black) => SendCommand(null, $"match {white} {black}");

    public void Resign(GoStone player)
    {
        if (ForPlayer(player).Observation?.IsInterrupted == true) return;
        if (SendCommand(player, "resign")) _context.Log("Requested CGOS player resignation", $"player={player}");
    }

    public bool ResignPracticeGame()
    {
        if (!PracticeGame.IsStarted || PracticeGame.IsFinished || !_practice.Process.IsRunning ||
            !SendCommand(GoStone.White, $"resign {PracticeGame.GameId}")) return false;
        _context.Log("Requested unexpected CGOS practice match resignation", $"gameId={PracticeGame.GameId}");
        return true;
    }

    private bool SendCommand(GoStone? player, string command) => TryCommand(ForPlayer(player), process => process.SendCommand(command));

    private bool TryCommand(Connection connection, Func<CgosConnectionProcess, string> operation)
    {
        try
        {
            Publish(connection, operation(connection.Process));
            return true;
        }
        catch (Exception error) when (IsConnectionError(error))
        {
            Publish(connection, "ERROR: " + error.Message);
            return false;
        }
    }

    public void SubmitHumanMove(string vertex, GoStone color)
    {
        if (Game.IsInterrupted) return;
        if (!SendCommand(GoStone.Black, $"move {Game.GameId} {vertex}")) return;
        if (!Game.ApplyHumanMove(color, vertex))
            _host.LogApplication("CGOS human move was sent but could not be reflected locally",
                $"gameId={Game.GameId}; vertex={vertex}; color={color}");
        else if (!GtpCoordinate.IsPass(vertex)) _host.PlayMoveSound();
        _submittedGameId = Game.GameId;
        _submittedMoveCount = Game.MoveCount;
        _context.Log("Submitted CGOS human move", $"gameId={Game.GameId}; vertex={vertex}");
    }

    public void Update()
    {
        var view = _host.ViewState();
        if (!_hasStarted && !view.Foreground && !HasActiveConnection && !_watch.IsOpen) return;
        _host.PollWifi();
        foreach (var connection in _connections)
        {
            CompleteLifecycleStart(connection);
            if (connection.LifecycleStart is null)
                Publish(connection, connection.StoppedByRequest ? "STOPPED" : connection.Process.RefreshStatus());
        }
        _host.PublishAdminPlayers(_admin.Process.GetAdminWaitingPlayers());

        var oldGame = Game.GameId;
        var wasFinished = Game.IsFinished;
        var practiceWasFinished = PracticeGame.IsFinished;
        foreach (var line in _primary.LifecycleStart is null ? _primary.Process.DrainOutput() : [])
        {
            var wasInterrupted = Game.IsInterrupted;
            if (Game.ProcessLogLine(line)) _host.PlayMoveSound();
            if (!wasInterrupted && Game.IsInterrupted)
            {
                _submittedGameId = null;
                _submittedMoveCount = -1;
                _host.OnGameEvent(CgosGameEvent.Interrupted);
            }
        }
        foreach (var line in _practice.LifecycleStart is null ? _practice.Process.DrainOutput() : [])
        {
            var wasInterrupted = PracticeGame.IsInterrupted;
            PracticeGame.ProcessLogLine(line);
            if (!wasInterrupted && PracticeGame.IsInterrupted) _host.OnGameEvent(CgosGameEvent.PracticeInterrupted);
        }

        if (Game.IsStarted && PracticeGame.IsStarted && Game.GameId == PracticeGame.GameId)
            PracticeGame.Reset();
        PublishPractice();
        _host.PublishGameInProgress(Game.IsStarted && !Game.IsFinished && !Game.IsInterrupted);
        if (Game.IsStarted && Game.GameId != oldGame)
        {
            _host.OnGameEvent(CgosGameEvent.Started);
            if (_watch.IsOpen) _host.PlayMatchChime();
            else if (view.Foreground) BeginNotification(view);
        }
        if (!wasFinished && Game.IsFinished)
        {
            _host.OnGameEvent(CgosGameEvent.Finished);
            if (!_watch.IsOpen && view.Foreground && _mode == NotificationMode.None) OpenWatch();
        }
        if (!practiceWasFinished && PracticeGame.IsFinished) _host.OnGameEvent(CgosGameEvent.PracticeFinished);
        var watchResult = _watch.Update(Game);
        if (watchResult == CgosExternalWatch.UpdateResult.Failed)
        {
            _externalWatchUnavailable = true;
            if (view.Foreground) OpenWatch();
            else RestoreNotificationAfterLeavingView();
        }
        else if (watchResult == CgosExternalWatch.UpdateResult.Closed) RestoreNotificationAfterLeavingView();
        else if (watchResult == CgosExternalWatch.UpdateResult.DetailsRequested)
            _gui.ShowView(Game.IsFinished ? CgosView.ResultReview : CgosView.Watch);
        if (view.Foreground) UpdateNotification(_host.ViewState());
    }

    private void OpenWatch()
    {
        if (!_externalWatchUnavailable && Game.IsStarted && (!_primary.IsHuman || Game.IsFinished) && _watch.TryOpen(Game))
        {
            _gui.ShowView(CgosView.Connection);
            return;
        }
        _gui.ShowView(Game.IsFinished ? CgosView.ResultReview : CgosView.Watch);
    }

    public void DisposeWatch() => _watch.Dispose();

    private void PublishPractice()
    {
        if (!PracticeGame.IsStarted)
        {
            _host.PublishPractice(new(false, 0, "-", GoStone.Empty, 0, TimeSpan.Zero));
            return;
        }
        var login = _host.LoginName(GoStone.White);
        var color = PracticeGame.GetPlayerColor(login);
        var remaining = color switch
        {
            GoStone.Black => PracticeGame.BlackRemainingTime,
            GoStone.White => PracticeGame.WhiteRemainingTime,
            _ => TimeSpan.Zero
        };
        _host.PublishPractice(new(!PracticeGame.IsFinished && !PracticeGame.IsInterrupted, PracticeGame.GameId,
            PracticeGame.GetOpponentName(login), color, PracticeGame.MoveCount, remaining));
    }

    private void Publish(Connection connection, string status)
    {
        connection.Status = status;
        var process = connection.Process;
        _host.PublishStatus(connection.Player, new(status, process.IsRunning, process.LogDirectory,
            process.GetRecentOutput(), process.GtpResponseWaitDisplay, process.EngineDescription));
    }

    private Connection ForPlayer(GoStone? player) => player switch
    {
        GoStone.Black => _primary,
        GoStone.White => _practice,
        null => _admin,
        _ => throw new ArgumentOutOfRangeException(nameof(player))
    };

    private static bool IsConnectionError(Exception error) => error is InvalidOperationException or IOException or Win32Exception or TimeoutException;

    private sealed record Connection(string Id, GoStone? Player, string Label, CgosConnectionProcess Process, CgosGameObservation? Observation)
    {
        public string Status { get; set; } = "READY";
        public volatile bool StoppedByRequest;
        public Task? StopTask { get; set; }
        public IReadOnlyDictionary<string, string>? ResumeSelection { get; set; }
        public Task<string>? LifecycleStart { get; set; }
        public ConnectorConnectionInfo? LifecycleInfo { get; set; }
        public bool CancelResumeRequested { get; set; }
        public bool DrainSent { get; set; }
        public bool IsHuman { get; set; }
        public bool Busy => LifecycleStart is not null || StopTask is { IsCompleted: false } || Process.IsRunning;
    }
}
