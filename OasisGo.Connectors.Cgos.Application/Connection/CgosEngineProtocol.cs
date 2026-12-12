namespace OasisGo.Connectors.Cgos.Application;

using GameOasis.Shared.EngineSelector;

public static class CgosEngineProtocol
{
    public const string Id = EngineProtocolProbe.Gtp;

    public static Task<EngineProtocolCheckResult> CheckAsync(EngineLaunchConfiguration engine) =>
        EngineProtocolProbe.CheckAsync(engine, Id);
}
