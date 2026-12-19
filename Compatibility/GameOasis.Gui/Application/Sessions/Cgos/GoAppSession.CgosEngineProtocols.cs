namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System;
using System.Collections.Generic;
using System.Linq;
using global::GameOasis.Shared.EngineSelector;
using KifuwarabeGo2026.Reference.PlayDomain.Go;
using KifuwarabeGo2026.GameOasis.Application.Profiles;
using OasisGo.Connectors.Cgos.Application;

public sealed partial class GoAppSession
{
    private readonly EngineProtocolHistory _cgosEngineProtocols = new("GTP");
    private readonly Dictionary<string, (int Priority, string Status)> _cgosEngineChoices = new();
    public bool IsCgosEngineProtocolChecking { get; set; }

    public GtpEngineProfile? CgosDialogEntryEngine =>
        PlayerSelectionPurpose == PlayerSelectionPurpose.Cgos && PlayerDialogSelectionIndex >= 0 &&
        PlayerDialogSelectionIndex < _playerProfiles.Count && _playerProfiles[PlayerDialogSelectionIndex].Kind == EntryProfileKind.Computer &&
        FindGtpEngineIndex(_playerProfiles[PlayerDialogSelectionIndex].EngineProfileId) is var index && index >= 0
            ? _gtpEngineProfiles[index] : null;

    public IReadOnlyList<int> PlayerSelectionOrder => PlayerSelectionPurpose == PlayerSelectionPurpose.Cgos
        ? Enumerable.Range(0, _playerProfiles.Count).OrderBy(index => _playerProfiles[index].Kind == EntryProfileKind.Human
            ? (PlayerSelectionTargetStone == GoStone.Black ? 0 : 4)
            : CgosEngineChoice(_playerProfiles[index].EngineProfileId).Priority).ToArray()
        : Enumerable.Range(0, _playerProfiles.Count).ToArray();

    public string CgosEntryProtocolStatus(int index) => CgosEngineChoice(_playerProfiles[index].EngineProfileId).Status;

    private (int Priority, string Status) CgosEngineChoice(string id) =>
        _cgosEngineChoices.GetValueOrDefault(id, (3, "実行ファイルが見つかりません"));

    public void RefreshCgosEngineChoices()
    {
        _cgosEngineChoices.Clear();
        foreach (var engine in _gtpEngineProfiles)
        {
            var fingerprint = engine.GetLaunchConfiguration().GetFingerprint();
            var confirmed = engine.VerifiedEngineProtocols?.GetValueOrDefault(CgosEngineProtocol.Id) == fingerprint ||
                EngineProtocolConfirmations.Contains(CgosEngineProtocol.Id, fingerprint);
            _cgosEngineChoices[engine.Id] = (_cgosEngineProtocols.Priority(fingerprint, confirmed),
                _cgosEngineProtocols.Describe(fingerprint, confirmed));
        }
        if (IsPlayerSelectionDialogOpen && PlayerSelectionPurpose == PlayerSelectionPurpose.Cgos)
            PlayerSelectionPageIndex = Math.Max(0, Array.IndexOf(PlayerSelectionOrder.ToArray(), PlayerDialogSelectionIndex)) / PlayerSelectionPageSize;
        if (IsGtpEngineSelectionDialogOpen && IsGtpEngineSelectionForCgos)
            GtpEngineSelectionPageIndex = Math.Max(0, Array.IndexOf(CgosEngineSelectionOrder, GtpEngineDialogSelectionIndex)) / GtpEngineSelectionPageSize;
    }

    public void RecordCgosEngineProtocol(string fingerprint, EngineProtocolCheckResult result)
    {
        _cgosEngineProtocols.Record(fingerprint, result);
        RefreshCgosEngineChoices();
    }

    private int[] CgosEngineSelectionOrder => Enumerable.Range(0, _gtpEngineProfiles.Count)
        .OrderBy(index => CgosEngineChoice(_gtpEngineProfiles[index].Id).Priority).ToArray();
}
