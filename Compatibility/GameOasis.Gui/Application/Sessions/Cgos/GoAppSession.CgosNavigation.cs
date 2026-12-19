namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System;
using System.Collections.Generic;
using CgosFlowKind = OasisGo.Connectors.Cgos.Application.CgosConnectionFlowKind;
using KifuwarabeGo2026.Reference.PlayDomain.Go;

/// <summary>CGOSの接続プロファイル選択、画面遷移、接続開始要求を管理します。</summary>
public sealed partial class GoAppSession
{
    private static string FormatCgosConnectionElapsedDisplay(DateTime? startedAt, bool isRunning)
    {
        if (!isRunning || startedAt is null)
            return "";

        var elapsedSeconds = Math.Max(0, (int)(DateTime.Now - startedAt.Value).TotalSeconds);
        return $"RUN {elapsedSeconds / 60:00}:{elapsedSeconds % 60:00}";
    }

    public void SelectCgosConnectionProfile(int index)
    {
        if (index < 0 || index >= _cgosConnectionProfiles.Count)
            throw new ArgumentOutOfRangeException(nameof(index), index, "CGOS connection profile index is out of range.");

        SelectedCgosConnectionProfileIndex = index;
        CgosConnectionSelectionPageIndex = index / CgosConnectionSelectionPageSize;
        ApplyCgosClientIdentityCredentials(GoStone.Black);
        ApplyCgosClientIdentityCredentials(GoStone.White);
        CgosConnectionStatusMessage = "READY";
    }

    public void OpenCgosConnectionStartScreen()
    {
        if (_cgosConnectionProfiles.Count == 0)
            return;

        CloseCgosConnectionEditPanel();
        CgosConnectionFlowKind = CgosFlowKind.ConnectionStart;
        CgosConnectionStatusMessage = "READY";
    }

    public bool IsCgosWatchingScreen =>
        CgosConnectionFlowKind == CgosFlowKind.Watching && CurrentMode.Kind != GoAppModeKind.Reviewing;

    public void OpenCgosWatchingScreen()
    {
        if (CurrentMode.Kind == GoAppModeKind.Reviewing)
            ReturnFromReviewingToResting();
        CgosConnectionFlowKind = CgosFlowKind.Watching;
    }

    /// <summary>終局図を表示したまま待っている場合は、次の対局の生中継へ戻ります。</summary>
    public void FollowNextCgosGame()
    {
        if (CgosConnectionFlowKind == CgosFlowKind.Watching &&
            CurrentMode.Kind == GoAppModeKind.Reviewing && IsReviewResultPosition)
            OpenCgosWatchingScreen();
    }
    public void OpenCgosResultScreen() => CgosConnectionFlowKind = CgosFlowKind.Result;
    public void ReturnToCgosConnectionScreen() => CgosConnectionFlowKind = CgosFlowKind.ConnectionStart;

    public void ToggleCgosPlayer2Input()
    {
        if (!IsCgosWhiteConnectionRunning)
            IsCgosPlayer2InputEnabled = !IsCgosPlayer2InputEnabled;
    }

    public void ToggleCgosAdminInput()
    {
        if (!IsCgosAdminRunning)
            IsCgosAdminInputEnabled = !IsCgosAdminInputEnabled;
    }

    public void SetCgosGameInProgress(bool inProgress) => IsCgosGameInProgress = inProgress;

    public void ReturnToCgosConnectionProfiles()
    {
        CgosConnectionFlowKind = CgosFlowKind.ProfileSelection;
        CgosConnectionStatusMessage = "READY";
    }

    public void RequestCgosConnectionStart()
    {
        if (CgosConnectionFlowKind == CgosFlowKind.ConnectionStart)
            CgosConnectionStatusMessage = "CONNECT REQUESTED";
    }

    public void SetCgosConnectionProcessStatus(string statusMessage, bool isRunning, string logDirectory, IReadOnlyList<string> recentOutput)
    {
        CgosConnectionStatusMessage = statusMessage;
        IsCgosConnectionRunning = isRunning;
        CgosConnectionLogDirectory = logDirectory;
        CgosConnectionRecentOutput = recentOutput;
    }

    public void SetCgosBlackConnectionProcessStatus(string statusMessage, bool isRunning, string logDirectory, IReadOnlyList<string> recentOutput, string gtpResponseWaitDisplay = "", string engineDescription = "")
    {
        if (isRunning && !IsCgosBlackConnectionRunning)
            _cgosBlackConnectionStartedAt = DateTime.Now;
        CgosBlackConnectionStatusMessage = statusMessage;
        IsCgosBlackConnectionRunning = isRunning;
        CgosBlackConnectionLogDirectory = logDirectory;
        CgosBlackConnectionRecentOutput = recentOutput;
        CgosBlackGtpResponseWaitDisplay = gtpResponseWaitDisplay;
        CgosBlackEngineDescription = isRunning ? engineDescription : "";
    }

    public void SetCgosWhiteConnectionProcessStatus(string statusMessage, bool isRunning, string logDirectory, IReadOnlyList<string> recentOutput, string gtpResponseWaitDisplay = "", string engineDescription = "")
    {
        if (isRunning && !IsCgosWhiteConnectionRunning)
            _cgosWhiteConnectionStartedAt = DateTime.Now;
        CgosWhiteConnectionStatusMessage = statusMessage;
        IsCgosWhiteConnectionRunning = isRunning;
        CgosWhiteConnectionLogDirectory = logDirectory;
        CgosWhiteConnectionRecentOutput = recentOutput;
        CgosWhiteGtpResponseWaitDisplay = gtpResponseWaitDisplay;
        CgosWhiteEngineDescription = isRunning ? engineDescription : "";
    }

    public void SetCgosAdminProcessStatus(string statusMessage, bool isRunning, string logDirectory, IReadOnlyList<string> recentOutput)
    {
        CgosAdminStatusMessage = statusMessage;
        IsCgosAdminRunning = isRunning;
        CgosAdminLogDirectory = logDirectory;
        CgosAdminRecentOutput = recentOutput;
    }
}
