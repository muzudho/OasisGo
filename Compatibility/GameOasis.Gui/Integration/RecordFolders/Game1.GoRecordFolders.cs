namespace KifuwarabeGo2026.GameOasis.Gui;

using System.Collections.Generic;
using System.Linq;
using global::GameOasis.Shared.GameRecords;
using global::GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.ApplicationSettings;
using KifuwarabeGo2026.Reference.MatchRunner.Go;

public partial class Game1
{
    private static readonly GoRecordPreferencesStore GoRecordPreferences = GoRecordPreferencesStore.OpenDefault();

    partial void AddBuiltInRecordFolderRows(List<PlayRoomRecordFolderRow> rows) =>
        rows.AddRange(OasisGoRecordFolders.CreateRows(GoRecordPreferences.Current.SgfSaveDirectory));

    partial void RefreshBuiltInRecordStorage() => RefreshSgfAutoSaveState();

    partial void PublishBuiltInRecordFolders() => PublishGoRecordFolders();

    private static void PublishGoRecordFolders()
    {
        var directory = GoRecordPreferences.Current.SgfSaveDirectory;
        RecordFolderReportWriter.TryPublish("reports/oasisgo/record-folders.json",
            string.IsNullOrWhiteSpace(directory) ? [] :
            [
                ("local", "ローカル対局", directory),
                ("cgos", "CGOS", directory),
                ("review", "棋譜レビュー", directory),
            ]);
    }

    private static IEnumerable<string> GoRecordFolders(string use) =>
        GoRecordArchive.Folders(OasisGoRecordFolders.RoomId(use), GoRecordPreferences.Current.SgfSaveDirectory);
}

internal static class OasisGoRecordFolders
{
    internal const string GameFolder = "Go";

    private static readonly LocalApplicationRecordService[] Services =
    [
        new("local-match", "Oasis Go ／ ローカル対局（SGF 保存対応版）") { GameRecordFolderKey = GameFolder },
        new("cgos", "Oasis Go ／ CGOS") { GameRecordFolderKey = GameFolder },
        new("review", "Oasis Go ／ 棋譜レビュー（新規保存時）") { GameRecordFolderKey = GameFolder },
    ];

    internal static string RoomId(string use) => "builtin.oasis-go." + use;

    internal static IReadOnlyList<PlayRoomRecordFolderRow> CreateRows(string? directory)
    {
        IReadOnlyList<GameRecordFolder> folders = string.IsNullOrWhiteSpace(directory)
            ? [] : [new("default", "プレイルーム設定", directory)];
        return Services.Select(service => new PlayRoomRecordFolderRow(RoomId(service.Id),
            service.Title, folders, service.GameRecordFolderKey)).ToArray();
    }
}
