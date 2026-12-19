namespace KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;

using global::GameOasis.Shared.GameRecords;
using System.Collections.Generic;
using System.Linq;

/// <summary>囲碁の黒視点評価値から共通スコア軸の範囲を求めます。</summary>
public static class MoveTrendScoreAxis
{
    public const double DefaultMaximum = 20.0;

    public static double CalculateMaximum(IReadOnlyList<MoveTrendPoint> points) =>
        SymmetricScoreAxis.CalculateMaximum(points.Select(point => point.BlackPerspectiveScore), DefaultMaximum, 10.0);
}
