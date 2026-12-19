using GameOasis.Shared.EngineSelector;
using GameOasis.Shared.Gui.EngineSelector;
using global::StationeryUI.Platform;
namespace KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.GtpEngine;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.CatalogOrder;
using KifuwarabeGo2026.GameOasis.Gui.Presentation;
using StationeryUI.MonoGame;
using StationeryUI.MonoGame.Controls.LinkUnderline;
using StationeryUI.MonoGame.Controls.Shared.Underline;

using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.InitialPosition;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.SelectEntry;
using StationeryUI.MonoGame.Controls.StickyNote;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StationeryUI.MonoGame.Controls.ActionBadge;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.PopupFilePathTooltip;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.RightSidePanel;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.LocalMatch;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.HeadUpDisplay;

/// <summary>
/// ［エンジン選択画面］
/// </summary>
public sealed partial class GtpEngineRenderer
{

    public static bool GetGtpEngineEditPanelInitialPositionProfileButtonHit(Point point) =>
        GtpEngineEditPanelInitialPositionProfileButtonBounds.Contains(point);

    public static bool GetGtpEngineEditPanelInitialPositionMethodButtonHit(Point point) =>
        GtpEngineEditPanelInitialPositionMethodButtonBounds.Contains(point);


    public static bool GetBlackGtpEngineBrowseButtonHit(Point point) =>
        PlayerSelectorLayout.CreateComputerEngineSelector(LocalMatchScreen.SetupBlackEngineButtonY).ContainsBrowseButton(point);


    public static bool GetWhiteGtpEngineBrowseButtonHit(Point point) =>
        PlayerSelectorLayout.CreateComputerEngineSelector(LocalMatchScreen.SetupWhiteEngineButtonY).ContainsBrowseButton(point);

    public static bool GetPonnukiBlackGtpEngineBrowseButtonHit(Point point) =>
        PlayerSelectorLayout.CreateComputerEngineSelector(LocalMatchIntermissionRightSidePanel.BlackEngineButtonY).ContainsBrowseButton(point);

    public static bool GetPonnukiWhiteGtpEngineBrowseButtonHit(Point point) =>
        PlayerSelectorLayout.CreateComputerEngineSelector(LocalMatchIntermissionRightSidePanel.WhiteEngineButtonY).ContainsBrowseButton(point);

    private static string FormatInitialPositionProfile(string? id) =>
        string.IsNullOrWhiteSpace(id) ? "AUTO" : id.Trim().ToUpperInvariant();

    private static string FormatInitialPositionMethod(InitialPositionMethod? method) => method switch
    {
        null => "AUTO",
        InitialPositionMethod.FixedHandicap => "FIXED",
        InitialPositionMethod.SetFreeHandicap => "FREE",
        InitialPositionMethod.LoadSgf => "LOAD SGF",
        InitialPositionMethod.KifuwarabeAtomicSetup => "ATOMIC",
        InitialPositionMethod.SequentialPlay => "PLAY",
        _ => method.ToString()!.ToUpperInvariant(),
    };

}
