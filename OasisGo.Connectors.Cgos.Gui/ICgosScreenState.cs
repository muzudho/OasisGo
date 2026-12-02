#nullable disable
namespace OasisGo.Connectors.Cgos.Gui;

public interface ICgosScreenState
{
    global::OasisGo.Connectors.Cgos.Application.CgosConnectionProfileEditField? ActiveCgosConnectionEditField { get; }
    global::OasisGo.Connectors.Cgos.Application.CgosPlayerCredentialField? ActiveCgosCredentialField { get; }
    global::KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone? ActiveCgosCredentialStone { get; }
    global::System.Boolean CanDeleteSelectedCgosConnectionProfile { get; }
    global::System.Boolean CanMoveCgosConnectionSelectionPage(global::System.Int32 step);
    global::System.Boolean CanSendCgosAdminMatch { get; }
    global::System.String CgosAdminBlackPlayerName { get; }
    global::System.String CgosAdminLogDirectory { get; }
    global::System.Int32 CgosAdminPlayerDialogSelectionIndex { get; }
    global::System.Int32 CgosAdminPlayerSelectionPageIndex { get; }
    global::KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone CgosAdminPlayerSelectionTarget { get; }
    global::System.String CgosAdminStatusMessage { get; }
    global::System.Collections.Generic.IReadOnlyList<global::System.String> CgosAdminWaitingPlayers { get; }
    global::System.String CgosAdminWhitePlayerName { get; }
    global::System.String CgosBlackConnectionElapsedDisplay { get; }
    global::System.String CgosBlackConnectionLogDirectory { get; }
    global::System.String CgosBlackConnectionStatusMessage { get; }
    global::System.String CgosBlackEngineDescription { get; }
    global::System.String CgosBlackGtpResponseWaitDisplay { get; }
    global::System.Int32 CgosConnectionEditCaretIndex { get; }
    global::System.Int32 CgosConnectionEditSelectionLength { get; }
    global::System.Int32 CgosConnectionEditSelectionStart { get; }
    global::System.String CgosConnectionEditWarning { get; }
    global::OasisGo.Connectors.Cgos.Application.CgosConnectionFlowKind CgosConnectionFlowKind { get; }
    global::System.String CgosConnectionLogDirectory { get; }
    global::KifuwarabeGo2026.GameOasis.Application.Catalogs.CatalogOrderEditor<global::OasisGo.Connectors.Cgos.Application.CgosConnectionProfile> CgosConnectionOrderEditor { get; }
    global::System.Collections.Generic.IReadOnlyList<global::OasisGo.Connectors.Cgos.Application.CgosConnectionProfile> CgosConnectionProfiles { get; }
    global::System.Collections.Generic.IReadOnlyList<global::System.String> CgosConnectionRecentOutput { get; }
    global::System.Int32 CgosConnectionSelectionPageIndex { get; }
    global::System.Int32 CgosCredentialCaretIndex { get; }
    global::System.Int32 CgosCredentialSelectionLength { get; }
    global::System.Int32 CgosCredentialSelectionStart { get; }
    global::System.String CgosPracticeUnexpectedColor { get; }
    global::System.Int32 CgosPracticeUnexpectedGameId { get; }
    global::System.Int32 CgosPracticeUnexpectedMoveCount { get; }
    global::System.String CgosPracticeUnexpectedOpponent { get; }
    global::System.String CgosPracticeUnexpectedTimeDisplay { get; }
    global::System.String CgosWhiteConnectionElapsedDisplay { get; }
    global::System.String CgosWhiteConnectionLogDirectory { get; }
    global::System.String CgosWhiteConnectionStatusMessage { get; }
    global::System.String CgosWhiteEngineDescription { get; }
    global::System.String CgosWhiteGtpResponseWaitDisplay { get; }
    global::OasisGo.Connectors.Cgos.Application.WifiConnectionSnapshot CgosWifiConnection { get; }
    global::System.Int32 GetCgosAdminPlayerSelectionPageCount();
    global::System.String GetCgosConnectionEditFieldText(global::OasisGo.Connectors.Cgos.Application.CgosConnectionProfileEditField field);
    global::System.Int32 GetCgosConnectionSelectionPageCount();
    global::System.String GetCgosCredential(global::KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone stone, global::OasisGo.Connectors.Cgos.Application.CgosPlayerCredentialField field);
    global::System.String GetCgosRandomSeedText(global::KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone stone);
    global::System.Collections.Generic.IEnumerable<global::System.Int32> GetVisibleCgosConnectionProfileIndexes();
    global::System.Boolean IsAnyCgosProcessRunning { get; }
    global::System.Boolean IsCgosAdminInputEnabled { get; }
    global::System.Boolean IsCgosAdminPlayerSelectionDialogOpen { get; }
    global::System.Boolean IsCgosAdminRunning { get; }
    global::System.Boolean IsCgosBlackConnectionRunning { get; }
    global::System.Boolean IsCgosConnectionAddPanelMode { get; }
    global::System.Boolean IsCgosConnectionEditDirty { get; }
    global::System.Boolean IsCgosConnectionEditPanelOpen { get; }
    global::System.Boolean IsCgosGameInProgress { get; }
    global::System.Boolean IsCgosPlayer2InputEnabled { get; }
    global::System.Boolean IsCgosPracticeResignConfirmationPending { get; }
    global::System.Boolean IsCgosPracticeResignRequested { get; }
    global::System.Boolean IsCgosPracticeUnexpectedGameInProgress { get; }
    global::System.Boolean IsCgosWhiteConnectionRunning { get; }
    global::System.Boolean IsClientIdentityProfileEditPanelOpen { get; }
    global::System.Boolean IsClientIdentityProfileSelectionPanelOpen { get; }
    global::System.Boolean IsGtpEngineEditPanelOpen { get; }
    global::System.Boolean IsGtpEngineSelectionDialogOpen { get; }
    global::System.Boolean IsPlayerEditPanelOpen { get; }
    global::System.Boolean IsPlayerSelectionDialogOpen { get; }
    global::System.Boolean IsQuickClientIdentitySelectionPanelOpen { get; }
    global::KifuwarabeGo2026.GameOasis.Application.Profiles.EntryProfile SelectedCgosBlackEntryProfile { get; }
    global::KifuwarabeGo2026.GameOasis.Application.Profiles.GtpEngineProfile SelectedCgosBlackGtpEngineProfile { get; }
    global::OasisGo.Connectors.Cgos.Application.CgosConnectionProfile SelectedCgosConnectionProfile { get; }
    global::System.Int32 SelectedCgosConnectionProfileIndex { get; }
    global::KifuwarabeGo2026.GameOasis.Application.Profiles.EntryProfile SelectedCgosWhiteEntryProfile { get; }
    global::KifuwarabeGo2026.GameOasis.Application.Profiles.GtpEngineProfile SelectedCgosWhiteGtpEngineProfile { get; }
    global::System.Boolean SupportsCgosRandomSeed(global::KifuwarabeGo2026.Reference.PlayDomain.Go.GoStone stone);
}
