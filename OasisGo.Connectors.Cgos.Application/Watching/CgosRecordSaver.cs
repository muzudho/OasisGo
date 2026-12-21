namespace OasisGo.Connectors.Cgos.Application;

using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.GameOasis.Gui.Infrastructure.FileSystem;
using KifuwarabeGo2026.Reference.MatchRunner.Go;

/// <summary>Owns CGOS record naming and the per-game save attempt policy.</summary>
public sealed class CgosRecordSaver
{
    public const string StorageId = "builtin.oasis-go.cgos";
    private int? _lastRegularGameId;
    private int? _lastPracticeGameId;

    public sealed record SaveAttempt(string? Path);

    public void ResetRegular() => _lastRegularGameId = null;

    public SaveAttempt? SaveFinished(CgosConnectionProfile profile, CgosGameObservation observation, bool enabled,
        string fallbackDirectory, bool practice, Action<string, Exception>? onFailure = null)
    {
        if (!enabled || !observation.IsFinished || (practice ? _lastPracticeGameId : _lastRegularGameId) == observation.GameId)
            return null;

        if (practice) _lastPracticeGameId = observation.GameId;
        else _lastRegularGameId = observation.GameId;

        var fileName = CgosSgfFileNameBuilder.Create(profile, observation);
        if (practice) fileName = "unexpected-practice-" + fileName;
        return new(GoRecordArchive.TrySave(StorageId, fallbackDirectory, fileName, observation.CreateGameRecord(), onFailure));
    }

    public SaveAttempt? SaveInterrupted(CgosConnectionProfile profile, CgosGameObservation observation, bool enabled,
        string fallbackDirectory, Action<string, Exception>? onFailure = null)
    {
        if (!enabled) return null;
        var name = CgosSgfFileNameBuilder.Create(profile, observation);
        return new(GoRecordArchive.TrySave(StorageId, fallbackDirectory, Path.GetFileNameWithoutExtension(name) + "-interrupted.sgf",
            observation.CreateGameRecord(), onFailure));
    }
}
