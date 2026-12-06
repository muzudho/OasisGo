namespace OasisGo.Connectors.Cgos.Gui.Module;

using Microsoft.Xna.Framework;
using StationeryUI.MonoGame;

internal sealed partial class CgosRuntime
{
    private const double CountdownSeconds = 10;
    private const double FadeSeconds = 1.2;
    private const double ButtonDelaySeconds = 0.30;

    private enum NotificationMode { None, Countdown, Deferred }
    private readonly ICgosMatchNotification _notification;
    private NotificationMode _mode;
    private DateTimeOffset _shownAt;
    private int _notifiedGame;
    private double AgeSeconds => (DateTimeOffset.UtcNow - _shownAt).TotalSeconds;

    private void BeginNotification(CgosViewState view)
    {
        if (_notifiedGame == Game.GameId) return;
        _notifiedGame = Game.GameId;
        _shownAt = DateTimeOffset.UtcNow;
        _mode = view.WaitingScreen ? NotificationMode.Countdown : NotificationMode.Deferred;
        _host.SetNotificationModal(true);
        _host.PlayMatchChime();
        _host.LogApplication("CGOS match notification opened", $"gameId={Game.GameId} mode={_mode}");
    }

    private void UpdateNotification(CgosViewState view)
    {
        if (_mode == NotificationMode.None) return;
        if ((view.Watching && _notifiedGame == Game.GameId) ||
            (Game.IsFinished && !view.Reviewing && view.WatchOrResult))
        {
            DismissNotification();
            return;
        }
        if (_mode != NotificationMode.Countdown) return;
        if (!view.WaitingScreen)
            DeferNotification("Left CGOS connection waiting screen");
        else if (AgeSeconds >= CountdownSeconds)
            OpenNotification("Countdown completed");
    }

    public void DrawNotification(KfwStationeryDrawingTools drawing, Point mouse)
    {
        var view = _host.ViewState();
        if (!view.Foreground || _mode == NotificationMode.None) return;
        var age = AgeSeconds;
        var opacity = (float)Math.Clamp(age / FadeSeconds, 0, 1);
        _notification.Draw(drawing, mouse, _mode == NotificationMode.Deferred, Game.IsFinished,
            Math.Max(0, (int)Math.Ceiling(CountdownSeconds - age)), opacity, opacity, age >= ButtonDelaySeconds, !view.Watching);
    }

    public bool ClickNotification(Point point)
    {
        if (_mode == NotificationMode.None) return false;
        if (_mode == NotificationMode.Deferred)
        {
            if (_host.ViewState().Watching || !_notification.DeferredWatchButton.IsHit(point))
                return _notification.IsDeferredBannerHit(point);
            OpenNotification("Pressed deferred match notification");
            return true;
        }
        var enabled = AgeSeconds >= ButtonDelaySeconds;
        _notification.WatchNowButton.IsEnabled = enabled;
        _notification.WatchLaterButton.IsEnabled = enabled;
        if (_notification.WatchNowButton.IsHit(point))
        {
            OpenNotification("Pressed WATCH NOW");
            return true;
        }
        if (_notification.WatchLaterButton.IsHit(point))
        {
            DeferNotification("Pressed WATCH LATER");
            return true;
        }
        return _notification.IsBannerHit(point);
    }

    private void OpenNotification(string reason)
    {
        _context.Log(Game.IsFinished ? "Opened notified CGOS result" : "Opened notified CGOS match",
            $"gameId={Game.GameId} reason={reason}");
        DismissNotification();
        _gui.ShowView(Game.IsFinished ? CgosView.ResultReview : CgosView.Watch);
    }

    private void DeferNotification(string reason)
    {
        _mode = NotificationMode.Deferred;
        _shownAt = DateTimeOffset.UtcNow;
        _context.Log("Deferred CGOS match notification", $"gameId={Game.GameId} reason={reason}");
    }

    public void LeaveWatch()
    {
        RestoreNotificationAfterLeavingView();
        _gui.ShowView(CgosView.Connection);
    }

    private void RestoreNotificationAfterLeavingView()
    {
        if (!Game.IsStarted || Game.IsFinished) return;
        _notifiedGame = Game.GameId;
        _mode = NotificationMode.Deferred;
        _shownAt = DateTimeOffset.UtcNow;
        _host.SetNotificationModal(true);
        _context.Log("Restored CGOS match notification after leaving view", $"gameId={Game.GameId}");
    }

    public void DismissNotification()
    {
        _mode = NotificationMode.None;
        _host.SetNotificationModal(false);
    }
}
