namespace OasisGo.Connectors.Cgos.Gui;
using Microsoft.Xna.Framework;
using StationeryUI.MonoGame;
public sealed record CgosSharedUi(
    Action<KfwStationeryDrawingTools, ICgosScreenState, Point> EntrySelection,
    Action<KfwStationeryDrawingTools, ICgosScreenState, Point> EntryEdit,
    Action<KfwStationeryDrawingTools, ICgosScreenState, Point> EntryPanels,
    Action<KfwStationeryDrawingTools, ICgosScreenState, Point> EnginePanels,
    Action<KfwStationeryDrawingTools, ICgosScreenState, Point> ConnectionOrder,
    Action<KfwStationeryDrawingTools, ICgosScreenState, Point> Seeds);
