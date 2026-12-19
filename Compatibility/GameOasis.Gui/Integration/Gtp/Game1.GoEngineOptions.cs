namespace KifuwarabeGo2026.GameOasis.Gui;

using KifuwarabeGo2026.GameOasis.Application.Profiles;

public partial class Game1
{
    private bool IsEditingEntryRandomSeed => _session.IsEntryEngineOptionsDialogOpen &&
        _activeGtpEngineIntegerOption?.Id == GtpEngineGuiOptions.RandomSeedId;

    private bool IsEditingRandomSeed => _activeLocalMatchRandomSeedStone is not null ||
        _activePonnukiRandomSeedRole is not null || _activeCgosRandomSeedStone is not null || IsEditingEntryRandomSeed;
}
