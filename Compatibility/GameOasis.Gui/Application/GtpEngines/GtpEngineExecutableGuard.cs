namespace KifuwarabeGo2026.GameOasis.Gui.Application;

/// <summary>Compatibility API for the Go playroom.</summary>
public static class GtpEngineExecutableGuard
{
    public const string GuiSelectedMessage = EngineExecutableGuard.GuiSelectedMessage;
    public static bool IsGuiApplication(GtpEngineProfile profile) => EngineExecutableGuard.IsGuiApplication(profile);
    public static bool IsGuiApplication(string executablePath, string arguments = "") => EngineExecutableGuard.IsGuiApplication(executablePath, arguments);
    public static string? FindRuntimeSpecificSibling(GtpEngineProfile profile) => EngineExecutableGuard.FindRuntimeSpecificSibling(profile);
}
