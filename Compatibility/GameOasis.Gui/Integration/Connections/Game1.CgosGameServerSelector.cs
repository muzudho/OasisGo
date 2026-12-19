namespace KifuwarabeGo2026.GameOasis.Gui;

using System;
using System.Linq;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.ConnectionTarget;
using OasisGo.Connectors.Cgos.Application;
using OasisGo.Connectors.Cgos.Application.GameServerSelector;

public partial class Game1
{
    partial void CloseBuiltInGameServerEditor() => _session.CloseCgosConnectionEditPanel();

    private void OpenCgosGameServerSelector()
    {
        var selectedId = _session.CgosConnectionProfiles.ElementAtOrDefault(_session.SelectedCgosConnectionProfileIndex)?.Id;
        var catalog = new CgosGameServerCatalog(
            () => _session.CgosConnectionProfiles,
            profiles =>
            {
                _lobbyGuiController.SaveCgosConnections(profiles);
                _session.SetCgosConnectionProfiles(profiles);
            },
            ApplicationSettingsCgosConnectionStore.Instance.ListPath);
        OpenGameServerSelector(catalog, selectedId, () => CgosModule?.IsRunning == true,
            entry =>
            {
                if ((_gameServerReadOnly?.Invoke() ?? false) && entry.Id != selectedId)
                    throw new InvalidOperationException("接続中は現在の接続先を選択してください。");
                var index = _session.CgosConnectionProfiles.ToList().FindIndex(p => p.Id == entry.Id);
                _session.SelectCgosConnectionProfile(index);
                if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
                    _session.ReturnFromReviewingToResting();
                _session.SelectUseKind(GoAppUseKind.CgosClient);
                _session.OpenCgosConnectionStartScreen();
            });
    }

    partial void EnsureBuiltInGameServerSelector()
    {
        if (_gameServerSelector is null && _session.UseKind == GoAppUseKind.CgosClient &&
            _session.CgosConnectionFlowKind == CgosConnectionFlowKind.ProfileSelection)
            OpenCgosGameServerSelector();
    }
}
