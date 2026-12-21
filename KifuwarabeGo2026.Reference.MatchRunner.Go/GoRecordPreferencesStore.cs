namespace KifuwarabeGo2026.Reference.MatchRunner.Go;

using global::GameOasis.Shared.GameRecords;
using global::GameOasis.Shared.Settings;

public sealed record GoRecordPreferences(string SgfSaveDirectory = "", bool IsSgfAutoSaveEnabled = false);

/// <summary>Stores the Go play-room SGF preferences independently of lobby preferences.</summary>
public sealed class GoRecordPreferencesStore(string dataRoot)
{
    private readonly JsonSettingsFile<GoRecordPreferences> _file = new(
        Path.Combine(dataRoot, "OasisGo", "record-preferences.local.json"),
        () => Normalize(JsonSettingsFile<GoRecordPreferences>.ReadLegacy(Path.Combine(dataRoot, "application-settings.json")) ?? new()));
    private GoRecordPreferences? _current;

    public static GoRecordPreferencesStore OpenDefault() => new(GameRecordStorage.DataRoot);
    public string PathName => _file.PathName;
    public GoRecordPreferences Current => _current ??= Normalize(_file.Load());

    public void SaveDirectory(string directory)
    {
        var fullPath = Path.GetFullPath(directory.Trim());
        Directory.CreateDirectory(fullPath);
        Save(Normalize(_file.Load()) with { SgfSaveDirectory = fullPath });
    }

    public void SaveAutoSaveEnabled(bool enabled) => Save(Normalize(_file.Load()) with { IsSgfAutoSaveEnabled = enabled });

    private void Save(GoRecordPreferences next)
    {
        _file.Save(next);
        _current = next;
    }

    private static GoRecordPreferences Normalize(GoRecordPreferences preferences)
    {
        try
        {
            return preferences with { SgfSaveDirectory = string.IsNullOrWhiteSpace(preferences.SgfSaveDirectory)
                ? "" : Path.GetFullPath(preferences.SgfSaveDirectory) };
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return preferences with { SgfSaveDirectory = "" };
        }
    }
}
