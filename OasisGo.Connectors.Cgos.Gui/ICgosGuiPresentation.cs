namespace OasisGo.Connectors.Cgos.Gui;

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StationeryUI.MonoGame;
using OasisGo.Connectors.Cgos.Application;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.OnlineMatch.Cgos.Watch;

// The CGOS module requests views from the Go session and owns the connection lifecycle.
public sealed record CgosGuiHost(Action Open, Action<CgosView> ShowView, CgosRuntimeHost Connections,
    Action<ICgosGuiPresentation, Point> Draw)
{
    public static IReadOnlySet<string> SharedAssemblies { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        typeof(CgosGuiHost).Assembly.GetName().Name!,
        typeof(CgosConnectionProfile).Assembly.GetName().Name!
    };
}

public interface ICgosGuiPresentation
{
    ICgosRuntime Runtime { get; }
    ICgosLoginPage LoginPage { get; }
    ICgosSelectConnectionPage SelectConnectionPage { get; }
    ICgosWatchPage WatchPage { get; }
    ICgosMatchNotification Notification { get; }
    void DrawLogin(KfwStationeryDrawingTools drawing, ICgosScreenState state, Point mouse, CgosSharedUi sharedUi);
    void DrawWatch(KfwStationeryDrawingTools drawing, CgosWatchDrawing layout, CgosGameObservation observation, Point mouse);
    int GetCgosConnectionEditPanelCaretIndex(Point point, CgosConnectionProfileEditField field, string text);
    int GetCgosCredentialCaretIndex(Point point, GoStone stone, CgosPlayerCredentialField field, string text);
    bool TryToggleCgosPasswordVisibility(Point point, bool player2Enabled);
    (GoStone Stone, CgosPlayerCredentialField Field)? GetCgosCredentialFieldHit(Point point);
    bool GetCgosPlayer2InputCheckHit(Point point, bool enabled);
    bool GetCgosAdminInputCheckHit(Point point, bool enabled);
    int? GetCgosAdminPlayerDialogItemHit(Point point, ICgosScreenState session);
    GoStone? GetCgosConnectionEngineSelectButtonHit(Point point, ICgosScreenState session);
    CgosConnectionProfileEditField? GetCgosConnectionEditPanelFieldHit(Point point);
}
