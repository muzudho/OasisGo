namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System;
using System.Collections.Generic;
using System.Linq;
using KifuwarabeGo2026.Reference.PlayDomain.Go;

public sealed partial class GoAppSession
{
    public IReadOnlyDictionary<string, string> CaptureCgosResumeSelection(GoStone? player)
    {
        var profile = SelectedCgosConnectionProfile;
        var result = new Dictionary<string, string> { ["destinationId"] = profile.Id, ["endpoint"] = profile.EndpointKey };
        if (player is not { } stone) return result;
        var entry = stone == GoStone.Black ? SelectedCgosBlackEntryProfile : SelectedCgosWhiteEntryProfile;
        var engine = stone == GoStone.Black ? SelectedCgosBlackGtpEngineProfile : SelectedCgosWhiteGtpEngineProfile;
        var identity = GetSelectedCgosClientIdentityProfile(stone);
        result["entryId"] = entry?.Id ?? "";
        result["engineId"] = engine?.Id ?? "";
        result["identityId"] = identity?.Id ?? "";
        result["human"] = (entry?.Kind == EntryProfileKind.Human).ToString();
        // Temporary credentials must never be copied to the restart journal.
        result["temporaryCredentials"] = (identity is null || identity.LoginName != GetCgosCredential(stone, CgosPlayerCredentialField.LoginName) ||
            identity.LoginPass != GetCgosCredential(stone, CgosPlayerCredentialField.Password)).ToString();
        return result;
    }

    public void RestoreCgosResumeSelection(GoStone? player, IReadOnlyDictionary<string, string> selection)
    {
        var destination = _cgosConnectionProfiles.FindIndex(profile => profile.Id == selection.GetValueOrDefault("destinationId") &&
            profile.EndpointKey == selection.GetValueOrDefault("endpoint"));
        if (destination < 0) throw new InvalidOperationException("CGOS の接続先が変更されています。");
        if (IsAnyCgosProcessRunning && SelectedCgosConnectionProfileIndex != destination)
            throw new InvalidOperationException("別の CGOS 接続先が稼働中です。");
        SelectCgosConnectionProfile(destination);
        if (player is not { } stone)
        {
            if (!IsCgosAdminInputEnabled) ToggleCgosAdminInput();
            return;
        }
        var entryId = selection.GetValueOrDefault("entryId") ?? "";
        var identityId = selection.GetValueOrDefault("identityId") ?? "";
        if (!TrySelectCgosEntryProfile(stone, entryId) || !TrySelectCgosClientIdentityProfile(stone, identityId))
            throw new InvalidOperationException("CGOS のエントリーまたは認証情報が見つかりません。");
        var entry = stone == GoStone.Black ? SelectedCgosBlackEntryProfile : SelectedCgosWhiteEntryProfile;
        if ((entry?.Kind == EntryProfileKind.Human).ToString() != selection.GetValueOrDefault("human"))
            throw new InvalidOperationException("CGOS のエントリー種別が変更されています。");
        if (entry?.Kind == EntryProfileKind.Computer)
        {
            var engineIndex = FindGtpEngineIndex(selection.GetValueOrDefault("engineId") ?? "");
            if (engineIndex < 0 || _gtpEngineProfiles[engineIndex].GetLaunchConfiguration().GetFingerprint() is null)
                throw new InvalidOperationException("CGOS の思考エンジンが見つかりません。");
            SetSelectedCgosGtpEngineIndex(stone, engineIndex);
        }
        if (stone == GoStone.White && !IsCgosPlayer2InputEnabled) ToggleCgosPlayer2Input();
        if (selection.GetValueOrDefault("temporaryCredentials") == bool.TrueString)
            throw new InvalidOperationException("一時的な CGOS 認証情報は再入力してください。");
    }
}
