namespace OasisGo.Connectors.Cgos.Gui.Module;

using global::GameOasis.Shared.Connectors;
using global::GameOasis.Shared.Gui.Connectors;
using global::GameOasis.Shared.LocalApplications;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StationeryUI.MonoGame;
using OasisGo.Connectors.Cgos.Application;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.OnlineMatch.Cgos.Watch;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.CgosMatchNotification;

public sealed class CgosGuiModule : IConnectorGuiModule, IConnectorBackgroundUpdate, ICgosGuiPresentation, IApplicationLifecycleParticipant, IDisposable
{
    private CgosGuiHost _host = null!;
    private CgosLoginRenderer? _login;
    private CgosRuntime _runtime = null!;
    private readonly CgosWatchingRenderer _watch = new();
    public string Id => "io.github.muzudho.gameoasis.connectors.cgos";
    public string Title => "CGOS コネクター";
    public string Caption => "CGOS で囲碁を対局・観戦";
    public bool IsRunning => _runtime?.HasActiveConnection ?? false;
    public ICgosRuntime Runtime => _runtime;

    // CGOS is currently drawn inside the Go session's modal and input routing.
    public bool IsOpen => false;
    public string ScreenPath => "";
    public string Breadcrumb => "";
    public IReadOnlyList<ConnectorProfileFile> ProfileFiles => [];
    public ICgosLoginPage LoginPage => CgosLoginPage.Default;
    public ICgosSelectConnectionPage SelectConnectionPage => CgosSelectConnectionPage.Default;
    public ICgosWatchPage WatchPage => CgosWatchPage.Default;
    public ICgosMatchNotification Notification => CgosMatchNotification.Default;

    public void Initialize(ConnectorGuiContext context)
    {
        _host = context.GetService?.Invoke(typeof(CgosGuiHost)) as CgosGuiHost
            ?? throw new InvalidOperationException("This lobby does not provide CGOS presentation services.");
        _runtime = new CgosRuntime(_host, context, Notification);
    }

    public void Open() => _host.Open();
    public bool OpenConnection(string connectionId, bool watch) => _runtime.OpenConnection(connectionId, watch);
    public void UpdateConnections() => _runtime.Update();
    public IReadOnlyList<ApplicationLifecycleActivity> ActiveActivities() => _runtime.ActiveActivities();
    public IReadOnlyList<ApplicationResumeTarget> Configurations() => _runtime.Configurations();
    public void RestoreConfiguration(ApplicationResumeTarget target) => _runtime.RestoreConfiguration(target);
    public void BeginShutdown(ApplicationLifecycleActivity activity, ApplicationShutdownChoice choice) => _runtime.BeginShutdown(activity, choice);
    public ApplicationLifecycleProgress ShutdownProgress(string id) => _runtime.ShutdownProgress(id);
    public void BeginResume(ApplicationResumeTarget target) => _runtime.BeginResume(target);
    public ApplicationLifecycleProgress ResumeProgress(string id) => _runtime.ResumeProgress(id);
    public void CancelResume(string id) => _runtime.CancelResume(id);
    public void Dispose()
    {
        _runtime?.DismissNotification();
        _runtime?.DisposeWatch();
    }
    public void Hide() { }
    public void Click(Point virtualPoint) { }
    public void Draw(Point physicalMouse) => _host.Draw(this, physicalMouse);
    public void UpdateKeyboard(KeyboardState keyboard, GameTime time, bool acceptsInput) { }
    public bool TryInputCharacter(char value) => false;

    public void DrawLogin(KfwStationeryDrawingTools drawing, ICgosScreenState state, Point mouse, CgosSharedUi sharedUi) =>
        (_login ??= new CgosLoginRenderer(sharedUi)).Draw(drawing, state, mouse);
    public void DrawWatch(KfwStationeryDrawingTools drawing, CgosWatchDrawing layout, CgosGameObservation observation, Point mouse) =>
        _watch.Draw(drawing, layout, observation, mouse);
    public int GetCgosConnectionEditPanelCaretIndex(Point point, CgosConnectionProfileEditField field, string text) =>
        _login?.GetCgosConnectionEditPanelCaretIndex(point, field, text) ?? text.Length;
    public int GetCgosCredentialCaretIndex(Point point, GoStone stone, CgosPlayerCredentialField field, string text) =>
        _login?.GetCgosCredentialCaretIndex(point, stone, field, text) ?? text.Length;
    public bool TryToggleCgosPasswordVisibility(Point point, bool player2Enabled) =>
        _login?.TryToggleCgosPasswordVisibility(point, player2Enabled) ?? false;
    public (GoStone Stone, CgosPlayerCredentialField Field)? GetCgosCredentialFieldHit(Point point) =>
        CgosLoginRenderer.GetCgosCredentialFieldHit(point);
    public bool GetCgosPlayer2InputCheckHit(Point point, bool enabled) => CgosLoginRenderer.GetCgosPlayer2InputCheckHit(point, enabled);
    public bool GetCgosAdminInputCheckHit(Point point, bool enabled) => CgosLoginRenderer.GetCgosAdminInputCheckHit(point, enabled);
    public int? GetCgosAdminPlayerDialogItemHit(Point point, ICgosScreenState session) =>
        CgosLoginRenderer.GetCgosAdminPlayerDialogItemHit(point, session);
    public GoStone? GetCgosConnectionEngineSelectButtonHit(Point point, ICgosScreenState session) =>
        CgosLoginRenderer.GetCgosConnectionEngineSelectButtonHit(point, session);
    public CgosConnectionProfileEditField? GetCgosConnectionEditPanelFieldHit(Point point) =>
        CgosLoginRenderer.GetCgosConnectionEditPanelFieldHit(point);
}
