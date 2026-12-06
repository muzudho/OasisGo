namespace OasisGo.Connectors.Cgos.Gui;

using Microsoft.Xna.Framework;
using StationeryUI.MonoGame;
using StationeryUI.MonoGame.Controls.Button;

public interface ICgosLoginPage
{
    Button LobbyButton { get; }
    Button BackButton { get; }
    Button AdminConnectButton { get; }
    Button AdminWhoButton { get; }
    Button AdminWhitePlayerButton { get; }
    Button AdminBlackPlayerButton { get; }
    Button AdminMatchButton { get; }
    Button AdminSwapButton { get; }
    Button AdminTailButton { get; }
    Button AdminCodeButton { get; }
    Button BlackConnectButton { get; }
    Button BlackResignButton { get; }
    Button BlackTailButton { get; }
    Button BlackCodeButton { get; }
    Button WhiteConnectButton { get; }
    Button WhiteResignButton { get; }
    Button PracticeResignCancelButton { get; }
    Button PracticeResignConfirmButton { get; }
    Button WhiteTailButton { get; }
    Button WhiteCodeButton { get; }
    Button BeginButton { get; }
    Button LogCodeButton { get; }
    Button LogNotepadButton { get; }
    Button ErrorLogCodeButton { get; }
    Button ErrorLogNotepadButton { get; }
    Button PlayerDialogCancelButton { get; }
    Button PlayerDialogSelectButton { get; }
    Button PlayerDialogPreviousButton { get; }
    Button PlayerDialogNextButton { get; }
    void UpdateGameInProgressButtons(bool primaryGameInProgress, bool practiceUnexpectedGameInProgress);
}

public interface ICgosSelectConnectionPage
{
    Button CancelButton { get; }
    Button SelectButton { get; }
    Button PreviousButton { get; }
    Button NextButton { get; }
    Button AddButton { get; }
    Button EditButton { get; }
    Button DuplicateButton { get; }
    Button DeleteButton { get; }
    Button OrderButton { get; }
    Button EditDiscardButton { get; }
    Button EditSaveButton { get; }
}

public interface ICgosWatchPage
{
    Button LeaveViewButton { get; }
    Button ExportSgfButton { get; }
    Button ReviewButton { get; }
    Button HumanPassButton { get; }
    Button HumanResignButton { get; }
}

public interface ICgosMatchNotification
{
    Button WatchNowButton { get; }
    Button WatchLaterButton { get; }
    Button DeferredWatchButton { get; }
    bool IsDeferredBannerHit(Point point);
    bool IsBannerHit(Point point);
    void Draw(KfwStationeryDrawingTools drawingContext, Point mousePosition, bool deferred, bool finished,
        int secondsRemaining, float opacity, float buttonOpacity, bool buttonsEnabled, bool showDeferredAction);
}
