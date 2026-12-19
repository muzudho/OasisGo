namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System.Collections.Generic;

public sealed partial class GoAppSession : IEntryEditorView, IClientIdentityEditorView
{
    bool IEntryEditorView.HasRegisteredEngines => GtpEngineProfiles.Count > 0;
    IReadOnlyList<ClientIdentityProfile> IClientIdentityEditorView.QuickClientIdentityTargets =>
        GetQuickClientIdentitySelectionTargets(QuickClientIdentitySelectionStone, QuickClientIdentitySelectionIsCgos);
    string IClientIdentityEditorView.QuickClientIdentityServiceLabel =>
        QuickClientIdentitySelectionIsCgos ? "ONLINE MATCH (CGOS)" : "LOCAL MATCH";
}
