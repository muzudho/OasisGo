namespace OasisGo.Connectors.Cgos.Application;

using GameOasis.Shared.EngineSelector;

public static class CgosEngineProtocol
{
    public const string Id = "gtp";

    public static Task<EngineProtocolCheckResult> CheckAsync(EngineLaunchConfiguration engine) =>
        EngineProtocolCheck.RunAsync(engine, "protocol_version", line =>
            line.Length > 2 && line[0] == '=' && char.IsWhiteSpace(line[1]) &&
            int.TryParse(line[2..].Trim(), out var version) && version >= 1);
}
