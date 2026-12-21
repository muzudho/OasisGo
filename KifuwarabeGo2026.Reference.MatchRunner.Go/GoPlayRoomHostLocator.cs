namespace KifuwarabeGo2026.Reference.MatchRunner.Go;

/// <summary>Locates the external Go host only when its managed entry point and runtime files are present.</summary>
public static class GoPlayRoomHostLocator
{
    public const string HostName = "KifuwarabeGo2026.Reference.PlayRoomGui.Go.Windows";

    public static string? Find(string baseDirectory, string configuration)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(baseDirectory));
        if (FindCompleteHost(directory.FullName) is { } bundled) return bundled;

        for (var parent = directory; parent is not null; parent = parent.Parent)
        {
            var developmentDirectory = Path.Combine(parent.FullName, "OasisGo", HostName, "bin", configuration, "net8.0");
            if (FindCompleteHost(developmentDirectory) is { } development) return development;
        }
        return null;
    }

    private static string? FindCompleteHost(string directory)
    {
        var assembly = Path.Combine(directory, HostName + ".dll");
        if (!File.Exists(assembly) || !File.Exists(Path.Combine(directory, HostName + ".deps.json")) ||
            !File.Exists(Path.Combine(directory, HostName + ".runtimeconfig.json"))) return null;
        var executable = Path.Combine(directory, HostName + ".exe");
        return File.Exists(executable) ? executable : assembly;
    }
}
