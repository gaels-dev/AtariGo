using System.Globalization;

using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    private const string TurnTimeoutLimitReason = "TurnTimeoutLimit";
    private const string TimeoutCompletedStatus = "Completed";

    [TestMethod]
    [DataRow("en-US", true, "The game ended because a player let three turns expire "
        + "without placing a stone.")]
    [DataRow("en-US", false, "The game ended because a player let three turns expire "
        + "without placing a stone.")]
    [DataRow("es-MX", true, "La partida terminó porque un jugador dejó vencer tres de sus turnos "
        + "sin colocar una ficha.")]
    [DataRow("es-MX", false, "La partida terminó porque un jugador dejó vencer tres de sus turnos "
        + "sin colocar una ficha.")]
    [DataRow("de-DE", true, "Die Partie endete, weil ein Spieler drei seiner Züge ohne Setzen "
        + "eines Steins verstreichen ließ.")]
    [DataRow("de-DE", false, "Die Partie endete, weil ein Spieler drei seiner Züge ohne Setzen "
        + "eines Steins verstreichen ließ.")]
    public void ApplySnapshot_TurnTimeoutLimit_ShowsLocalizedResult(
        string culture, bool won, string reason)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            INavigationService navigation = CreateNavigation();
            var session = new StubChatSession();
            using GameBoardViewModel model = CreateBoardModel(navigation, session, true);
            GameSessionSnapshot finished = Snapshot(NextVersion);
            finished.Status = TimeoutCompletedStatus;
            finished.EndReason = TurnTimeoutLimitReason;
            finished.Winner = won ? GameStoneState.Black : GameStoneState.White;
            string outcomeKey = won ? "GameBoard_Result_Won" : "GameBoard_Result_Lost";
            string expected = Resources.ResourceManager.GetString(outcomeKey,
                CultureInfo.CurrentUICulture) + " " + reason;

            PublishChatEvent(session, new GameSessionServerEvent { Snapshot = finished });
            var notice = (GameOverDialogViewModel)
                ((RecordingNavigationProxy)navigation).OpenedDialog!;

            Assert.AreEqual(expected, notice.Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
