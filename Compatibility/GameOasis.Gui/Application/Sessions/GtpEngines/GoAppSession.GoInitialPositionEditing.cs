namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.Engines;
using KifuwarabeGo2026.Reference.PlayerEngine.Go.GtpExtensions.InitialPosition;
using KifuwarabeGo2026.GameOasis.Gui.Domain;
using System;
using System.IO;

/// <summary>GTP エンジン編集パネルの開始・終了を管理します。</summary>
public sealed partial class GoAppSession
{

    public void CycleGtpEngineInitialPositionProfile()
    {
        string[] ids = [BuiltInGtpProfiles.AutoId, GenericGtpProfile.Instance.Id, BuiltInGtpProfiles.KifuwarabeId, BuiltInGtpProfiles.KataGoId, BuiltInGtpProfiles.LeelaZeroId, BuiltInGtpProfiles.GnuGoId];
        var current = Array.FindIndex(ids, id => id.Equals(GtpEngineEditDraft.InitialPositionProfileId, StringComparison.OrdinalIgnoreCase));
        GtpEngineEditDraft.InitialPositionProfileId = ids[(current + 1 + ids.Length) % ids.Length];
        GtpEngineEditSaveMessage = "UNSAVED";
        IsGtpEngineEditDirty = true;
    }

    public void CycleGtpEngineInitialPositionPreferredMethod()
    {
        InitialPositionMethod?[] methods = [null, InitialPositionMethod.FixedHandicap, InitialPositionMethod.SetFreeHandicap, InitialPositionMethod.LoadSgf, InitialPositionMethod.KifuwarabeAtomicSetup, InitialPositionMethod.SequentialPlay];
        var current = Array.FindIndex(methods, method => method == GtpEngineEditDraft.InitialPositionManualPreferredMethod);
        GtpEngineEditDraft.InitialPositionManualPreferredMethod = methods[(current + 1 + methods.Length) % methods.Length];
        GtpEngineEditSaveMessage = "UNSAVED";
        IsGtpEngineEditDirty = true;
    }

}
