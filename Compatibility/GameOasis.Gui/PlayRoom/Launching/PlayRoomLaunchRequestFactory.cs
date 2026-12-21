namespace KifuwarabeGo2026.PlayRoom.Launching;

using KifuwarabeGo2026.GameOasis.Application.Profiles;
using KifuwarabeGo2026.GameOasis.Contracts.Common;
using KifuwarabeGo2026.GameOasis.Contracts.PlayRoom;
using KifuwarabeGo2026.GameOasis.Gui.Application;
using KifuwarabeGo2026.GameOasis.Gui.Application.GameOasis;
using KifuwarabeGo2026.GameOasis.Gui.Application.Local.Playing;
using KifuwarabeGo2026.GameOasis.Gui.Sgf;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

/// <summary>ロビーで選ばれた設定を、プレイルームが受け取れる起動契約へ写します。</summary>
public static class PlayRoomLaunchRequestFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static PlayRoomLaunchRequest CreateLocalMatch(GoAppSession session) =>
        CreateGoRequest(session, PlayRoomIds.Match, CreatePlayers(session));

    public static PlayRoomLaunchRequest CreateBoardEditor(GoAppSession session) =>
        CreateGoRequest(session, PlayRoomIds.BoardEditor, []);

    public static PlayRoomLaunchRequest CreateReview(GoGameRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var initialPosition = new LocalMatchInitialPosition(
            record.BoardSize,
            GoStone.Black,
            record.SetupStones.Select(stone => new LocalMatchSetupStone(stone.Stone, stone.Point)).ToArray());
        var configuration = LocalMatchGameOasisConfiguration.Create(initialPosition, record.Komi, record.TimeLimit);
        var sgf = new ContractDocument(
            "application/x-go-sgf",
            GameOasisOfficialNames.Go + ".sgf.v1",
            SgfGameRecordConverter.ToSgf(record));
        return new PlayRoomLaunchRequest(
            1,
            Guid.NewGuid().ToString("N"),
            PlayRoomIds.Review,
            GameOasisOfficialNames.Go,
            new PlaySpaceTypeId(GameOasisOfficialNames.Go),
            configuration,
            sgf,
            []);
    }

    public static PlayRoomLaunchRequest CreatePonnukiMatch(GoAppSession session, PonnukiRandomSeedSnapshot? seeds = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        var participants = new List<PlayRoomParticipant>(CreatePlayers(session));
        if (seeds is not null)
        {
            for (var index = 0; index < participants.Count; index++)
            {
                var player = participants[index];
                if (player.Kind != "computer" || player.EngineOptions is not { } options) continue;
                var stone = player.RoleId == "black" ? GoStone.Black : GoStone.White;
                participants[index] = player with { EngineOptions = options with { Content = JsonSerializer.Serialize(session.GetLocalMatchEngineGuiOptions(stone), JsonOptions) } };
            }
        }
        if (session.HasSelectedAppProviderEngine)
        {
            var provider = seeds is { } selected ? session.GetPonnukiProviderProfileForStart(selected.Provider) : session.SelectedAppProviderEngine;
            participants.Add(CreateParticipant("provider", provider.Id, provider.DisplayName, "provider", provider));
        }

        var playSpaceTypeId = new PlaySpaceTypeId(GameOasisOfficialNames.Ponnuki);
        return new(1, Guid.NewGuid().ToString("N"), PlayRoomIds.Match,
            GameOasisOfficialNames.Ponnuki, playSpaceTypeId,
            GameOasisSessionPresets.Create(playSpaceTypeId), null, participants);
    }

    private static PlayRoomLaunchRequest CreateGoRequest(GoAppSession session, string roomTypeId, IReadOnlyList<PlayRoomParticipant> participants)
    {
        ArgumentNullException.ThrowIfNull(session);
        var setupStones = new List<LocalMatchSetupStone>();
        for (var y = 0; y < session.BoardSize; y++)
        for (var x = 0; x < session.BoardSize; x++)
        {
            var stone = session.GetStone(x, y);
            if (stone != GoStone.Empty) setupStones.Add(new(stone, new GoPoint(x, y)));
        }

        var configuration = LocalMatchGameOasisConfiguration.Create(
            new LocalMatchInitialPosition(session.BoardSize, session.CurrentTurn, setupStones), session.Komi, session.MainTime);
        var initialPosition = new ContractDocument("application/x-go-sgf",
            GameOasisOfficialNames.Go + ".sgf.v1", SgfGameRecordConverter.ToSgf(session.CurrentGameRecord));
        return new(1, Guid.NewGuid().ToString("N"), roomTypeId, GameOasisOfficialNames.Go,
            new PlaySpaceTypeId(GameOasisOfficialNames.Go), configuration, initialPosition, participants);
    }

    private static IReadOnlyList<PlayRoomParticipant> CreatePlayers(GoAppSession session) =>
        [CreatePlayer(session, GoStone.Black), CreatePlayer(session, GoStone.White)];

    private static PlayRoomParticipant CreatePlayer(GoAppSession session, GoStone stone)
    {
        var entry = session.GetSelectedEntryProfile(stone);
        return CreateParticipant(stone == GoStone.Black ? "black" : "white", entry?.Id ?? "",
            session.GetLocalPlayerName(stone), session.GetPlayerKind(stone).ToString().ToLowerInvariant(),
            session.GetSelectedPlayerEngineProfile(stone));
    }

    private static PlayRoomParticipant CreateParticipant(string roleId, string entryId, string displayName, string kind, GtpEngineProfile? engine) =>
        new(roleId, entryId, displayName, kind, engine?.Id ?? "", engine is null ? null :
            new ContractDocument("application/json", GameOasisOfficialNames.Root + ".gtp-engine-options.v1",
                JsonSerializer.Serialize(engine.GuiOptions, JsonOptions)), engine is null ? null :
            new ContractDocument("application/json", PlayerConnectionSchemas.GtpProcessV1,
                JsonSerializer.Serialize(new GtpProcessConnectionDocument(
                    engine.ExecutablePath,
                    engine.WorkingDirectoryModel.Value,
                    engine.Arguments,
                    engine.EnableGtpLog,
                    engine.InitialPositionProfileId), JsonOptions)));

    private sealed record GtpProcessConnectionDocument(
        string ExecutablePath,
        string WorkingDirectory,
        string Arguments,
        bool EnableGtpLog,
        string InitialPositionProfileId);
}
