namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using global::GameOasis.Shared.GameRecords;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.ConnectionTarget;
using OasisGo.TournamentRules;

public sealed partial class ApplicationSettings
{
    public string SgfSaveDirectory { get; set; } = "";
    public bool IsSgfAutoSaveEnabled { get; set; }
    public List<TournamentRules> TournamentRules { get; set; } = [];
    public List<CgosConnectionProfile> CgosConnections { get; set; } = [];

    private void InitializeGoDefaults()
    {
        TournamentRules = ReleaseDefaultSettings.Current.TournamentRuleSettings.TournamentRules
            .Select(rule => rule.Clone()).ToList();
        CgosConnections = ReleaseDefaultSettings.Current.CgosConnectionSettings.CgosConnections.ToList();
    }

    private void NormalizeGoSettings(bool migrateLegacy)
    {
        SgfSaveDirectory = string.IsNullOrWhiteSpace(SgfSaveDirectory) ? "" : Path.GetFullPath(SgfSaveDirectory);
        if (migrateLegacy)
        {
            InitializeGoDefaults();
            return;
        }
        TournamentRules ??= ReleaseDefaultSettings.Current.TournamentRuleSettings.TournamentRules
            .Select(rule => rule.Clone()).ToList();
        CgosConnections ??= ReleaseDefaultSettings.Current.CgosConnectionSettings.CgosConnections.ToList();
    }

    public static void SaveTournamentRules(IEnumerable<TournamentRules> rules)
    {
        Current.TournamentRules = rules.Select(rule => rule.Clone()).ToList();
        WriteCurrent();
    }

    public static void SaveCgosConnections(IEnumerable<CgosConnectionProfile> profiles)
    {
        Current.CgosConnections = profiles.ToList();
        WriteCurrent();
    }

    public static void SaveSgfDirectory(string directory)
    {
        var fullPath = Path.GetFullPath(directory.Trim());
        Directory.CreateDirectory(fullPath);
        var previousDirectory = Current.SgfSaveDirectory;
        Current.SgfSaveDirectory = fullPath;
        try { WriteCurrent(); }
        catch
        {
            Current.SgfSaveDirectory = previousDirectory;
            throw;
        }
        PublishSgfFolders();
    }

    internal static void PublishSgfFolders()
    {
        var directory = Current.SgfSaveDirectory;
        RecordFolderReportWriter.TryPublish("reports/oasisgo/record-folders.json",
            string.IsNullOrWhiteSpace(directory) ? [] :
            [
                ("local", "ローカル対局", directory),
                ("cgos", "CGOS", directory),
                ("review", "棋譜レビュー", directory),
            ]);
    }

    public static void SaveSgfAutoSaveEnabled(bool enabled)
    {
        Current.IsSgfAutoSaveEnabled = enabled;
        WriteCurrent();
    }
}
