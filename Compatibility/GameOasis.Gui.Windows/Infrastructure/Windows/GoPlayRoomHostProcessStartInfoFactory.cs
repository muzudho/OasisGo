namespace KifuwarabeGo2026.GameOasis.Gui.Infrastructure.Windows;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.GameOasis.Contracts.PlayRoom;
using KifuwarabeGo2026.PlayRoom.Launching;
using KifuwarabeGo2026.Reference.MatchRunner.Go;

internal static partial class PlayRoomHostRegistry
{
    static partial void AddBundledPlayRooms(List<PlayRoomProcessRegistration> registrations)
    {
        registrations.Add(new(GameOasisOfficialNames.Go, PlayRoomIds.Match,
            new GoStdioMatchLauncher(GoPlayRoomHostProcessStartInfoFactory.CreateStdio)));
        registrations.Add(new(GameOasisOfficialNames.Ponnuki, PlayRoomIds.Match,
            new ProcessPlayRoomLauncher(GoPlayRoomHostProcessStartInfoFactory.Create, readyTimeout: TimeSpan.FromSeconds(90))));
    }

    static partial void AddBundledLeagueServices(List<LeagueServiceRegistration> registrations) =>
        registrations.Add(new(new("Go", "囲碁", "gtp", "黒", "白", 0, ProvidesEngineProtocolCheck: true), GoPlayRoomHostProcessStartInfoFactory.ResolveExecutable(),
            ["gameoasis", "kifuwarabego2026.gui", "kifuwarabego2026.gameoasis.gui", "kifuwarabego2026.gameoasis.gui.windows"],
            ForwardLegacyCommand: true));
}

/// <summary>同じGUI配布ディレクトリーにある囲碁Play Room Hostを解決します。</summary>
internal static class GoPlayRoomHostProcessStartInfoFactory
{
    private const string HostName = "KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows";

    public static ProcessStartInfo CreateStdio(PlayRoomLaunchRequest request)
    {
        var start = Create(request);
        start.ArgumentList.Add("--stdio");
        return start;
    }

    public static ProcessStartInfo Create(PlayRoomLaunchRequest request)
    {
        if (request.RoomTypeId != PlayRoomIds.Match || request.GameId is not (GameOasisOfficialNames.Go or GameOasisOfficialNames.Ponnuki))
            throw new InvalidOperationException($"No process Play Room Host is registered for {request.RoomTypeId}/{request.GameId}.");

        return PlayRoomHostRegistry.CreateExecutableStartInfo(ResolveExecutable());
    }

    public static string ResolveExecutable()
    {
        var executablePath = Path.Combine(AppContext.BaseDirectory, HostName + ".exe");
        if (File.Exists(executablePath)) return executablePath;

        var assemblyPath = Path.Combine(AppContext.BaseDirectory, HostName + ".dll");
        if (File.Exists(assemblyPath)) return assemblyPath;

        var configurationDirectory = Directory.GetParent(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var repositoryDirectory = configurationDirectory?.Parent?.Parent?.Parent;
        if (configurationDirectory is not null && repositoryDirectory is not null)
        {
            var developmentAssemblyPath = Path.Combine(
                repositoryDirectory.FullName,
                "OasisGo",
                HostName,
                "bin",
                configurationDirectory.Name,
                "net8.0",
                HostName + ".dll");
            if (File.Exists(developmentAssemblyPath)) return developmentAssemblyPath;
        }

        return executablePath;
    }

}
