namespace KifuwarabeGo2026.GameOasis.Gui;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using global::GameOasis.Shared.EngineSelector;
using global::GameOasis.Shared.Gui.Connectors;
using KifuwarabeGo2026.GameOasis.Application.Connections;
using KifuwarabeGo2026.GameOasis.Application.Catalogs;
using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Infrastructure.Logging;
using KifuwarabeGo2026.LobbyGui.Application;
using OasisGo.Connectors.Cgos.Gui;

public partial class Game1
{
    static partial void AddBundledConnectorRegistrations(List<ConnectorRegistration> registrations) =>
        registrations.Add(CgosConnectorRegistration.BundledCgos);

    private IConnectorGuiModule? CgosModule => CgosConnectorRegistration.Find(_lobbyGuiController.Connectors) is { } package
        ? _connectorModules.GetValueOrDefault(package.Id) : null;
    private ICgosGuiPresentation? CgosUi => CgosModule as ICgosGuiPresentation;
    private ICgosRuntime? CgosRuntime => CgosUi?.Runtime;

    partial void DismissBuiltInConnectorNotifications() => CgosRuntime?.DismissNotification();

    private void DrawCgosModule(ICgosGuiPresentation module, Point mouse)
    {
        if (_goPresentationServices is not { } presentation) return;
        if (_session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result)
            presentation.Presentation.DrawCgosWatch(module, _session, _cgosGameObservation, mouse);
        else if (_session.CgosConnectionFlowKind == CgosConnectionFlowKind.ConnectionStart)
            presentation.Presentation.DrawCgosLogin(module, _session, mouse);
    }

    static partial void ConfigureBuiltInConnectorModule(ConnectorRegistration package,
        ref IReadOnlySet<string>? sharedAssemblies, ref Func<string?>? fallbackManifest)
    {
        if (package.Id != CgosConnectorRegistration.CgosId) return;
        sharedAssemblies = CgosGuiHost.SharedAssemblies;
        fallbackManifest = FindBundledCgosGuiManifest;
    }

    partial void ResolveBuiltInConnectorService(string registrationId, Type type, ref object? service)
    {
        if (registrationId == CgosConnectorRegistration.CgosId && type == typeof(CgosGuiHost))
            service = CreateCgosGuiHost();
    }

    partial void ConfigureBuiltInConnectorHomeItems(List<LobbyHomeItem> items, HashSet<string> represented)
    {
        if (CgosConnectorRegistration.Find(_lobbyGuiController.Connectors) is { } cgos)
            represented.Add(cgos.Id);
        else
            items.RemoveAll(item => item.Target == GoLobbyTargets.OnlineMatch);
    }

    partial void OpenBuiltInOnlineMatch()
    {
        GuiOperationLog.User("Pressed CGOS button", "Navigate from title to CGOS connection selection");
        if (CgosConnectorRegistration.Find(_lobbyGuiController.Connectors) is { } package) OpenConnectorModule(package.Id);
    }

    partial void OnBuiltInConnectorUpdateFailed(ConnectorRegistration? source)
    {
        if (source?.Id == CgosConnectorRegistration.CgosId &&
            _session.UseKind == GoAppUseKind.CgosClient && CgosUi is null)
        {
            ReturnToLobbyWithConnections();
            ShowMessage(_connectorRegistrationMessage, CgosConnectorRegistration.BundledCgos.DisplayName);
        }
    }

    private static string? FindBundledCgosGuiManifest()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "Tools", "Cgos", "connector.json");
        if (File.Exists(bundled)) return bundled;
#if DEBUG
        const string configuration = "Debug";
#else
        const string configuration = "Release";
#endif
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (!File.Exists(Path.Combine(directory.FullName, "GameOasis.slnx")) &&
                !File.Exists(Path.Combine(directory.FullName, "KifuwarabeGo2026.slnx"))) continue;
            var development = Path.Combine(directory.FullName, "OasisGo", "OasisGo.Connectors.Cgos.Gui.Module", "bin", configuration, "net8.0", "connector.json");
            if (File.Exists(development)) return development;
        }
        return null;
    }

}
