namespace KifuwarabeGo2026.GameOasis.Application.Profiles;

/// <summary>OasisGo's legacy GTP player and Ponnuki provider option definitions.</summary>
public static class GtpEngineGuiOptions
{
    public static IReadOnlyList<GtpEngineGuiOptionSpec> ForProfile(GtpEngineProfile profile) =>
        profile.DiscoveredGuiOptions ?? Specs;

    public const int MaximumTextLength = GtpEngineGuiOptionSpec.MaximumTextLength;
    public const string AvoidEyesId = "AvoidEyes", RandomSeedId = "RandomSeed", RandomMoveId = "RandomMove";
    public const string EngineTagId = "EngineTag", DebugLogFileId = "DebugLogFile", ClearCacheId = "ClearCache";
    public const string BoardSizeId = "BoardSize", InitialMoveCountId = "InitialMoveCount";
    public const string GtpBoardSizeBinding = "gtp.boardsize", NormalRandomMove = "Normal";
    public const string ChebyshevDistanceFromStarRandomMove = "ChebyshevDistanceFromStar";
    public static readonly string[] RandomMoveValues = [NormalRandomMove, ChebyshevDistanceFromStarRandomMove];
    public static readonly GtpEngineGuiOptionSpec[] Specs =
    [
        new(AvoidEyesId, "AvoidEyes", "check", "true"), new(RandomSeedId, "RandomSeed", "spin", "", 0, int.MaxValue),
        new(RandomMoveId, "RandomMove", "combo", ChebyshevDistanceFromStarRandomMove, Values: RandomMoveValues),
        new(EngineTagId, "EngineTag", "string", ""), new(DebugLogFileId, "DebugLogFile", "filename", ""),
        new(ClearCacheId, "ClearCache", "button", "false"),
    ];
    public static readonly GtpEngineGuiOptionSpec[] PonnukiProviderSpecs =
    [
        new(BoardSizeId, "BoardSize", "combo", "9", Values: ["9"], Binding: GtpBoardSizeBinding, Choices: [new("9")]),
        new(InitialMoveCountId, "InitialMoveCount", "spin", "20", 0, 20),
        new(RandomSeedId, "RandomSeed", "spin", "", 0, int.MaxValue),
    ];
    public static int KnownOptionCount => Specs.Length;
    public static bool IsSupportedBoardSize(int boardSize) => boardSize is 9 or 13 or 19;
}
