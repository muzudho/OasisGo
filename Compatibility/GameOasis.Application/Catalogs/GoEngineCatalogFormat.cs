namespace KifuwarabeGo2026.GameOasis.Application.Catalogs;

using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.GameOasis.Application.Storage;

/// <summary>Preserves historic Go participation defaults and their private password sidecar.</summary>
public sealed class GoEngineCatalogFormat : IEngineCatalogFormat<GtpEngineProfile>
{
    public static GoEngineCatalogFormat Instance { get; } = new();
    public GtpEngineProfile Normalize(GtpEngineProfile profile, string directory) => GtpEngineProfilePolicy.Normalize(profile, directory);
    public GtpEngineProfile Copy(GtpEngineProfile profile) => profile.Clone();
    public GtpEngineProfile WithRegistration(EngineRegistration registration, GtpEngineProfile? existing)
    {
        var profile = existing?.Clone() ?? new GtpEngineProfile();
        registration.CopyRegistrationTo(profile);
        return profile;
    }

    public EngineCatalogReadResult<GtpEngineProfile> Read(ICatalogDocumentStore store, string listPath)
    {
        var passwords = CatalogPasswordStore.Load(store, listPath);
        if (!store.Exists(listPath)) return new([], false, false);
        var listDirectory = Path.GetDirectoryName(listPath) ?? AppContext.BaseDirectory;
        var json = store.ReadAllText(listPath);
        var result = GtpEngineCatalogDocumentCodec.Deserialize(json, listDirectory);
        foreach (var profile in result.Profiles)
            profile.DefaultCgosPlainTextPassword = passwords.Resolve(profile.Id, profile.DefaultCgosPlainTextPassword);
        CatalogPasswordStore.RemoveLegacyPassword(json, "defaultCgosPlainTextPassword", out var requiresPasswordMigration);
        return new(result.Profiles,
            result.RequiresSave || requiresPasswordMigration, result.DuplicateIdsRepaired);
    }

    public void Write(ICatalogDocumentStore store, string listPath, IReadOnlyList<GtpEngineProfile> profiles)
    {
        var listDirectory = Path.GetDirectoryName(listPath) ?? AppContext.BaseDirectory;
        var entries = profiles;
        var passwords = CatalogPasswordStore.Load(store, listPath);
        var content = GtpEngineCatalogDocumentCodec.Serialize(entries, listDirectory);
        passwords.Save(entries.Select(profile => KeyValuePair.Create(profile.Id, profile.DefaultCgosPlainTextPassword)), () =>
        {
            if (store.Exists(listPath))
            {
                var previous = store.ReadAllText(listPath);
                using var document = System.Text.Json.JsonDocument.Parse(previous);
                if (document.RootElement.EnumerateObject().Any(property => property.Name.Equals("gtpEngines", StringComparison.OrdinalIgnoreCase)))
                {
                    var backup = listPath + ".before-neutral-registration.bak";
                    if (!store.Exists(backup))
                        store.WriteAllText(backup, CatalogPasswordStore.RemoveLegacyPassword(previous, "defaultCgosPlainTextPassword", out _));
                }
            }
            store.WriteAllText(listPath, content);
        });
        Maintain(store, listPath);
    }

    public void Maintain(ICatalogDocumentStore store, string listPath)
    {
        var backup = listPath + ".before-neutral-registration.bak";
        if (!store.Exists(backup)) return;
        var previous = store.ReadAllText(backup);
        var sanitized = CatalogPasswordStore.RemoveLegacyPassword(previous, "defaultCgosPlainTextPassword", out var removed);
        if (removed) store.WriteAllText(backup, sanitized);
    }

}
