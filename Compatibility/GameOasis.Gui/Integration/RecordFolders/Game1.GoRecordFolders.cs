namespace KifuwarabeGo2026.GameOasis.Gui;

using System.Collections.Generic;
using System.Linq;
using global::GameOasis.Shared.GameRecords;
using global::GameOasis.Shared.LocalApplications;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.ApplicationSettings;

public partial class Game1
{
    partial void AddBuiltInRecordFolderRows(List<PlayRoomRecordFolderRow> rows) =>
        rows.AddRange(OasisGoRecordFolders.CreateRows(ApplicationSettings.Current.SgfSaveDirectory));

    partial void RefreshBuiltInRecordStorage() => RefreshSgfAutoSaveState();

    partial void PublishBuiltInRecordFolders() => ApplicationSettings.PublishSgfFolders();

    private static IEnumerable<string> GoRecordFolders(string use) =>
        GameRecordStorage.Read(OasisGoRecordFolders.RoomId(use), OasisGoRecordFolders.GameFolder)
            .Candidates(ApplicationSettings.Current.SgfSaveDirectory);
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
