namespace KifuwarabeGo2026.GameOasis.Gui.Presentation.Pages.EditTournamentRule;

using Microsoft.Xna.Framework;

/// <summary>移行中のrendererが画面所有領域を参照するための名前付きアダプターです。</summary>
internal static class TournamentRulesScreenBounds
{
    private static TournamentRulesScreen Screen => TournamentRulesScreen.Default;

    internal static Rectangle TournamentRulesSelectionDialogBounds => Screen.SelectionDialogBounds;
    internal static Rectangle TournamentRulesSelectionDialogListBounds => Screen.SelectionListBounds;
    internal static Rectangle TournamentRulesSelectionDialogPropertyBounds => Screen.SelectionPropertyBounds;
    internal static Rectangle TournamentRulesSelectionDialogListItemBounds(int index) => Screen.GetListItemBounds(index);
    internal static Rectangle TournamentRulesSelectionDialogPropertyRowBounds(int index) => Screen.GetPropertyRowBounds(index);
    internal static Rectangle TournamentRulesDeleteConfirmationBounds => Screen.DeleteConfirmationBounds;
    internal static Rectangle TournamentRulesAddPanelBounds => Screen.AddPanelBounds;
    internal static Rectangle TournamentRulesAddPanelEditorBounds => Screen.AddPanelEditorBounds;
    internal static Rectangle TournamentRulesAddPanelDisplayNameRowBounds => Screen.AddPanelDisplayNameRowBounds;
    internal static Rectangle TournamentRulesAddPanelDisplayNameTextBounds => Screen.AddPanelDisplayNameTextBounds;
    internal static Rectangle TournamentRulesAddPanelFileRowBounds => Screen.AddPanelFileRowBounds;
}
