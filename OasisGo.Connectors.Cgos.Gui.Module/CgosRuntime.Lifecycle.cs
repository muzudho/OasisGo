namespace OasisGo.Connectors.Cgos.Gui.Module;

using global::GameOasis.Shared.Gui.Connectors;
using global::GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.Reference.PlayDomain.Go;

internal sealed partial class CgosRuntime
{
    private Connection FindLifecycleConnection(string id) => _connections.FirstOrDefault(connection => connection.Id == id)
        ?? throw new InvalidOperationException("CGOS の接続が見つかりません。");

    private static bool Playing(Connection connection) => connection.Observation is { IsStarted: true, IsFinished: false, IsInterrupted: false };

    private static string? Remaining(Connection connection)
    {
        if (!Playing(connection)) return null;
        var game = connection.Observation!;
        string Clock(TimeSpan elapsed) => $"{Math.Max(0, (int)(game.MainTime - elapsed).TotalMinutes)}:{Math.Max(0, (game.MainTime - elapsed).Seconds):00}";
        return $"黒 {Clock(game.BlackLiveElapsedTime)}  白 {Clock(game.WhiteLiveElapsedTime)}";
    }

    public IReadOnlyList<ApplicationLifecycleActivity> ActiveActivities() => _connections.Where(connection => connection.Busy).Select(connection =>
    {
        var selection = connection.ResumeSelection ?? _host.CaptureResumeSelection?.Invoke(connection.Player) ?? new Dictionary<string, string>();
        var game = connection.Observation;
        var playing = Playing(connection);
        return new ApplicationLifecycleActivity(new(connection.Id, "囲碁 / " + connection.Label, selection)
            { Description = connection.LifecycleInfo is { } info ? info.Entry + " / " + info.Destination : connection.Label },
            playing ? game!.BlackPlayerName + " vs " + game.WhitePlayerName : connection.Label + " / " + connection.Status,
            playing, playing, Remaining(connection), "棄権", playing ? game!.GameId.ToString() : null,
            !playing || selection.GetValueOrDefault("human") != bool.TrueString);
    }).ToArray();

    public IReadOnlyList<ApplicationResumeTarget> Configurations() => _connections
        .Where(connection => connection.ResumeSelection is not null)
        .Select(connection => new ApplicationResumeTarget(connection.Id, "囲碁 / " + connection.Label,
            connection.Busy ? connection.ResumeSelection! : _host.CaptureResumeSelection?.Invoke(connection.Player) ?? connection.ResumeSelection!)
        { Description = connection.LifecycleInfo is { } info ? info.Entry + " / " + info.Destination : connection.Label }).ToArray();

    public void RestoreConfiguration(ApplicationResumeTarget target)
    {
        var connection = FindLifecycleConnection(target.Id);
        if (connection.Busy) throw new InvalidOperationException("CGOS は既に稼働中です。");
        if (_host.RestoreResumeSelection is null) throw new InvalidOperationException("CGOS の再開設定に対応していません。");
        _host.RestoreResumeSelection(connection.Player, target.Selection);
        connection.ResumeSelection = target.Selection;
        var profile = _host.Profile();
        connection.LifecycleInfo = new(connection.Label, "囲碁", $"{profile.DisplayName} ({profile.Host}:{profile.Port})",
            connection.Player is { } player ? _host.EntryName(player) ?? "エントリー未指定" : "管理接続");
    }

    public void BeginShutdown(ApplicationLifecycleActivity activity, ApplicationShutdownChoice choice)
    {
        var connection = FindLifecycleConnection(activity.Target.Id);
        connection.DrainSent = connection.Player is not null && connection.Process.IsRunning && connection.Process.SupportsDrainAfterGame;
        if (connection.DrainSent && !SendCommand(connection.Player, "drain"))
            throw new IOException("CGOS の終了予約を送信できませんでした。");
        if (choice == ApplicationShutdownChoice.Discard && connection.Process.IsRunning && Playing(connection) &&
            connection.Observation!.GameId.ToString() == activity.MatchId &&
            !SendCommand(connection.Player, $"resign {connection.Observation.GameId}"))
            throw new IOException("CGOS の棄権を送信できませんでした。");
        if (!connection.DrainSent && !Playing(connection)) _ = StopFromToggle(connection);
    }

