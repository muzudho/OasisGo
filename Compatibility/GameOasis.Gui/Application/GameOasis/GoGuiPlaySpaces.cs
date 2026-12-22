namespace KifuwarabeGo2026.GameOasis.Gui.Application.GameOasis;

using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.Reference.PlayRoomEngine.Go;
using KifuwarabeGo2026.Reference.PlayRoomEngine.Ponnuki;
using KifuwarabeGo2026.Reference.PlayRoomGui.Common;

/// <summary>OasisGoが提供するProtocol SとGUIの対応情報です。</summary>
public static class GoGuiPlaySpaces
{
    public static GameOasisPlaySpaceRegistration[] Create() =>
    [
        new(new GoPlaySpaceProtocol(), GoBoardActionAdapters.Go, GameBoardProjection.Project,
            GameOasisSessionPresets.Create(new(GameOasisOfficialNames.Go))),
        new(new PonnukiPlaySpaceProtocol(), GoBoardActionAdapters.Ponnuki, GameBoardProjection.Project,
            GameOasisSessionPresets.Create(new(GameOasisOfficialNames.Ponnuki))),
    ];
}
