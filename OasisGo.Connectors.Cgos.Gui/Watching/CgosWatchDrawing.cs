namespace KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.OnlineMatch.Cgos.Watch;

using System;
using Microsoft.Xna.Framework;
using KifuwarabeGo2026.GameOasis.Gui.Application.GoApps.Formal.OnlineMatch.Cgos.Watching;

/// <summary>Shared Go board and chart drawing supplied by the current host.</summary>
public sealed record CgosWatchDrawing(
    bool IsReviewChartPopupOpen,
    bool IsSgfAutoSaveAvailable,
    string? HumanLoginName,
    int PrimaryValueX,
    Action<CgosGameObservation> DrawBoard,
    Action<CgosGameObservation, int, int, int> DrawPlayers,
    Action<CgosGameObservation, Point> DrawMoveTrend,
    Action<CgosGameObservation, Point> DrawPopupTrend,
    Action<CgosGameObservation, Point> DrawReplayNavigation,
    Action<Point> DrawReplayEditIcon,
    Action<Rectangle, Point> DrawSgfAutoSave);
