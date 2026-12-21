namespace OasisGo.Connectors.Cgos.Application;

using System.Text.Json;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.GameOasis.Gui.Sgf;

/// <summary>Public board and match information transferred to an independently running viewer.</summary>
public sealed record CgosWatchSnapshot(int GameId, DateTime StartedAt, bool Started, bool Finished, bool Interrupted,
    int MoveCount, string BlackPlayer, string WhitePlayer, string Result, long BlackRemainingMilliseconds,
    long WhiteRemainingMilliseconds, string Sgf, DateTimeOffset UpdatedAt)
{
    public static CgosWatchSnapshot Capture(CgosGameObservation observation) => new(
        observation.GameId, observation.StartedAt, observation.IsStarted, observation.IsFinished, observation.IsInterrupted,
        observation.MoveCount, observation.BlackPlayerName, observation.WhitePlayerName, observation.Result,
        Remaining(observation.MainTime - observation.BlackLiveElapsedTime), Remaining(observation.MainTime - observation.WhiteLiveElapsedTime),
        SgfGameRecordConverter.ToSgf(observation.CreateGameRecord()), DateTimeOffset.UtcNow);

    private static long Remaining(TimeSpan value) => Math.Max(0, (long)value.TotalMilliseconds);

    public static CgosWatchSnapshot Read(string path) => JsonSerializer.Deserialize<CgosWatchSnapshot>(File.ReadAllText(path))
        ?? throw new InvalidDataException("Missing CGOS watch snapshot.");

    public void Write(string path)
    {
        var temporary = path + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this));
            File.Move(temporary, path, true);
        }
        finally { try { File.Delete(temporary); } catch (IOException) { } }
    }
}
