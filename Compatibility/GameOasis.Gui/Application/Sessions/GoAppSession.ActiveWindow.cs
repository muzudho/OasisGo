namespace KifuwarabeGo2026.GameOasis.Gui.Application;

using System;
using global::GameOasis.Shared.Gui.ModalWindows;

/// <summary>モーダル画面の前後関係を管理します。</summary>
public sealed partial class GoAppSession
{
    private ModalWindowStack ActiveWindows { get; }

    public ActiveWindowId ActiveWindowId => Enum.TryParse<ActiveWindowId>(ActiveWindows.Current, out var id) ? id : ActiveWindowId.None;

    private void ActivateWindow(ActiveWindowId windowId)
    {
        if (windowId != ActiveWindowId.None) ActiveWindows.Activate(windowId.ToString());
    }

    public void ActivateModalWindow(ActiveWindowId windowId) => ActivateWindow(windowId);

    private void DeactivateWindow(ActiveWindowId windowId) => ActiveWindows.Deactivate(windowId.ToString());

    public void DeactivateModalWindow(ActiveWindowId windowId) => DeactivateWindow(windowId);
}
