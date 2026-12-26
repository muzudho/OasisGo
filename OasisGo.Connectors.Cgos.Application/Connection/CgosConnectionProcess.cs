namespace KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Connect;

using KifuwarabeGo2026.GameOasis.Application.Profiles;
using OasisGo.Connectors.Cgos.Application;
using OasisGo.Connectors.Cgos.Protocol.Observability;
using OasisGo.Connectors.Cgos.Protocol.Compatibility;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

/// <summary>
/// ［ＣＧＯＳへの接続画面］の処理
/// </summary>
public sealed class CgosConnectionProcess : IDisposable
{
    private readonly Func<string?>? _registeredExecutable;
    private readonly string _logFolderName;
    private readonly CgosConnectionServices _services;
    private readonly object _outputLock = new();
    private readonly Queue<string> _recentOutput = new();
    private readonly Queue<string> _pendingOutput = new();
    private readonly List<string> _adminWaitingPlayers = new();
    private readonly List<Process> _processes = new();
    private DateTime _startedAt;
    private string _guiLogPath = "";
    private string _standardErrorLogPath = "";
    private string _status = "READY";
    private int _gtpResponseWaitCount;
    private DateTime? _gtpResponseWaitStartedAt;
    private bool _isStopping;
    private string? _structuredStatus;
    private DateTimeOffset? _reconnectAt;
    private bool _receivedStructuredRuntime;
    private bool _connectionConfirmed;
    private string _engineDescription = "";

    public bool IsRunning => _isStopping || _processes.Any(process => !process.HasExited);

    public bool IsStopping => _isStopping;
    public bool IsConnectionConfirmed { get { lock (_outputLock) return _connectionConfirmed; } }

