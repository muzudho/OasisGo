namespace KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.LocalMatch;

using StationeryUI.MonoGame.Controls.Button;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using Microsoft.Xna.Framework;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.RandomSeedRow;
using StationeryUI.MonoGame;

/// <summary>囲碁のローカル対局準備画面と操作領域を所有します。</summary>
public sealed class LocalMatchScreen
{
    public const int SetupBlackPlayerRowY = 646;
    public const int SetupWhitePlayerRowY = 750;
    public const int SetupBlackEngineButtonY = 704;
    public const int SetupWhiteEngineButtonY = 808;

    private readonly PlayerSelectorRenderer _playerSelector = new();

    public static LocalMatchScreen Default { get; } = new();

    private LocalMatchScreen()
    {
        StartPlayingButton = new Button(new Rectangle(1658, 920, 154, 56), "START", 0.48f);
        ImportSgfButton = new Button(new Rectangle(1492, 184, 320, 56), "KIFU INPUT (SGF)", 0.34f);
        BackToTitleButton = new Button(new Rectangle(1642, 104, 170, 52), "BACK TO TITLE", 0.32f);
        TournamentSelectButton = new Button(new Rectangle(1144, 184, 320, 56), "TOURNAMENT SELECT", 0.32f);
        StartReviewingButton = new Button(new Rectangle(1315, 920, 154, 56), "KIFU REVIEW", 0.32f);
        StartBoardEditingButton = new Button(new Rectangle(1486, 920, 154, 56), "EDIT BOARD", 0.36f);
        BlackPlayerKindRow = new PlayerKindSelectionRow(SetupBlackPlayerRowY);
        WhitePlayerKindRow = new PlayerKindSelectionRow(SetupWhitePlayerRowY);
        PonnukiBlackPlayerKindRow = new PlayerKindSelectionRow(646);
        PonnukiWhitePlayerKindRow = new PlayerKindSelectionRow(750);
    }

    public Rectangle LocalUseCardBounds { get; } = new(508, 404, 438, 300);
    public Button StartPlayingButton { get; }
    public Button ImportSgfButton { get; }
    public Button BackToTitleButton { get; }
    public Button TournamentSelectButton { get; }
    public Button StartReviewingButton { get; }
    public Button StartBoardEditingButton { get; }
    public PlayerKindSelectionRow BlackPlayerKindRow { get; }
    public PlayerKindSelectionRow WhitePlayerKindRow { get; }
    public PlayerKindSelectionRow PonnukiBlackPlayerKindRow { get; }
    public PlayerKindSelectionRow PonnukiWhitePlayerKindRow { get; }
    public PlayerKindSelectionRow GetPlayerKindRow(GoStone stone, bool isPonnuki) =>
        (stone, isPonnuki) switch
        {
            (GoStone.Black, false) => BlackPlayerKindRow,
            (GoStone.White, false) => WhitePlayerKindRow,
            (GoStone.Black, true) => PonnukiBlackPlayerKindRow,
            _ => PonnukiWhitePlayerKindRow,
        };

    public int GetHumanPlayerNameCaretIndex(KfwStationeryDrawingTools drawingContext, Point point,
        GoStone stone, string text, bool isPonnuki) =>
        drawingContext.GetTextCaretIndex(point.X, text,
            GetPlayerKindRow(stone, isPonnuki).HumanNameTextBounds, 0.42f);

    public GoStone? GetHumanPlayerNameHit(Point point, GoPlayerKind blackKind, GoPlayerKind whiteKind, bool isPonnuki)
    {
        if (blackKind == GoPlayerKind.Human && GetPlayerKindRow(GoStone.Black, isPonnuki).HumanNameRowBounds.Contains(point))
            return GoStone.Black;

        return whiteKind == GoPlayerKind.Human && GetPlayerKindRow(GoStone.White, isPonnuki).HumanNameRowBounds.Contains(point)
            ? GoStone.White
            : null;
    }

    public Rectangle GetPlayerSelectorBounds(GoStone stone, bool isPonnuki) =>
        PlayerSelectorLayout.CreatePlayerSelector(GetPlayerRowY(stone, isPonnuki)).Bounds;

    public Rectangle GetHandleBounds(GoStone stone, bool isPonnuki) =>
        new(1144, GetPlayerRowY(stone, isPonnuki) + 48, 668, 40);

    public Rectangle GetHandleTextBounds(GoStone stone, bool isPonnuki)
    {
        var bounds = GetHandleBounds(stone, isPonnuki);
        return new Rectangle(1328, bounds.Y + 4, 410, 30);
    }

    public GoStone? GetHandleHit(Point point, bool isPonnuki) =>
        GetHandleBounds(GoStone.Black, isPonnuki).Contains(point) ? GoStone.Black :
        GetHandleBounds(GoStone.White, isPonnuki).Contains(point) ? GoStone.White : null;

    public LocalMatchSetupAction? GetSetupAction(Point point, LocalMatchSetupView view)
    {
        if (BackToTitleButton.IsHit(point)) return LocalMatchSetupAction.Back;
        if (ImportSgfButton.IsHit(point)) return view.HasReviewGameRecord
            ? LocalMatchSetupAction.ClearRecord : LocalMatchSetupAction.ImportRecord;
        if (view.HasReviewGameRecord && StartReviewingButton.Bounds.Contains(point)) return LocalMatchSetupAction.ReviewRecord;
        if (StartBoardEditingButton.IsHit(point)) return LocalMatchSetupAction.EditBoard;
        if (RandomSeedRowComponent.LocalMatch.GetHit(point, view.RandomSeeds) is { } seed)
            return seed == RandomSeedRowTarget.Black ? LocalMatchSetupAction.EditBlackSeed : LocalMatchSetupAction.EditWhiteSeed;
        return view.CanStart && StartPlayingButton.Bounds.Contains(point) ? LocalMatchSetupAction.StartMatch : null;
    }

