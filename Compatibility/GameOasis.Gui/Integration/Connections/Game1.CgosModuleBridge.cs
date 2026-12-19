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
using OasisGo.Connectors.Cgos.Gui;

public partial class Game1
{
    private IConnectorGuiModule? CgosModule => _lobbyGuiController.Connectors?.Cgos is { } package
        ? _connectorModules.GetValueOrDefault(package.Id) : null;
    private ICgosGuiPresentation? CgosUi => CgosModule as ICgosGuiPresentation;
    private ICgosRuntime? CgosRuntime => CgosUi?.Runtime;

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
            if (!File.Exists(Path.Combine(directory.FullName, "KifuwarabeGo2026.slnx"))) continue;
            var development = Path.Combine(directory.FullName, "OasisGo", "OasisGo.Connectors.Cgos.Gui.Module", "bin", configuration, "net8.0", "connector.json");
            if (File.Exists(development)) return development;
        }
        return null;
    }

}
