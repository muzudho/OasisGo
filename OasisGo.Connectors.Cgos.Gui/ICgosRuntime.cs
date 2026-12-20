namespace OasisGo.Connectors.Cgos.Gui;

using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Connect;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using Microsoft.Xna.Framework;
using OasisGo.Connectors.Cgos.Application;
using StationeryUI.MonoGame;

public enum CgosView { Connection, Watch, ResultReview }
public enum CgosGameEvent { Started, Finished, PracticeFinished, Interrupted, PracticeInterrupted }

public sealed record CgosPlayerStart(GtpEngineProfile? Engine, string LoginName, string Password, bool Human)
{
    public override string ToString() => nameof(CgosPlayerStart);
}

public sealed record CgosProcessStatus(string Message, bool Running, string LogDirectory, IReadOnlyList<string> Output,
    string GtpWait = "", string Engine = "");

public sealed record CgosPracticeStatus(bool Active, int GameId, string Opponent, GoStone Color, int Moves, TimeSpan Remaining);

public sealed record CgosViewState(bool Foreground, bool WaitingScreen, bool Watching, bool Reviewing, bool WatchOrResult);

/// <summary>Existing Go lobby services used by the dynamically loaded CGOS runtime.</summary>
public sealed record CgosRuntimeHost(
    CgosConnectionServices ProcessServices,
    Func<CgosConnectionProfile> Profile,
    Func<GoStone, CgosPlayerStart> PlayerStart,
    Func<GoStone, string> LoginName,
    Func<GoStone, string?> EntryName,
    Func<bool> AllowConnection,
    Action PollWifi,
    Action<GoStone?, CgosProcessStatus> PublishStatus,
    Action<IReadOnlyList<string>> PublishAdminPlayers,
    Action<CgosPracticeStatus> PublishPractice,
    Action<bool> PublishGameInProgress,
    Action<CgosGameEvent> OnGameEvent,
    Func<CgosViewState> ViewState,
    Action<bool> SetNotificationModal,
    Action PlayMoveSound,
    Action PlayMatchChime,
    Action<string, string> LogApplication)
{
    public Func<GoStone?, IReadOnlyDictionary<string, string>>? CaptureResumeSelection { get; init; }
    public Action<GoStone?, IReadOnlyDictionary<string, string>>? RestoreResumeSelection { get; init; }
}

public interface ICgosRuntime
{
    CgosGameObservation Game { get; }
    CgosGameObservation PracticeGame { get; }
    bool IsRunning(GoStone? player);
    void Toggle(GoStone? player);
    void RequestAdminPlayers();
    void RequestAdminMatch(string white, string black);
    void Resign(GoStone player);
    bool ResignPracticeGame();
    void OpenLog(GoStone? player, bool tail);
    bool CanSubmitHumanMove { get; }
    void SubmitHumanMove(string vertex, GoStone color);
    void DrawNotification(KfwStationeryDrawingTools drawing, Point mouse);
    bool ClickNotification(Point point);
    void LeaveWatch();
    void DismissNotification();
}
