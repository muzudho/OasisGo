namespace KifuwarabeGo2026.GameOasis.Application.Catalogs;

using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.GameOasis.Application.Storage;

public static class GoEngineCatalog
{
    public static EngineCatalog<GtpEngineProfile> Load(ICatalogDocumentStore store, string listPath) =>
        EngineCatalog<GtpEngineProfile>.Load(store, listPath, GoEngineCatalogFormat.Instance);
}