    public bool SupportsDrainAfterGame
    {
        get
        {
            try
            {
                var executable = _processes.FirstOrDefault()?.StartInfo.FileName;
                if (string.IsNullOrWhiteSpace(executable)) return false;
                var workingDirectory = _processes[0].StartInfo.WorkingDirectory;
                var fullPath = Path.IsPathFullyQualified(executable) ? executable : Path.GetFullPath(executable, workingDirectory);
                var manifest = Path.Combine(Path.GetDirectoryName(fullPath)!, "connector.json");
                using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(manifest));
                return json.RootElement.TryGetProperty("capabilities", out var capabilities) &&
                    capabilities.EnumerateArray().Any(value => value.GetString() == "drain-after-game");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException or ArgumentException)
            { return false; }
        }
    }

    public string LogDirectory { get; private set; } = "";

    public string EngineDescription
    {
        get
        {
            lock (_outputLock) return _engineDescription;
        }
    }

    public string GtpResponseWaitDisplay
    {
        get
        {
            lock (_outputLock)
            {
                if (_gtpResponseWaitStartedAt is null)
                {
                    return "";
                }

                var elapsedSeconds = Math.Max(0, (int)(DateTime.Now - _gtpResponseWaitStartedAt.Value).TotalSeconds);
                return $"GTP WAIT #{_gtpResponseWaitCount:00} {elapsedSeconds / 60:00}:{elapsedSeconds % 60:00}";
            }
        }
    }

    public CgosConnectionProcess(
        CgosConnectionServices services,
        string logFolderName = "", Func<string?>? registeredExecutable = null)
    {
        _services = services;
        _logFolderName = logFolderName.Trim();
        _registeredExecutable = registeredExecutable;
    }

    public string LatestOutput
    {
        get
        {
            lock (_outputLock)
            {
                return _recentOutput.LastOrDefault() ?? "";
            }
        }
    }

    public IReadOnlyList<string> GetRecentOutput()
    {
        lock (_outputLock)
        {
            return _recentOutput.ToArray();
        }
    }

    /// <summary>
    /// GUI がまだ処理していない通信出力を取り出します。
    /// </summary>
    public IReadOnlyList<string> DrainOutput()
    {
        lock (_outputLock)
        {
            var output = _pendingOutput.ToArray();
            _pendingOutput.Clear();
            return output;
        }
    }

    public IReadOnlyList<string> GetAdminWaitingPlayers()
    {
        lock (_outputLock)
        {
            return _adminWaitingPlayers.ToArray();
        }
    }

    public string Start(
        CgosConnectionProfile profile,
        GtpEngineProfile? blackEngineProfile,
        GtpEngineProfile? whiteEngineProfile,
        string loginName = "",
        string password = "",
        bool humanMode = false)
    {
        if (IsRunning)
        {
            return "RUNNING";
        }

        if (!humanMode && blackEngineProfile is null && whiteEngineProfile is null)
        {
            throw new InvalidOperationException("Select at least one CGOS engine.");
        }

        DisposeProcess();
        ClearOutput();
        _guiLogPath = "";
        _standardErrorLogPath = "";
        _startedAt = DateTime.Now;
        _status = "STARTING";

        var repositoryRoot = FindRepositoryRoot();
        var executablePath = GetCgosCommunicationExecutablePath(repositoryRoot);
        var runLabel = humanMode
            ? "HumanPlayer"
            : blackEngineProfile is not null && whiteEngineProfile is null
            ? "BlackPlayer"
            : whiteEngineProfile is not null && blackEngineProfile is null
                ? "PracticePlayer"
                : "Players";
        LogDirectory = Path.Combine(_services.LogRootDirectory(), "Cgos", runLabel);
        Directory.CreateDirectory(LogDirectory);
        _guiLogPath = Path.Combine(LogDirectory, $"gui-{runLabel.ToLowerInvariant()}-{_startedAt:yyyyMMdd-HHmmss}.log");
        _standardErrorLogPath = Path.Combine(LogDirectory, $"standard-error-{runLabel.ToLowerInvariant()}-{_startedAt:yyyyMMdd-HHmmss}.log");
        ValidateCgosCommunicationExecutable(executablePath);

        try
        {
            if (humanMode)
            {
                StartProcess(profile, "black", null, loginName, password, repositoryRoot, executablePath, humanMode: true);
            }
            if (blackEngineProfile is not null)
            {
                StartProcess(profile, "black", blackEngineProfile, loginName, password, repositoryRoot, executablePath);
            }

            if (whiteEngineProfile is not null)
            {
                StartProcess(profile, "white", whiteEngineProfile, loginName, password, repositoryRoot, executablePath);
            }
        }
        catch
        {
            StopImmediately();
            throw;
        }

        _status = "STARTING";
        return _status;
    }

    public string StartAdmin(CgosConnectionProfile profile)
    {
        if (IsRunning)
        {
            return "RUNNING";
        }

        DisposeProcess();
        ClearOutput();
        _guiLogPath = "";
        _standardErrorLogPath = "";
        _startedAt = DateTime.Now;
        _status = "ADMIN STARTING";

        var repositoryRoot = FindRepositoryRoot();
        var executablePath = GetCgosCommunicationExecutablePath(repositoryRoot);

        LogDirectory = Path.Combine(_services.LogRootDirectory(), "Cgos", "Admin");
        Directory.CreateDirectory(LogDirectory);
        _guiLogPath = Path.Combine(LogDirectory, $"gui-admin-{_startedAt:yyyyMMdd-HHmmss}.log");
        _standardErrorLogPath = Path.Combine(LogDirectory, $"standard-error-admin-{_startedAt:yyyyMMdd-HHmmss}.log");
        ValidateCgosCommunicationExecutable(executablePath);

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = repositoryRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add("--host");
        startInfo.ArgumentList.Add(profile.Host);
        startInfo.ArgumentList.Add("--port");
        startInfo.ArgumentList.Add(profile.Port.ToString());
        startInfo.ArgumentList.Add("--admin");
        startInfo.ArgumentList.Add("--log-directory");
        startInfo.ArgumentList.Add(LogDirectory);
        AddParentProcessArguments(startInfo);

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true,
        };
        process.OutputDataReceived += (_, e) => AddOutput(e.Data);
        process.ErrorDataReceived += (_, e) => AddOutput(e.Data, isError: true);

        if (!process.Start())
        {
            process.Dispose();
            throw new InvalidOperationException("Could not start CGOS admin process.");
        }

        _processes.Add(process);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        AddOutput($"# Started CGOS admin process. pid={process.Id}");
        AddOutput("# Communication executable: " + executablePath);
        return _status;
    }

    public string SendCommand(string command)
    {
        if (!IsRunning)
        {
            return "ADMIN STOPPED";
        }

        var process = _processes.FirstOrDefault(process => !process.HasExited);
        if (process is null)
        {
            return "ADMIN STOPPED";
        }

        if (command.Trim().Equals("who", StringComparison.OrdinalIgnoreCase))
        {
            lock (_outputLock)
            {
                _adminWaitingPlayers.Clear();
            }
        }

        process.StandardInput.WriteLine(command);
        process.StandardInput.Flush();
        AddOutput("# Sent admin command: " + command);
        return "SENT " + command.ToUpperInvariant();
    }

    private void StartProcess(CgosConnectionProfile profile, string account, GtpEngineProfile? engineProfile, string loginName, string password, string repositoryRoot, string executablePath, bool humanMode = false)
    {
        var engineLaunch = !humanMode ? engineProfile?.GetLaunchConfiguration() : null;
        var enginePath = engineLaunch?.ResolveExecutable();
        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = enginePath is not null ? engineLaunch!.GetWorkingDirectory(enginePath) : repositoryRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add("--host");
        startInfo.ArgumentList.Add(profile.Host);
        startInfo.ArgumentList.Add("--port");
        startInfo.ArgumentList.Add(profile.Port.ToString());
        startInfo.ArgumentList.Add("--account");
        startInfo.ArgumentList.Add(account);
        if (!string.IsNullOrEmpty(loginName))
        {
            startInfo.ArgumentList.Add("--login-name");
            startInfo.ArgumentList.Add(loginName);
        }
        if (!string.IsNullOrEmpty(password))
        {
            startInfo.ArgumentList.Add("--password");
            startInfo.ArgumentList.Add(password);
        }
        startInfo.ArgumentList.Add("--log-directory");
        startInfo.ArgumentList.Add(LogDirectory);
        var engineCommand = "";
        if (humanMode)
        {
            startInfo.ArgumentList.Add("--human");
        }
        else if (engineProfile is not null)
        {
            engineCommand = CreateEngineCommand(enginePath ?? engineProfile.ExecutablePath, engineProfile.Arguments);
            startInfo.ArgumentList.Add("--engine-command");
            startInfo.ArgumentList.Add(engineCommand);
            foreach (var option in engineProfile.GuiOptions)
            {
                startInfo.ArgumentList.Add("--engine-option");
                startInfo.ArgumentList.Add($"{option.Key}={option.Value}");
            }
        }
        AddParentProcessArguments(startInfo);

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true,
        };
        process.OutputDataReceived += (_, e) => AddOutput(e.Data);
        process.ErrorDataReceived += (_, e) => AddOutput(e.Data, isError: true);

        if (!process.Start())
        {
            process.Dispose();
            DisposeProcess();
            throw new InvalidOperationException("Could not start CGOS communication process.");
        }

        _processes.Add(process);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        AddOutput($"# Started CGOS {account} communication process. pid={process.Id}");
        AddOutput("# Communication executable: " + executablePath);
        AddOutput(humanMode ? "# Human player mode" : "# Engine command: " + engineCommand);
    }

    public string RefreshStatus()
    {
        if (_processes.Count == 0)
        {
            return _status;
        }

        if (_processes.All(process => process.HasExited))
        {
            _status = _processes.All(process => process.ExitCode == 0) ? "EXITED 0" : "ERROR";
            return _status;
        }

        lock (_outputLock)
        {
            _status = _reconnectAt is { } retryAt
                ? $"RECONNECTING / あと {Math.Max(0, Math.Ceiling((retryAt - DateTimeOffset.UtcNow).TotalSeconds))} 秒"
                : _structuredStatus ?? DeriveRunningStatus(GetRecentOutput());
            return _status;
        }
    }

    public async Task StopAsync()
    {
        if (_isStopping || _processes.Count == 0)
        {
            return;
        }

        _isStopping = true;
        _status = "STOPPING";
        AddOutput("# Stop requested.");
        var processes = _processes.ToArray();
        try
        {
            foreach (var process in processes)
            {
                RequestStop(process);
            }

            await Task.WhenAll(processes.Select(WaitForExitOrKillAsync));

            // ここで Process.Dispose() すると、MonoGame の Update が同時に RefreshStatus() から
            // HasExited / ExitCode を参照した場合、Windows の無効なハンドル (0xc0000008) で
            // GUI 全体がネイティブクラッシュすることがある。終了済み Process は一覧に保持し、
            // 次回 Start/StartAdmin またはアプリ終了時の Dispose() で安全に回収する。
            _status = "STOPPED";
        }
        finally
        {
            _isStopping = false;
        }
    }

    private static void RequestStop(Process process)
    {
        if (process.HasExited)
        {
            return;
        }

        try
        {
            process.StandardInput.WriteLine("quit");
            process.StandardInput.Flush();
        }
        catch (InvalidOperationException)
        {
        }
        catch (IOException)
        {
        }
    }

    private static async Task WaitForExitOrKillAsync(Process process)
    {
        if (process.HasExited)
        {
            return;
        }

        try
        {
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));
        }
        catch (TimeoutException)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
            }
        }
    }

    private void StopImmediately()
    {
        foreach (var process in _processes)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
            }
        }

        _status = "STOPPED";
        DisposeProcess();
    }

    public string OpenLog(string app, bool openStandardError)
    {
        var targetPath = GetLogTargetPath(openStandardError, allowGuiFallback: !openStandardError);

        var opensFile = File.Exists(targetPath);
        string openedWith;
        if (!opensFile)
        {
            _services.OpenDirectory(targetPath);
            openedWith = "file manager";
        }
        else if (string.IsNullOrWhiteSpace(app))
        {
            _services.OpenTextFile(targetPath);
            openedWith = "text editor";
        }
        else
        {
            openedWith = _services.OpenFileWithPreferredApplication(targetPath, app.Trim())
                ? app.Trim()
                : "default application";
        }

        var openedName = File.Exists(targetPath) ? Path.GetFileName(targetPath) : targetPath;
        AddOutput($"# Opened {(openStandardError ? "standard error" : "CGOS")} log with {openedWith}: {openedName}");
        return openStandardError ? "OPENED STDERR LOG" : "OPENED LOG";
    }

    public string TailLogWithPowerShell(bool openStandardError)
    {
        var targetPath = GetLogTargetPath(openStandardError, allowGuiFallback: true);
        if (!File.Exists(targetPath))
        {
            targetPath = EnsureGuiLogFile();
        }

        _services.TailTextFile(targetPath, "CGOS log tail");

        AddOutput("# Tailing CGOS log with PowerShell: " + Path.GetFileName(targetPath));
        return openStandardError ? "TAIL STDERR LOG" : "TAIL LOG";
    }

    public void Dispose()
    {
        StopImmediately();
    }

    private void DisposeProcess()
    {
        foreach (var process in _processes)
        {
            process.Dispose();
        }

        _processes.Clear();
    }

    /// <summary>
    /// 出力のクリアー
    /// </summary>
    private void ClearOutput()
    {
        lock (_outputLock)
        {
            _recentOutput.Clear();
            _pendingOutput.Clear();
            _adminWaitingPlayers.Clear();
            _gtpResponseWaitCount = 0;
            _gtpResponseWaitStartedAt = null;
            _structuredStatus = null;
            _reconnectAt = null;
            _engineDescription = "";
            _receivedStructuredRuntime = false;
            _connectionConfirmed = false;
        }
    }

    private static string GetLatestCgosLogPath(string logDirectory)
    {
        return GetCgosLogPaths(logDirectory).FirstOrDefault() ?? "";
    }

    private static IReadOnlyList<string> GetCgosLogPaths(string logDirectory)
    {
        if (string.IsNullOrWhiteSpace(logDirectory) || !Directory.Exists(logDirectory))
        {
            return [];
        }

        try
        {
            return Directory.EnumerateFiles(logDirectory, "cgos-*.log")
                .Select(path => new FileInfo(path))
                .OrderByDescending(file => file.LastWriteTime)
                .Take(4)
                .Select(file => file.FullName)
                .ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return [];
        }
    }

    private string GetStandardErrorLogPath(string logDirectory)
    {
        if (!string.IsNullOrWhiteSpace(_standardErrorLogPath) && File.Exists(_standardErrorLogPath))
        {
            return _standardErrorLogPath;
        }

        return GetLatestStandardErrorLogPath(logDirectory);
    }

    private static string GetLatestStandardErrorLogPath(string logDirectory)
    {
        if (string.IsNullOrWhiteSpace(logDirectory) || !Directory.Exists(logDirectory))
        {
            return "";
        }

        try
        {
            return Directory.EnumerateFiles(logDirectory, "standard-error-*.log")
                .Select(path => new FileInfo(path))
                .OrderByDescending(file => file.LastWriteTime)
                .FirstOrDefault()
                ?.FullName ?? "";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return "";
        }
    }

    /// <summary>
    /// 出力の追加
    /// </summary>
    /// <param name="line"></param>
    /// <param name="isError"></param>
    private void AddOutput(string? line, bool isError = false)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        var trimmedLine = line.Trim();
        CgosNotificationJsonLines.TryParse(trimmedLine, out var notification);
        var displayLine = FormatDisplayLine(trimmedLine, isError);
        lock (_outputLock)
        {
            if (notification is not null) ApplyStructuredNotification(notification);
            UpdateGtpResponseWait(displayLine);
            TryAddAdminWaitingPlayer(displayLine);
            if (isError)
            {
                AppendStandardErrorLog(displayLine);
            }

            AppendGuiLog(displayLine);
            _recentOutput.Enqueue(displayLine);
            _pendingOutput.Enqueue(displayLine);
            while (_recentOutput.Count > 8)
            {
                _recentOutput.Dequeue();
            }
        }
    }

    private void ApplyStructuredNotification(CgosNotification notification)
    {
        switch (notification)
        {
            case CgosSetupNotification:
                _connectionConfirmed = true;
                _structuredStatus = "SETUP";
                break;
            case CgosPlayNotification { IsGenerated: true }:
                _structuredStatus = "GENMOVE DONE";
                break;
            case CgosPlayNotification:
                _structuredStatus = "PLAY";
                break;
            case CgosGameOverNotification:
                _engineDescription = "";
                _structuredStatus = "GAME OVER";
                break;
            case CgosRuntimeNotification { State: CgosRuntimeState.EngineDescription } description:
                _engineDescription = description.Detail ?? "";
                break;
            case CgosRuntimeNotification runtime:
                if (runtime.State == CgosRuntimeState.Ready) _connectionConfirmed = true;
                if (runtime.State is CgosRuntimeState.Closed or CgosRuntimeState.Error or CgosRuntimeState.Reconnecting)
                {
                    _connectionConfirmed = false;
                    _engineDescription = "";
                    _gtpResponseWaitStartedAt = null;
                }
                _reconnectAt = runtime.State == CgosRuntimeState.Reconnecting &&
                    DateTimeOffset.TryParseExact(runtime.Detail, "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var retryAt)
                    ? retryAt : null;
                _receivedStructuredRuntime = true;
                _structuredStatus = runtime.State switch
                {
                    CgosRuntimeState.Connecting => "CONNECTING",
                    CgosRuntimeState.Connected => "CONNECTED",
                    CgosRuntimeState.Protocol => "PROTOCOL",
                    CgosRuntimeState.Login => "LOGIN",
                    CgosRuntimeState.Ready => "RUNNING",
                    CgosRuntimeState.GtpWait => "GTP WAIT",
                    CgosRuntimeState.Running => "RUNNING",
                    CgosRuntimeState.Closed => "CLOSED",
                    CgosRuntimeState.Error => "ERROR",
                    CgosRuntimeState.Reconnecting => "RECONNECTING",
                    _ => _structuredStatus,
                };
                if (runtime.State == CgosRuntimeState.GtpWait)
                {
                    _gtpResponseWaitCount++;
                    _gtpResponseWaitStartedAt = DateTime.Now;
                }
                else if (runtime.State == CgosRuntimeState.Running)
                {
                    _gtpResponseWaitStartedAt = null;
                }
                break;
        }
    }

    private void UpdateGtpResponseWait(string displayLine)
    {
        if (_receivedStructuredRuntime) return;
        switch (CgosLegacyRuntimeLogAdapter.GetGtpWaitTransition(displayLine))
        {
            case CgosLegacyGtpWaitTransition.Started:
                _gtpResponseWaitCount++;
                _gtpResponseWaitStartedAt = DateTime.Now;
                break;
            case CgosLegacyGtpWaitTransition.Completed:
                _gtpResponseWaitStartedAt = null;
                break;
        }
    }

    private void TryAddAdminWaitingPlayer(string displayLine)
    {
        if (CgosLegacyRuntimeLogAdapter.TryGetWaitingPlayer(displayLine, out var player) &&
            !_adminWaitingPlayers.Contains(player, StringComparer.OrdinalIgnoreCase))
        {
            _adminWaitingPlayers.Add(player);
        }
    }

    private string EnsureGuiLogFile()
    {
        if (string.IsNullOrWhiteSpace(_guiLogPath))
        {
            Directory.CreateDirectory(LogDirectory);
            var label = string.IsNullOrWhiteSpace(_logFolderName) ? "cgos" : _logFolderName.ToLowerInvariant();
            _guiLogPath = Path.Combine(LogDirectory, $"gui-{label}-{DateTime.Now:yyyyMMdd-HHmmss}.log");
        }

        AppendGuiLog("# Log file opened before a CGOS communication log was available.");
        return _guiLogPath;
    }

    private string GetLogTargetPath(bool openStandardError, bool allowGuiFallback)
    {
        if (string.IsNullOrWhiteSpace(LogDirectory))
        {
            LogDirectory = GetDefaultLogDirectory();
        }

        Directory.CreateDirectory(LogDirectory);

        var targetPath = openStandardError
            ? GetStandardErrorLogPath(LogDirectory)
            : GetCurrentRunCgosLogPath(LogDirectory);

        if (string.IsNullOrWhiteSpace(targetPath))
        {
            targetPath = openStandardError
                ? GetLatestStandardErrorLogPath(LogDirectory)
                : GetLatestCgosLogPath(LogDirectory);
        }

        if (string.IsNullOrWhiteSpace(targetPath) && allowGuiFallback)
        {
            targetPath = EnsureGuiLogFile();
        }

        return string.IsNullOrWhiteSpace(targetPath) ? LogDirectory : targetPath;
    }

    private string GetCurrentRunCgosLogPath(string logDirectory)
    {
        if (string.IsNullOrWhiteSpace(logDirectory) || !Directory.Exists(logDirectory))
        {
            return "";
        }

        try
        {
            return Directory.EnumerateFiles(logDirectory, "cgos-*.log")
                .Select(path => new FileInfo(path))
                .Where(file => _startedAt == default || file.LastWriteTime >= _startedAt.AddSeconds(-1))
                .OrderByDescending(file => file.LastWriteTime)
                .FirstOrDefault()
                ?.FullName ?? "";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return "";
        }
    }

    private void AppendGuiLog(string displayLine)
    {
        if (string.IsNullOrWhiteSpace(_guiLogPath))
        {
            return;
        }

        try
        {
            File.AppendAllText(
                _guiLogPath,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {displayLine}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void AppendStandardErrorLog(string displayLine)
    {
        if (string.IsNullOrWhiteSpace(_standardErrorLogPath))
        {
            return;
        }

        try
        {
            File.AppendAllText(
                _standardErrorLogPath,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {displayLine}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string DeriveRunningStatus(IReadOnlyList<string> output)
    {
        return CgosLegacyRuntimeLogAdapter.DeriveProcessState(output) switch
        {
            CgosLegacyProcessState.Starting => "STARTING",
            CgosLegacyProcessState.Connecting => "CONNECTING",
            CgosLegacyProcessState.Protocol => "PROTOCOL",
            CgosLegacyProcessState.Login => "LOGIN",
            CgosLegacyProcessState.AdminReady => "ADMIN READY",
            CgosLegacyProcessState.AdminCommand => "ADMIN COMMAND",
            CgosLegacyProcessState.Setup => "SETUP",
            CgosLegacyProcessState.Play => "PLAY",
            CgosLegacyProcessState.GenMove => "GENMOVE",
            CgosLegacyProcessState.GtpWait => "GTP WAIT",
            CgosLegacyProcessState.GenMoveDone => "GENMOVE DONE",
            CgosLegacyProcessState.GameOver => "GAME OVER",
            CgosLegacyProcessState.Closed => "CLOSED",
            CgosLegacyProcessState.Error => "ERROR",
            _ => "RUNNING",
        };
    }

    private static string FormatDisplayLine(string line, bool isError)
    {
        if (isError)
        {
            return "# [StandardError] " + StripDisplayPrefix(line);
        }

        var messageStart = line.IndexOf("] ", StringComparison.Ordinal);
        if (messageStart >= 0 && messageStart + 2 < line.Length)
        {
            var prefix = line[..(messageStart + 2)];
            var message = line[(messageStart + 2)..];
            if (message.StartsWith("# ", StringComparison.Ordinal) ||
                message.StartsWith("< ", StringComparison.Ordinal) ||
                message.StartsWith("> ", StringComparison.Ordinal))
            {
                return prefix + message;
            }

            return prefix + "# " + message;
        }

        if (line.StartsWith("# ", StringComparison.Ordinal) ||
            line.StartsWith("< ", StringComparison.Ordinal) ||
            line.StartsWith("> ", StringComparison.Ordinal))
        {
            return line;
        }

        return "# " + line;
    }

    private static string StripDisplayPrefix(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.StartsWith("# [StandardError] ", StringComparison.Ordinal))
        {
            return trimmed["# [StandardError] ".Length..];
        }

        if (trimmed.StartsWith("# [Error] ", StringComparison.Ordinal))
        {
            return trimmed["# [Error] ".Length..];
        }

        if (trimmed.StartsWith("# ", StringComparison.Ordinal) ||
            trimmed.StartsWith("< ", StringComparison.Ordinal) ||
            trimmed.StartsWith("> ", StringComparison.Ordinal))
        {
            return trimmed[2..].TrimStart();
        }

        return trimmed;
    }

    private static string CreateEngineCommand(string path, string arguments)
    {
        var command = QuoteCommandPart(path);
        if (Path.GetExtension(path).Equals(".dll", StringComparison.OrdinalIgnoreCase)) command = "dotnet " + command;
        if (!string.IsNullOrWhiteSpace(arguments))
        {
            command += " " + arguments.Trim();
        }

        return command;
    }

    private static string QuoteCommandPart(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "\"\"";
        }

        var trimmed = text.Trim();
        return trimmed.Contains(' ') || trimmed.Contains('\t')
            ? "\"" + trimmed.Replace("\"", "\"\"") + "\""
            : trimmed;
    }

    private void ValidateCgosCommunicationExecutable(string executablePath)
    {
        var directory = Path.GetDirectoryName(executablePath) ?? "";
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(executablePath);
        var requiredPaths = new[]
        {
            executablePath,
            Path.Combine(directory, fileNameWithoutExtension + ".dll"),
            Path.Combine(directory, fileNameWithoutExtension + ".deps.json"),
            Path.Combine(directory, fileNameWithoutExtension + ".runtimeconfig.json"),
        };

        var missingPaths = requiredPaths
            .Where(path => !File.Exists(path))
            .ToArray();
        if (missingPaths.Length == 0)
        {
            return;
        }

        AddOutput("# CGOS communication executable is incomplete.");
        foreach (var missingPath in missingPaths)
        {
            AddOutput("# Missing CGOS communication runtime file: " + missingPath);
        }

        throw new FileNotFoundException(
            "CGOS communication executable is incomplete. Build OasisGo.Connectors.Cgos.Host first. Missing: " +
            string.Join(", ", missingPaths.Select(Path.GetFileName)),
            missingPaths[0]);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "GameOasis.slnx")) ||
                File.Exists(Path.Combine(directory.FullName, "KifuwarabeGo2026.slnx")) ||
                File.Exists(Path.Combine(directory.FullName, "OasisGo.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
    }

    private string GetDefaultLogDirectory()
    {
        var baseDirectory = Path.Combine(_services.LogRootDirectory(), "Cgos");
        return string.IsNullOrWhiteSpace(_logFolderName)
            ? baseDirectory
            : Path.Combine(baseDirectory, _logFolderName);
    }

    private string GetCgosCommunicationExecutablePath(string repositoryRoot)
    {
        var registered = _registeredExecutable?.Invoke();
        if (!string.IsNullOrWhiteSpace(registered)) return Path.GetFullPath(registered);
        var executableFileName = _services.ExecutableFileName(
            "KifuwarabeGo2026.Reference.Communication.Cgos.Host");
        var bundledExecutablePath = Path.Combine(
            AppContext.BaseDirectory,
            "Tools",
            "Cgos",
            executableFileName);
        if (File.Exists(bundledExecutablePath))
        {
            return bundledExecutablePath;
        }

#if DEBUG
        const string buildConfiguration = "Debug";
#else
        const string buildConfiguration = "Release";
#endif
        var sourceRoot = File.Exists(Path.Combine(repositoryRoot, "OasisGo.slnx"))
                ? repositoryRoot
                : Path.Combine(repositoryRoot, "OasisGo");
        return Path.Combine(
            sourceRoot,
            "OasisGo.Connectors.Cgos.Host",
            "bin",
            buildConfiguration,
            "net8.0",
            executableFileName);
    }

    private static void AddParentProcessArguments(ProcessStartInfo startInfo)
    {
        using var currentProcess = Process.GetCurrentProcess();
        startInfo.ArgumentList.Add("--parent-process-id");
        startInfo.ArgumentList.Add(currentProcess.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--parent-process-start-time");
        startInfo.ArgumentList.Add(currentProcess.StartTime.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
