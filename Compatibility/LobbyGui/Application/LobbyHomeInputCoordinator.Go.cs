namespace KifuwarabeGo2026.LobbyGui.Application;

public sealed partial class LobbyHomeInputCoordinator
{
    partial void ActivateBundledTarget(LobbyHomeTarget target, ref LobbyHomeAction action)
    {
        switch (target)
        {
            case LobbyHomeTarget.LocalMatch:
                action = LobbyHomeAction.OpenLocalMatch;
                break;
            case LobbyHomeTarget.ReferenceGo:
                action = LobbyHomeAction.OpenReferenceGo;
                break;
            case LobbyHomeTarget.OnlineMatch:
                if (_catalog.Any(item => item.Target == target)) action = LobbyHomeAction.OpenOnlineMatch;
                break;
            case LobbyHomeTarget.CaptureGame:
                if (_navigation.TryOpenCasualApp(0)) action = LobbyHomeAction.OpenCaptureGame;
                break;
        }
    }
}