    public ApplicationLifecycleProgress ShutdownProgress(string id)
    {
        var connection = FindLifecycleConnection(id);
        if (!connection.Busy) return new(ApplicationLifecyclePhase.Complete, "終了しました");
        if (connection.StopTask is { IsFaulted: true }) return new(ApplicationLifecyclePhase.Failed, "CGOS を終了できませんでした");
        if (!connection.DrainSent && !Playing(connection) && connection.StopTask is null) _ = StopFromToggle(connection);
        return new(ApplicationLifecyclePhase.Pending, Playing(connection) ? "終局待ち" : "切断中", Remaining(connection));
    }

    public void BeginResume(ApplicationResumeTarget target)
    {
        var connection = FindLifecycleConnection(target.Id);
        if (connection.Busy || !_context.CanStart(connection.Id)) throw new InvalidOperationException("CGOS は既に稼働中です。");
        RestoreConfiguration(target);
        if (!_host.AllowConnection()) throw new InvalidOperationException("CGOS の接続先または Wi-Fi を確認してください。");
        var profile = _host.Profile();
        var player = connection.Player;
        var request = player is { } stone ? _host.PlayerStart(stone) : null;
        connection.IsHuman = request?.Human == true;
        var entry = player is { } entryStone ? _host.EntryName(entryStone) ?? "エントリー未指定" : "管理接続";
        connection.ResumeSelection = target.Selection;
        connection.LifecycleInfo = new(connection.Label, "囲碁", $"{profile.DisplayName} ({profile.Host}:{profile.Port})", entry);
        connection.CancelResumeRequested = false;
        connection.StoppedByRequest = false;
        connection.DrainSent = false;
        connection.StopTask = null;
        connection.Observation?.Reset();
        if (connection == _primary) { _submittedGameId = null; _submittedMoveCount = -1; }
        connection.Status = "STARTING";
        _hasStarted = true;
        connection.LifecycleStart = Task.Run(() => request is null ? connection.Process.StartAdmin(profile) :
            connection.Process.Start(profile, player == GoStone.Black ? request.Engine : null, player == GoStone.White ? request.Engine : null,
                request.LoginName, request.Password, request.Human));
    }

    private void CompleteLifecycleStart(Connection connection)
    {
        if (connection.LifecycleStart is not { IsCompleted: true } task) return;
        connection.LifecycleStart = null;
        try
        {
            var status = task.GetAwaiter().GetResult();
            _context.Started(connection.Id, connection.LifecycleInfo!);
            Publish(connection, status);
            if (connection.CancelResumeRequested) CancelResume(connection.Id);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { Publish(connection, "ERROR: " + error.Message); }
    }

    public ApplicationLifecycleProgress ResumeProgress(string id)
    {
        var connection = FindLifecycleConnection(id);
        if (connection.CancelResumeRequested)
        {
            if (!connection.Busy) return new(ApplicationLifecyclePhase.Cancelled, "中断しました");
            if (connection.LifecycleStart is null)
            {
                var progress = ShutdownProgress(id);
                if (progress.Phase == ApplicationLifecyclePhase.Failed) return progress;
            }
            return new(ApplicationLifecyclePhase.Pending, "中断中");
        }
        if (connection.LifecycleStart is not null) return new(ApplicationLifecyclePhase.Pending, "起動待ち");
        if (!connection.Process.IsRunning || connection.Status.StartsWith("ERROR", StringComparison.OrdinalIgnoreCase))
            return new(ApplicationLifecyclePhase.Failed, connection.Status);
        if (connection.Process.IsConnectionConfirmed || connection.Status.StartsWith("ADMIN READY", StringComparison.Ordinal))
            return new(ApplicationLifecyclePhase.Complete, "再接続しました");
        return new(ApplicationLifecyclePhase.Pending, connection.Status);
    }

    public void CancelResume(string id)
    {
        var connection = FindLifecycleConnection(id);
        connection.CancelResumeRequested = true;
        if (connection.LifecycleStart is null && connection.Process.IsRunning)
        {
            if (connection.Player is not null && connection.Process.SupportsDrainAfterGame)
            { connection.DrainSent = SendCommand(connection.Player, "drain"); }
            else if (!Playing(connection)) _ = StopFromToggle(connection);
        }
    }
}
