namespace KifuwarabeGo2026.GameOasis.Application.Profiles;

public static class GtpEngineProfilePolicy
{
    public static GtpEngineProfile Normalize(GtpEngineProfile profile, string baseDirectory)
    {
        var normalized = profile.Clone();
        normalized.NormalizeGoDefaults();
        EngineRegistrationPolicy.Normalize(normalized, baseDirectory);
        normalized.GuiOptions ??= [];
        return normalized;
    }

    public static bool HasDirectoryPart(string path) => EngineRegistrationPolicy.HasDirectoryPart(path);
}