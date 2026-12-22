namespace KifuwarabeGo2026.GameOasis.Gui;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KifuwarabeGo2026.GameOasis.Application.Catalogs;
using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.GameOasis.Application.Storage;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Storage;

public partial class Game1
{
    partial void ApplyBundledEngineRegistration(EngineRegistration registration) => _session.ApplyEngineRegistration(registration);

    private EngineCatalog<GtpEngineProfile>? _goEngineCatalog;

    private IEngineRegistrationCatalog LoadGoLobbyEngineCatalog()
    {
        var releaseDirectory = Path.GetDirectoryName(ReleaseDefaultSettings.FilePath) ?? AppContext.BaseDirectory;
        _goEngineCatalog = EngineCatalog<GtpEngineProfile>.LoadFromDefaultLocation(
            CatalogDocumentStorage.Default, CatalogDocumentStorage.Paths.EngineListPath,
            GoEngineCatalog.FindDevelopmentListPath(), ReleaseDefaultSettings.Current.EngineSettings.GtpEngines,
            releaseDirectory, GoEngineCatalogFormat.Instance);
        return _goEngineCatalog;
    }

    private void InitializePlayRoomEngineProfiles(IReadOnlyList<EngineRegistration> registrations)
    {
        var stored = _goEngineCatalog!.Profiles.ToDictionary(profile => profile.Id, StringComparer.Ordinal);
        _session.SetGtpEngineProfiles(registrations.Select(registration =>
            GoEngineCatalogFormat.Instance.WithRegistration(registration, stored.GetValueOrDefault(registration.Id))).ToArray());
    }

    private (string LoginName, string LoginPass)? ReadLegacyGoEngineIdentity(string engineId)
    {
        var profile = _goEngineCatalog?.Profiles.FirstOrDefault(engine => engine.Id == engineId);
        return profile is null ? null : (profile.DefaultCgosLoginName, profile.DefaultCgosPlainTextPassword);
    }

    private void SaveGoParticipationProfiles(IEnumerable<GtpEngineProfile> profiles) =>
        GoEngineCatalog.SaveParticipationProfiles(CatalogDocumentStorage.Default, _goEngineCatalog!.ListPath, profiles);

    private static IEngineRegistrationCatalog LoadStoredGoEngineCatalog(ICatalogDocumentStore store, string path) =>
        GoEngineCatalog.Load(store, path);
}
