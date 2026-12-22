namespace OasisGo.Connectors.Cgos.Application;

using SharedWifi = global::GameOasis.Shared.Connections.WifiConnectionSnapshot;
using SharedWifiKind = global::GameOasis.Shared.Connections.WifiConnectionKind;

// Retain these public types for the existing CGOS GUI module interface.
public enum WifiConnectionKind { Unavailable, Disconnected, Connected, Multiple }

/// <summary>CGOS module compatibility view of the shared Wi-Fi association.</summary>
public sealed record WifiConnectionSnapshot(WifiConnectionKind Kind, string NetworkName = "")
{
    public static WifiConnectionSnapshot Unavailable { get; } = new(WifiConnectionKind.Unavailable);

    public static WifiConnectionSnapshot FromShared(SharedWifi snapshot) =>
        new(snapshot.Kind switch
        {
            SharedWifiKind.Connected => WifiConnectionKind.Connected,
            SharedWifiKind.Disconnected => WifiConnectionKind.Disconnected,
            SharedWifiKind.Multiple => WifiConnectionKind.Multiple,
            _ => WifiConnectionKind.Unavailable,
        }, snapshot.NetworkName);

    private SharedWifi ToShared() => new(Kind switch
    {
        WifiConnectionKind.Connected => SharedWifiKind.Connected,
        WifiConnectionKind.Disconnected => SharedWifiKind.Disconnected,
        WifiConnectionKind.Multiple => SharedWifiKind.Multiple,
        _ => SharedWifiKind.Unavailable,
    }, NetworkName);

    public bool AllowsConnection(string? expectedSsid) => ToShared().AllowsConnection(expectedSsid);

    public string DisplayName => ToShared().DisplayName;
}
