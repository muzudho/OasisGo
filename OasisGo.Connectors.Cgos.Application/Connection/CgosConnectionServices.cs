namespace KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Connect;

using System;

/// <summary>Log location and desktop operations provided by the process host.</summary>
public sealed record CgosConnectionServices(
    Func<string> LogRootDirectory,
    Func<string, string> ExecutableFileName,
    Action<string> OpenDirectory,
    Action<string> OpenTextFile,
    Func<string, string, bool> OpenFileWithPreferredApplication,
    Action<string, string> TailTextFile);
