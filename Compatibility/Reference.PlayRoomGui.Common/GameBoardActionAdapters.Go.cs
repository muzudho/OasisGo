namespace KifuwarabeGo2026.Reference.PlayRoomGui.Common;

using KifuwarabeGo2026.GameOasis.Contracts.Common;

public sealed partial class GameBoardActionAdapters
{
    public static GameBoardActionAdapters Official { get; } = new(
    [
        new JsonGameBoardActionAdapter(
            new(GameOasisOfficialNames.Go),
            GameOasisOfficialNames.Go + ".action.v1",
            new HashSet<string>(StringComparer.Ordinal)
            {
                GameOasisCapabilityIds.ActionPlayPoint,
                GameOasisCapabilityIds.ActionPass,
                GameOasisCapabilityIds.ActionResign,
            }),
        new JsonGameBoardActionAdapter(
            new(GameOasisOfficialNames.Ponnuki),
            GameOasisOfficialNames.Ponnuki + ".action.v1",
            new HashSet<string>(StringComparer.Ordinal)
            {
                GameOasisCapabilityIds.ActionPlayPoint,
            }),
    ]);

}
