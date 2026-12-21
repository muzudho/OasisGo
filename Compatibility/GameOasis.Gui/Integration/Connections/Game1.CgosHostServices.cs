namespace KifuwarabeGo2026.GameOasis.Gui;

using System;
using System.IO;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Connect;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;
using KifuwarabeGo2026.GameOasis.Gui.Domain;
using KifuwarabeGo2026.GameOasis.Gui.Infrastructure.FileSystem;
using KifuwarabeGo2026.GameOasis.Gui.Infrastructure.Logging;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using OasisGo.Connectors.Cgos.Gui;

public partial class Game1
{
    // The shared Go UI also queries observation data when no connector is installed.
    private readonly CgosGameObservation _inactiveCgosObservation = new();
    private CgosGameObservation _cgosGameObservation => CgosRuntime?.Game ?? _inactiveCgosObservation;
    private CgosGameObservation _cgosPracticeUnexpectedGame => CgosRuntime?.PracticeGame ?? _inactiveCgosObservation;

    private CgosGuiHost CreateCgosGuiHost()
    {
        var processServices = new CgosConnectionServices(
            () => ApplicationSettings.Current.LogRootDirectory,
            _platformExecutableService.GetFileName,
            _desktopInstaller.OpenDirectory,
            _desktopInstaller.OpenTextFile,
            (path, app) => _desktopInstaller.OpenFileWithPreferredApplication(path, app) == DesktopOpenResult.PreferredApplication,
            _desktopInstaller.TailTextFile);
        string LoginName(GoStone player) => _session.GetCgosCredential(player, CgosPlayerCredentialField.LoginName);

        return new CgosGuiHost(OpenCgosGameServerSelector, ShowCgosView,
            new CgosRuntimeHost(
                processServices,
                () => _session.SelectedCgosConnectionProfile,
                player => new(_session.GetCgosEngineProfileForStart(player), LoginName(player),
                    _session.GetCgosCredential(player, CgosPlayerCredentialField.Password),
                    player == GoStone.Black && _session.SelectedCgosBlackEntryProfile?.Kind == EntryProfileKind.Human),
                LoginName,
                player => (player == GoStone.Black ? _session.SelectedCgosBlackEntryProfile : _session.SelectedCgosWhiteEntryProfile)?.DisplayName,
                CheckWifiBeforeCgosConnect,
                () => { if (DateTime.UtcNow >= _nextWifiRefreshUtc) RefreshCgosWifiConnection(); },
                ApplyCgosConnectionStatus,
                _session.SetCgosAdminWaitingPlayers,
                state => _session.SetCgosPracticeUnexpectedGame(state.Active, state.GameId, state.Opponent, state.Color, state.Moves, state.Remaining),
                _session.SetCgosGameInProgress,
                ApplyCgosGameEvent,
                () => new(_session.UseKind == GoAppUseKind.CgosClient, IsCgosConnectionWaitingScreen(),
                    _session.IsCgosWatchingScreen, _session.CurrentMode.Kind == GoAppModeKind.Reviewing,
                    _session.CgosConnectionFlowKind is CgosConnectionFlowKind.Watching or CgosConnectionFlowKind.Result),
                visible =>
                {
                    if (visible) _session.ActivateModalWindow(ActiveWindowId.CgosMatchNotification);
                    else _session.DeactivateModalWindow(ActiveWindowId.CgosMatchNotification);
                },
                () => PlayPlaceStoneSound(), PlayUpcomingMatchChime, GuiOperationLog.App)
            {
                CaptureResumeSelection = _session.CaptureCgosResumeSelection,
                RestoreResumeSelection = _session.RestoreCgosResumeSelection,
            },
            DrawCgosModule);
    }

    private void ApplyCgosConnectionStatus(GoStone? player, CgosProcessStatus status)
    {
        if (player == GoStone.Black)
            _session.SetCgosBlackConnectionProcessStatus(status.Message, status.Running, status.LogDirectory, status.Output, status.GtpWait, status.Engine);
        else if (player == GoStone.White)
            _session.SetCgosWhiteConnectionProcessStatus(status.Message, status.Running, status.LogDirectory, status.Output, status.GtpWait, status.Engine);
        else
            _session.SetCgosAdminProcessStatus(status.Message, status.Running, status.LogDirectory, status.Output);
    }

    private void ApplyCgosGameEvent(CgosGameEvent gameEvent)
    {
        switch (gameEvent)
        {
            case CgosGameEvent.Started:
                _session.SetCgosResultSgfSaved(false);
                if (_session.UseKind == GoAppUseKind.CgosClient)
                {
                    _session.ResetLiveChartAutoUpdate();
                    _session.FollowNextCgosGame();
                }
                break;
            case CgosGameEvent.Finished:
                TryAutoSaveCgosGame();
                break;
            case CgosGameEvent.PracticeFinished:
                TryAutoSaveCgosPracticeUnexpectedGame();
                break;
            case CgosGameEvent.Interrupted:
            case CgosGameEvent.PracticeInterrupted:
                if (_session.IsSgfAutoSaveEnabled)
                {
                    var game = gameEvent == CgosGameEvent.Interrupted ? _cgosGameObservation : _cgosPracticeUnexpectedGame;
                    var attempt = _cgosRecordSaver.SaveInterrupted(_session.SelectedCgosConnectionProfile, game,
                        _session.IsSgfAutoSaveEnabled, GoRecordPreferences.Current.SgfSaveDirectory, OnGoRecordSaveFailed);
                    if (attempt is not null) ReportGoRecordSave(attempt.Path);
                }
                break;
        }
    }

    private void ShowCgosView(CgosView view)
    {
        _session.SelectUseKind(GoAppUseKind.CgosClient);
        if (_session.CurrentMode.Kind == GoAppModeKind.Reviewing)
            _session.ReturnFromReviewingToResting();
        switch (view)
        {
            case CgosView.Watch: _session.OpenCgosWatchingScreen(); break;
            case CgosView.ResultReview: StartReviewingCgosResult(); break;
            case CgosView.Connection: _session.ReturnToCgosConnectionScreen(); break;
        }
    }
}
