namespace OasisGo.Connectors.Cgos.Protocol.Client;

using System.Net.Sockets;
using System.Text;
using OasisGo.Connectors.Cgos.Protocol.Protocol;

/// <summary>Owns one CGOS TCP connection, login exchange, and typed line transport.</summary>
public sealed class CgosNetworkSession
{
    private readonly CgosConnectionOptions _options;
    private readonly CgosCredentials _credentials;
    private readonly Action<string> _log;
    private readonly Action<CgosNetworkEvent> _notify;
    private StreamWriter? _writer;
    private bool _quitSent;
    public bool IsAuthenticated { get; private set; }

    public CgosNetworkSession(
        CgosConnectionOptions options,
        CgosCredentials credentials,
        Action<string>? log = null,
        Action<CgosNetworkEvent>? notify = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
        _log = log ?? (_ => { });
        _notify = notify ?? (_ => { });
        if (string.IsNullOrWhiteSpace(options.Host)) throw new ArgumentException("A CGOS host is required.", nameof(options));
        if (options.Port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(options), options.Port, "CGOS port is invalid.");
    }

    public bool ServerSupportsAnalyze { get; private set; }

    public Task RunAsync(
        Func<CgosServerMessage, CancellationToken, Task> handleMessageAsync,
        Func<CancellationToken, Task>? passwordSentAsync,
        CancellationToken cancellationToken) => RunAsync(handleMessageAsync, passwordSentAsync, cancellationToken, null);

    public async Task RunAsync(
        Func<CgosServerMessage, CancellationToken, Task> handleMessageAsync,
        Func<CancellationToken, Task>? passwordSentAsync,
        CancellationToken cancellationToken,
        Func<bool>? gracefulCancellation)
    {
        ArgumentNullException.ThrowIfNull(handleMessageAsync);
        var connectTimeout = _options.ConnectTimeout ?? TimeSpan.FromSeconds(15);
        var firstLineTimeout = _options.FirstServerLineTimeout ?? TimeSpan.FromSeconds(15);
        using var tcp = new TcpClient();
        _notify(new CgosNetworkEvent(CgosNetworkEventKind.Connecting, _options.Host));
        _log($"# Connecting to {_options.Host}:{_options.Port}.");
        await TransportAsync(() => tcp.ConnectAsync(_options.Host, _options.Port, cancellationToken).AsTask()
            .WaitAsync(connectTimeout, cancellationToken));
        _notify(new CgosNetworkEvent(CgosNetworkEventKind.Connected, _options.Host));
        await using var stream = tcp.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n", AutoFlush = true };
        _writer = writer;
        var receivedAnyLine = false;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                string? line = null;
                await TransportAsync(async () =>
                {
                    var readTask = reader.ReadLineAsync(cancellationToken).AsTask();
                    line = receivedAnyLine ? await readTask : await readTask.WaitAsync(firstLineTimeout, cancellationToken);
                });
                if (line is null)
                {
                    return;
                }
                line = line.Trim();
                if (line.Length == 0) continue;
                receivedAnyLine = true;
                _log("> " + line);
                var message = CgosServerMessageParser.Parse(line);
                if (message is CgosServerError error) throw new InvalidOperationException("CGOS error: " + error.Message);
                if (message is CgosLoginAccepted or CgosMatchSetup) IsAuthenticated = true;
                if (await HandleLoginAsync(message, passwordSentAsync, cancellationToken)) continue;
                await handleMessageAsync(message, cancellationToken);
            }
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested || gracefulCancellation?.Invoke() == true)
            {
                try { await SendQuitAsync().WaitAsync(TimeSpan.FromSeconds(3)); }
                catch (Exception exception) when (exception is IOException or InvalidOperationException or ObjectDisposedException or TimeoutException)
                {
                    _log("# Could not send CGOS quit: " + exception.Message);
                }
            }
            _writer = null;
            _notify(new CgosNetworkEvent(CgosNetworkEventKind.Closed));
        }
    }

    public async Task SendAsync(CgosClientCommand command)
    {
        var writer = _writer ?? throw new InvalidOperationException("CGOS is not connected.");
        var line = CgosClientCommandFormatter.Format(command);
        await TransportAsync(() => writer.WriteLineAsync(line));
        _log("< " + CgosClientCommandFormatter.FormatForLog(command));
    }

    public async Task SendQuitAsync()
    {
        if (_writer is null || _quitSent) return;
        await SendAsync(new CgosQuit());
        _quitSent = true;
    }

    private static async Task TransportAsync(Func<Task> operation)
    {
        try { await operation(); }
        catch (Exception error) when (error is TimeoutException ||
            error is SocketException socket && IsTransient(socket) ||
            error is IOException io && (io.InnerException is not SocketException cause || IsTransient(cause)))
        {
            throw new CgosTransportException(error.Message, error);
        }
    }

    private static bool IsTransient(SocketException error) => error.SocketErrorCode is
        SocketError.NetworkDown or SocketError.NetworkUnreachable or SocketError.NetworkReset or
        SocketError.HostDown or SocketError.HostUnreachable or SocketError.ConnectionAborted or
        SocketError.ConnectionReset or SocketError.ConnectionRefused or SocketError.NotConnected or
        SocketError.Shutdown or SocketError.TimedOut or SocketError.TryAgain;

    private async Task<bool> HandleLoginAsync(
        CgosServerMessage message,
        Func<CancellationToken, Task>? passwordSentAsync,
        CancellationToken cancellationToken)
    {
        switch (message)
        {
            case CgosProtocolAdvertised protocol:
                _notify(new CgosNetworkEvent(CgosNetworkEventKind.Protocol));
                ServerSupportsAnalyze = protocol.SupportsGenMoveAnalyze;
                await SendAsync(new CgosClientIdentity("e1", ServerSupportsAnalyze));
                return true;
            case CgosUsernameRequested:
                await SendAsync(new CgosUsername(_credentials.Username));
                return true;
            case CgosPasswordRequested:
                _notify(new CgosNetworkEvent(CgosNetworkEventKind.Login));
                await SendAsync(new CgosPassword(_credentials.Password));
                if (passwordSentAsync is not null) await passwordSentAsync(cancellationToken);
                return true;
            case CgosLoginAccepted:
                _notify(new CgosNetworkEvent(CgosNetworkEventKind.Ready));
                return false;
            default:
                return false;
        }
    }
}

public enum CgosNetworkEventKind { Connecting, Connected, Protocol, Login, Ready, Closed }

public sealed record CgosNetworkEvent(CgosNetworkEventKind Kind, string? Detail = null);

public sealed class CgosTransportException(string message, Exception? inner = null) : IOException(message, inner);
