namespace KifuwarabeGo2026.GameOasis.Application.Catalogs;

using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.GameOasis.Application.Storage;
using KifuwarabeGo2026.GameOasis.Application.Runtime;

public static class GoEngineCatalog
{
    public static EngineCatalog<GtpEngineProfile> Load(ICatalogDocumentStore store, string listPath) =>
        EngineCatalog<GtpEngineProfile>.Load(store, listPath, GoEngineCatalogFormat.Instance);

    public static string? FindDevelopmentListPath(string? baseDirectory = null)
    {
        if (LobbyDataDirectory.IsIsolated) return null;
        for (var directory = new DirectoryInfo(baseDirectory ?? AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (!File.Exists(Path.Combine(directory.FullName, "GameOasis.slnx")) &&
                !File.Exists(Path.Combine(directory.FullName, "KifuwarabeGo2026.slnx"))) continue;
            var path = Path.Combine(directory.FullName, "OasisGo", "Compatibility", "GameOasis.Gui",
                "Content", "GtpEngines", "gtp-engine-list.json");
            return File.Exists(path) ? path : null;
        }
        return null;
    }

    public static void SaveParticipationProfiles(ICatalogDocumentStore store, string listPath, IEnumerable<GtpEngineProfile> profiles)
    {
        var catalog = Load(store, listPath);
        var participation = profiles.ToDictionary(profile => profile.Id, StringComparer.Ordinal);
        // Participation updates must not replace a registration changed or removed by another editor.
        catalog.Save(catalog.Profiles.Select(registration => participation.TryGetValue(registration.Id, out var profile)
            ? GoEngineCatalogFormat.Instance.WithRegistration(registration, profile) : registration));
    }
}
