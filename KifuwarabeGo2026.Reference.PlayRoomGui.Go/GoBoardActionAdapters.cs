namespace KifuwarabeGo2026.Reference.PlayRoomGui.Common;

using KifuwarabeGo2026.GameOasis.Contracts.Common;

public static class GoBoardActionAdapters
{
    public static IGameBoardActionAdapter Go { get; } = new JsonGameBoardActionAdapter(
        new(GameOasisOfficialNames.Go),
        GameOasisOfficialNames.Go + ".action.v1",
        new HashSet<string>(StringComparer.Ordinal)
        {
            GameOasisCapabilityIds.ActionPlayPoint,
            GameOasisCapabilityIds.ActionPass,
            GameOasisCapabilityIds.ActionResign,
        });

    public static IGameBoardActionAdapter Ponnuki { get; } = new JsonGameBoardActionAdapter(
        new(GameOasisOfficialNames.Ponnuki),
        GameOasisOfficialNames.Ponnuki + ".action.v1",
        new HashSet<string>(StringComparer.Ordinal)
        {
            GameOasisCapabilityIds.ActionPlayPoint,
        });

    public static GameBoardActionAdapters Official { get; } = new([Go, Ponnuki]);
}