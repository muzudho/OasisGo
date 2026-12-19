namespace KifuwarabeGo2026.FormalAdapter.Gtp;

using global::GameOasis.Shared.EngineSelector;

public static class GoEngineProtocol
{
    public const string Id = "gtp";

    public static Task<EngineProtocolCheckResult> CheckAsync(EngineLaunchConfiguration launch, TimeSpan? maximumWait,
        CancellationToken cancellation) => EngineProtocolCheck.RunAsync(launch, "protocol_version", line =>
        line.Length > 2 && line[0] == '=' && char.IsWhiteSpace(line[1]) &&
        int.TryParse(line[2..].Trim(), out var version) && version >= 1,
        maximumWait is { } wait && wait < TimeSpan.FromSeconds(10) ? wait : TimeSpan.FromSeconds(10), cancellation);
}
