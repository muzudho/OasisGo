namespace OasisGo.Connectors.Cgos.Application;

using GameOasis.Shared.EngineSelector;
using KifuwarabeGo2026.FormalAdapter.Gtp;

public static class CgosEngineProtocol
{
    public const string Id = GoEngineProtocol.Id;

    public static Task<EngineProtocolCheckResult> CheckAsync(EngineLaunchConfiguration engine) =>
        GoEngineProtocol.CheckAsync(engine, null, CancellationToken.None);
}
