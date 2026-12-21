namespace OasisGo.Connectors.Cgos.Gui.Module;

using System.ComponentModel;
using System.Diagnostics;
using OasisGo.Connectors.Cgos.Application;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;

/// <summary>Owns the viewer process and its private live projection, independently of lobby screens.</summary>
internal sealed class CgosExternalWatch(Action<string, string> log) : IDisposable
{
    public enum UpdateResult { Active, Closed, Failed, DetailsRequested }
    private const string HostName = "KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows";
    private Process? _process;
    private string? _path;
    private CgosWatchSnapshot? _last;
    public bool IsOpen => _process is { HasExited: false };

    public bool TryOpen(CgosGameObservation observation)
    {
        if (IsOpen) return true;
        Dispose();
        var executable = ResolveHost();
        if (executable is null) return false;
        try
        {
            _path = Path.Combine(Path.GetTempPath(), $"oasis-go-watch-{Guid.NewGuid():N}.json");
            Publish(observation, force: true);
            var isAssembly = executable.EndsWith(".dll", StringComparison.OrdinalIgnoreCase);
            var start = new ProcessStartInfo(isAssembly ? "dotnet" : executable)
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(executable)!,
            };
            if (isAssembly) start.ArgumentList.Add(executable);
            start.ArgumentList.Add("--cgos-watch");
            start.ArgumentList.Add(_path);
            start.ArgumentList.Add(Environment.ProcessId.ToString());
            _process = Process.Start(start) ?? throw new IOException("CGOS viewer could not be started.");
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            log("CGOS viewer start failed", error.Message);
            Dispose();
            return false;
        }
    }

    public UpdateResult Update(CgosGameObservation observation)
    {
        if (_path is { } currentPath && File.Exists(currentPath + ".details"))
        {
            try
            {
                var requested = File.ReadAllText(currentPath + ".details");
                File.Delete(currentPath + ".details");
                if (requested == observation.GameId.ToString(System.Globalization.CultureInfo.InvariantCulture))
                {
                    Dispose();
                    return UpdateResult.DetailsRequested;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (!IsOpen)
        {
            if (_process is null) return UpdateResult.Active;
            var failed = _process.ExitCode != 0;
            if (failed) log("CGOS viewer ended unexpectedly", $"exitCode={_process.ExitCode}");
            Dispose();
            return failed ? UpdateResult.Failed : UpdateResult.Closed;
        }
        try { Publish(observation, force: false); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { log("CGOS viewer update failed", error.Message); }
        return UpdateResult.Active;
    }

    private void Publish(CgosGameObservation observation, bool force)
    {
        if (_path is null) return;
        if (!force && _last is { } last && last.GameId == observation.GameId && last.StartedAt == observation.StartedAt &&
            last.MoveCount == observation.MoveCount && last.Started == observation.IsStarted && last.Finished == observation.IsFinished &&
            last.Interrupted == observation.IsInterrupted && DateTimeOffset.UtcNow - last.UpdatedAt < TimeSpan.FromSeconds(1)) return;
        var snapshot = CgosWatchSnapshot.Capture(observation);
        snapshot.Write(_path);
        _last = snapshot;
    }

    public void Dispose()
    {
        _process?.Dispose();
        _process = null;
        if (_path is { } path)
        {
            try { File.Delete(path); File.Delete(path + ".details"); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { log("CGOS viewer cleanup failed", error.Message); }
        }
        _path = null;
        _last = null;
    }

    private static string? ResolveHost()
    {
        foreach (var name in new[] { HostName + ".exe", HostName + ".dll" })
        {
            var bundled = Path.Combine(AppContext.BaseDirectory, name);
            if (File.Exists(bundled)) return bundled;
        }
#if DEBUG
        const string configuration = "Debug";
#else
        const string configuration = "Release";
#endif
        for (var parent = new DirectoryInfo(AppContext.BaseDirectory); parent is not null; parent = parent.Parent)
        {
            var host = Path.Combine(parent.FullName, "OasisGo", HostName, "bin", configuration, "net8.0", HostName + ".dll");
            if (File.Exists(host)) return host;
        }
        return null;
    }
}
