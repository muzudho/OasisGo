namespace KifuwarabeGo2026.Reference.MatchRunner.Go;

using global::GameOasis.Shared.GameRecords;
using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.GameOasis.Gui.Sgf;
using System.Text;

/// <summary>Persists Go records through the configured storage policy independently of the lobby.</summary>
public static class GoRecordArchive
{
    public static GoGameRecord Read(string path) => SgfGameRecordConverter.FromSgf(File.ReadAllText(path, Encoding.UTF8));

    public static IEnumerable<string> Folders(string roomId, string playRoomDirectory) =>
        GameRecordStorage.Read(roomId, "Go").Candidates(playRoomDirectory);

    public static string? TrySave(string roomId, string playRoomDirectory, string fileName, GoGameRecord record,
        Action<string, Exception>? onFailure = null) =>
        TrySave(roomId, playRoomDirectory, fileName, directory => Serialize(record, directory),
            overwrite: true, Encoding.UTF8, onFailure);

    public static void Write(string path, GoGameRecord record) =>
        WriteAtomic(path, Serialize(record, Path.GetDirectoryName(Path.GetFullPath(path))!));

    private static string Serialize(GoGameRecord record, string directory)
    {
        var saved = record.Clone();
        saved.GameComment = RecordEngineOptions.WithDefinitions(record.GameComment, directory);
        return SgfGameRecordConverter.ToSgf(saved);
    }

    public static string? TrySave(string roomId, string playRoomDirectory, string fileName, string sgf,
        Action<string, Exception>? onFailure = null) =>
        TrySave(roomId, playRoomDirectory, fileName, _ => sgf, overwrite: false, new UTF8Encoding(false), onFailure);

    private static string? TrySave(string roomId, string playRoomDirectory, string fileName,
        Func<string, string> createSgf, bool overwrite, Encoding encoding, Action<string, Exception>? onFailure)
    {
        foreach (var directory in Folders(roomId, playRoomDirectory))
        {
            try
            {
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, Path.GetFileName(fileName));
                WriteAtomic(path, createSgf(directory), overwrite, encoding);
                GameRecordStorage.ReportUsedDirectory(roomId, directory);
                return path;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                onFailure?.Invoke(directory, error);
            }
        }
        return null;
    }

    public static void WriteAtomic(string path, string sgf, bool overwrite = true, Encoding? encoding = null)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, sgf, encoding ?? Encoding.UTF8);
            File.Move(temporary, path, overwrite);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }
}
