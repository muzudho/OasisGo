namespace KifuwarabeGo2026.GameOasis.Gui;

using System;
using System.Collections.Generic;
using System.Linq;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.ConnectionTarget;
using OasisGo.Connectors.Cgos.Application;

public partial class Game1
{
    private CgosConnectionCatalog? _cgosLobbyCatalog;

    private IReadOnlyDictionary<string, string> LoadPlayRoomConnectionNames()
    {
        _cgosLobbyCatalog = CgosConnectionCatalog.Load(ApplicationSettingsCgosConnectionStore.Instance);
        return _cgosLobbyCatalog.Profiles.GroupBy(profile => profile.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().DisplayName, StringComparer.Ordinal);
    }

    private void InitializePlayRoomConnectionProfiles() =>
        _session.SetCgosConnectionProfiles(_cgosLobbyCatalog!.Profiles);

    private void SaveCgosConnectionProfiles(IEnumerable<CgosConnectionProfile> profiles) =>
        _cgosLobbyCatalog!.Save(profiles);
}