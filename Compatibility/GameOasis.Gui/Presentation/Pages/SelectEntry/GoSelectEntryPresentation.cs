namespace KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.SelectEntry;

using System;
using System.Linq;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.GameOasis.Gui.Presentation.Shared.CatalogOrder;
using Microsoft.Xna.Framework;
using StationeryUI.MonoGame;

public static class GoSelectEntryPresentation
{
    public static SelectEntryView Create(GoAppSession session)
    {
        var management = session.PlayerSelectionPurpose == PlayerSelectionPurpose.Management;
        var cgos = session.PlayerSelectionPurpose == PlayerSelectionPurpose.Cgos;
        var target = cgos
            ? session.PlayerSelectionTargetStone == GoStone.Black ? "PLAYER 1" : "PRACTICE PLAYER"
            : session.PlayerSelectionTargetStone == GoStone.Black ? "BLACK" : "WHITE";
        var title = management ? "ENTRY PROFILES" : cgos ? $"ENTRY ({target})" : $"SELECT ENTRY ({target})";
        var rows = session.PlayerSelectionOrder.Skip(session.PlayerSelectionPageIndex * SelectEntryScreen.PageSize)
            .Take(SelectEntryScreen.PageSize).Select(index =>
            {
                var player = session.EntryProfiles[index];
                var computer = player.Kind == EntryProfileKind.Computer;
                var detail = session.GetPlayerSelectionDetail(index);
                var text = computer ? $"ENGINE: {detail}" : detail;
                if (cgos && computer) text += $" / {session.CgosEntryProtocolStatus(index)}";
                return new EntryCardView(player.DisplayName, text, computer, index == session.PlayerDialogSelectionIndex);
            }).ToArray();
        var selected = session.PlayerDialogSelectionIndex;
        var showSettings = !management && selected >= 0 && selected < session.EntryProfiles.Count &&
            session.EntryProfiles[selected].Kind == EntryProfileKind.Computer;
        var protocolCheck = cgos && session.CgosDialogEntryEngine is not null
            ? new EntryProtocolCheckView(session.IsCgosEngineProtocolChecking ? "確認中…" : "プロトコル再確認", !session.IsCgosEngineProtocolChecking)
            : null;
        return new(title, management, rows,
            management ? session.GetManagedPlayerClientIdentities() : session.GetPlayerSelectionClientIdentities(),
            session.ClientIdentityDialogSelectionIndex, session.PlayerSelectionPageIndex,
            Math.Max(1, (int)Math.Ceiling(session.EntryProfiles.Count / (double)SelectEntryScreen.PageSize)),
            session.EntryProfiles.Count, session.CanCommitPlayerSelection, selected >= 0, session.CanDeleteSelectedEntryProfile,
            showSettings, protocolCheck);
    }

    public static void Draw(KfwStationeryDrawingTools drawing, GoAppSession session, Point mouse)
    {
        if (!session.IsPlayerSelectionDialogOpen) return;
        SelectEntryPresenter.Default.Draw(drawing, Create(session), mouse);
        CatalogOrderPresenter.Default.Draw(drawing, session.PlayerOrderEditor, "PLAYERS", mouse,
            player => player.DisplayName, player => player.Kind == EntryProfileKind.Computer
                ? $"ENGINE: {session.GetEntryProfileSummary(player)}" : session.GetEntryProfileSummary(player),
            player => player.Kind == EntryProfileKind.Computer);
    }
}

public sealed partial class SelectEntryPresenter
{
    public void Draw(KfwStationeryDrawingTools drawingContext, GoAppSession session, Point mousePoint) =>
        GoSelectEntryPresentation.Draw(drawingContext, session, mousePoint);
}
