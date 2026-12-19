namespace KifuwarabeGo2026.GameOasis.Application.Catalogs;

public sealed partial class ConnectorRegistrationCatalog
{
    public const string CgosId = "io.github.muzudho.gameoasis.connectors.cgos";
    public const string CgosTransport = "game-oasis.cgos-stdio.v1";
    public static ConnectorRegistration BundledCgos { get; } = new(CgosId, "CGOS コネクター", "CGOS")
    {
        Transport = CgosTransport,
        UpdateSource = new("muzudho/KifuwarabeGo2026", "cgos-connector-v", "CGOS-Connector"),
        LogFolder = "Cgos",
    };

    static partial void AddBundledDefinitions(List<ConnectorRegistration> registrations) => registrations.Add(BundledCgos);

    public ConnectorRegistration? Cgos => Registrations.FirstOrDefault(item =>
        item.Protocol == BundledCgos.Protocol && item.Transport == BundledCgos.Transport);

    public bool IsCgosRegistered => Cgos is not null;

    public void AddBundledCgos() => AddBundled(CgosId);
}