    /// <summary>囲碁の対局準備画面を、ホストから受け取った表示情報で描画します。</summary>
    public void DrawSetup(KfwStationeryDrawingTools drawingContext, LocalMatchSetupView view, Point mousePoint)
    {
        BackToTitleButton.Draw(mousePoint, drawingContext);
        drawingContext.DrawVerticalResultSection(new Rectangle(1144, 184, 668, 176), "TOURNAMENT", new Color(62, 112, 105));
        TournamentSelectButton.Draw(mousePoint, drawingContext);
        ImportSgfButton.Label = view.HasReviewGameRecord ? "KIFU CLEAR (SGF)" : "KIFU INPUT (SGF)";
        ImportSgfButton.Draw(mousePoint, drawingContext);
        drawingContext.DrawResultRow(new Rectangle(1164, 292, 628, 56), "RULES", view.TournamentDisplayName, new Color(39, 68, 65), Color.White);

        drawingContext.DrawVerticalResultSection(new Rectangle(1144, 376, 668, 240), "RULES", new Color(66, 104, 116));
        drawingContext.DrawInfoStrip(1144, 384, "RULE", view.RuleName);
        drawingContext.DrawInfoStrip(1144, 440, "BOARD", $"{view.BoardSize} x {view.BoardSize}");
        drawingContext.DrawInfoStrip(1144, 496, "KOMI", view.Komi.ToString("0.0"));
        drawingContext.DrawInfoStrip(1144, 552, "MOVES", view.MoveLimit <= 0 ? "UNLIMITED" : view.MoveLimit.ToString());

        drawingContext.DrawVerticalResultSection(new Rectangle(1144, 632, 668, 216), "PLAYERS", new Color(76, 91, 126));
        DrawPlayerRow(drawingContext, view.Black, GoStone.Black, mousePoint, false);
        DrawPlayerRow(drawingContext, view.White, GoStone.White, mousePoint, false);
        RandomSeedRowComponent.LocalMatch.Draw(drawingContext, mousePoint, view.RandomSeeds);

        drawingContext.DrawVerticalResultSection(new Rectangle(1144, 916, 668, 76), "ACTION", new Color(91, 82, 105));
        StartReviewingButton.IsEnabled = view.HasReviewGameRecord;
        StartReviewingButton.Draw(mousePoint, drawingContext);
        StartBoardEditingButton.Draw(mousePoint, drawingContext);
        StartPlayingButton.Label = view.IsStarting ? "STARTING..." :
            view.IsRunning ? "RUNNING" : view.CanStart ? "START" : "ENGINE REQUIRED";
        StartPlayingButton.LabelScale = view.CanStart ? 0.48f : 0.28f;
        StartPlayingButton.IsEnabled = view.CanStart;
        StartPlayingButton.Draw(mousePoint, drawingContext);
        if (view.IsStarting)
        {
            var bounds = StartPlayingButton.Bounds;
            var center = new Vector2(bounds.Left + 13, bounds.Center.Y);
            const int segments = 12;
            var head = (int)(Environment.TickCount64 / 70 % segments);
            for (var index = 0; index < segments; index++)
            {
                var angle = MathF.Tau * index / segments;
                var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                var distance = (head - index + segments) % segments;
                var alpha = Math.Clamp(235 - distance * 15, 70, 235);
                drawingContext.DrawLine(center + direction * 4, center + direction * 9, 2,
                    new Color(91, 218, 211, alpha));
            }
        }
    }

    public void DrawPlayerRow(KfwStationeryDrawingTools drawingContext, LocalMatchPlayerView player,
        GoStone stone, Point mousePoint, bool isPonnuki)
    {
        _playerSelector.DrawEntryField(drawingContext,
            PlayerSelectorLayout.CreatePlayerSelector(GetPlayerRowY(stone, isPonnuki)) with
            {
                Label = stone == GoStone.Black ? "BLACK PLAYER" : "WHITE PLAYER",
                Value = player.DisplayName,
                IsComputer = player.IsComputer,
            }, mousePoint, stone == GoStone.Black);
        var handleBounds = GetHandleBounds(stone, isPonnuki);
        _playerSelector.DrawHandleField(drawingContext, mousePoint,
            new Rectangle(1156, handleBounds.Y + 4, 118, 32),
            GetHandleTextBounds(stone, isPonnuki), player.Handle, player.IsHandleActive,
            player.SelectionStart, player.SelectionLength, player.CaretIndex);
    }

    private static int GetPlayerRowY(GoStone stone, bool isPonnuki) =>
        (stone, isPonnuki) switch
        {
            (GoStone.Black, false) => SetupBlackPlayerRowY,
            (GoStone.White, false) => SetupWhitePlayerRowY,
            (GoStone.Black, true) => 646,
            _ => 750,
        };
}

public sealed record LocalMatchSetupView(
    string TournamentDisplayName, string RuleName, int BoardSize, decimal Komi, int MoveLimit,
    bool HasReviewGameRecord, bool IsStarting, bool IsRunning, bool CanStart,
    LocalMatchPlayerView Black, LocalMatchPlayerView White, RandomSeedRowModel RandomSeeds);

public sealed record LocalMatchPlayerView(string DisplayName, bool? IsComputer, string Handle,
    bool IsHandleActive, int SelectionStart, int SelectionLength, int CaretIndex);

public enum LocalMatchSetupAction
{
    Back,
    ImportRecord,
    ClearRecord,
    ReviewRecord,
    EditBoard,
    EditBlackSeed,
    EditWhiteSeed,
    StartMatch,
}
