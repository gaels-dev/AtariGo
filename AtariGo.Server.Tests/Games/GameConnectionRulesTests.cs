using AtariGo.GameLogic.Models;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Transitions;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Unit")]
public sealed class GameConnectionRulesTests
{
    private static readonly DateTime start = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    [DataRow("MatchesPausedPausedTurnRemainingMilliseconds")]
    [DataRow("MatchesPausedBlackReconnectDeadlineUtc")]
    [DataRow("MatchesRestoredDeadlineUtc")]
    [DataRow("MatchesRestoredBlackGraceRemainingMilliseconds")]
    public void Reconnect_BeforeGraceExpires_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        GameRuntimeState playing = CreatePlaying();
        DateTime disconnectedAt = start.AddSeconds(18);
        GameRuntimeState paused = GameConnectionRules.Disconnect(
            playing,
            StoneColor.Black,
            disconnectedAt);
        DateTime returnedAt = disconnectedAt.AddSeconds(5);
        GameRuntimeState restored = GameConnectionRules.Reconnect(
            paused,
            StoneColor.Black,
            returnedAt);
        observations["MatchesPausedPausedTurnRemainingMilliseconds"] = (
            (object? )(long? )(12000),
            (object? )(paused.PausedTurnRemainingMilliseconds));
        observations["MatchesPausedBlackReconnectDeadlineUtc"] = (
            (object? )(global::System.DateTime? )(disconnectedAt.AddSeconds(30)),
            (object? )(paused.BlackReconnectDeadlineUtc));
        observations["MatchesRestoredDeadlineUtc"] = (
            (object? )(returnedAt.AddSeconds(12)),
            (object? )(restored.DeadlineUtc));
        observations["MatchesRestoredBlackGraceRemainingMilliseconds"] = (
            (object? )(long)(30000),
            (object? )(restored.BlackGraceRemainingMilliseconds));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void Reconnect_BeforeGraceExpires_OmitsRestoredPausedTurnRemainingMilliseconds()
    {
        GameRuntimeState playing = CreatePlaying();
        DateTime disconnectedAt = start.AddSeconds(18);
        GameRuntimeState paused = GameConnectionRules.Disconnect(
            playing,
            StoneColor.Black,
            disconnectedAt);
        DateTime returnedAt = disconnectedAt.AddSeconds(5);
        GameRuntimeState restored = GameConnectionRules.Reconnect(
            paused,
            StoneColor.Black,
            returnedAt);
        _ = disconnectedAt.AddSeconds(30);
        Assert.IsNull(restored.PausedTurnRemainingMilliseconds);
        _ = returnedAt.AddSeconds(12);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Reconnect_OpponentStillDisconnected_OmitsRestoredBlackReconnectDeadlineUtc(
        bool confirmationPending)
    {
        const long PendingVersion = 1;
        GameRuntimeState playing = CreatePlaying()with
        {
            PendingTurnVersion = confirmationPending ? PendingVersion : null
        };
        GameRuntimeState whiteLeft = GameConnectionRules.Disconnect(
            playing,
            StoneColor.White,
            start);
        GameRuntimeState bothLeft = GameConnectionRules.Disconnect(
            whiteLeft,
            StoneColor.Black,
            start.AddSeconds(5));
        DateTime returnedAt = start.AddSeconds(28);
        DateTime? expectedConfirmation = confirmationPending ? returnedAt.AddSeconds(
            GameRuntimeState.TurnConfirmationSeconds) : null;
        GameRuntimeState restored = GameConnectionRules.Reconnect(
            bothLeft,
            StoneColor.Black,
            returnedAt);
        Assert.IsNull(restored.BlackReconnectDeadlineUtc);
    }


    [TestMethod]
    [DataRow(false, "MatchesRestoredWhiteReconnectDeadlineUtc")]
    [DataRow(true, "MatchesRestoredWhiteReconnectDeadlineUtc")]
    [DataRow(false, "MatchesRestoredDeadlineUtc")]
    [DataRow(true, "MatchesRestoredDeadlineUtc")]
    [DataRow(false, "MatchesRestoredPausedTurnRemainingMilliseconds")]
    [DataRow(true, "MatchesRestoredPausedTurnRemainingMilliseconds")]
    [DataRow(false, "MatchesRestoredPendingTurnVersion")]
    [DataRow(true, "MatchesRestoredPendingTurnVersion")]
    [DataRow(false, "MatchesRestoredTurnConfirmationDeadlineUtc")]
    [DataRow(true, "MatchesRestoredTurnConfirmationDeadlineUtc")]
    public void Reconnect_OpponentStillDisconnected_MatchesExpectedValues(
        bool confirmationPending,
        string observationName)
    {
        const long PendingVersion = 1;
        GameRuntimeState playing = CreatePlaying()with
        {
            PendingTurnVersion = confirmationPending ? PendingVersion : null
        };
        GameRuntimeState whiteLeft = GameConnectionRules.Disconnect(
            playing,
            StoneColor.White,
            start);
        GameRuntimeState bothLeft = GameConnectionRules.Disconnect(
            whiteLeft,
            StoneColor.Black,
            start.AddSeconds(5));
        DateTime returnedAt = start.AddSeconds(28);
        DateTime? expectedConfirmation = confirmationPending ? returnedAt.AddSeconds(
            GameRuntimeState.TurnConfirmationSeconds) : null;
        GameRuntimeState restored = GameConnectionRules.Reconnect(
            bothLeft,
            StoneColor.Black,
            returnedAt);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesRestoredWhiteReconnectDeadlineUtc" => (
                (object? )(whiteLeft.WhiteReconnectDeadlineUtc),
                (object? )(restored.WhiteReconnectDeadlineUtc)),
            "MatchesRestoredDeadlineUtc" => (
                (object? )(whiteLeft.WhiteReconnectDeadlineUtc),
                (object? )(global::System.DateTime? )(restored.DeadlineUtc)),
            "MatchesRestoredPausedTurnRemainingMilliseconds" => (
                (object? )(bothLeft.PausedTurnRemainingMilliseconds),
                (object? )(restored.PausedTurnRemainingMilliseconds)),
            "MatchesRestoredPendingTurnVersion" => (
                (object? )(playing.PendingTurnVersion),
                (object? )(restored.PendingTurnVersion)),
            "MatchesRestoredTurnConfirmationDeadlineUtc" => (
                (object? )(expectedConfirmation),
                (object? )(restored.TurnConfirmationDeadlineUtc)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesEndedStatus")]
    [DataRow("MatchesEndedBoardWinner")]
    [DataRow("MatchesEndedEndReason")]
    public void Resolve_OnePlayerGraceExpires_MatchesExpectedValues(string observationName)
    {
        GameRuntimeState paused = GameConnectionRules.Disconnect(
            CreatePlaying(),
            StoneColor.Black,
            start);
        GameRuntimeState ended = GameConnectionRules.Resolve(
            paused,
            start.AddSeconds(30),
            new GameConnectionPresence(false, true));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesEndedStatus" => (
                (object? )(GameRuntimeState.Completed),
                (object? )(ended.Status)),
            "MatchesEndedBoardWinner" => (
                (object? )(StoneColor.White),
                (object? )(ended.Board.Winner)),
            "MatchesEndedEndReason" => (
                (object? )("DisconnectionTimeout"),
                (object? )(ended.EndReason)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesBlackExpiredStatus")]
    [DataRow("MatchesBlackExpiredBlackGraceRemainingMilliseconds")]
    [DataRow("MatchesBothExpiredStatus")]
    [DataRow("MatchesBothExpiredEndReason")]
    [DataRow("MatchesBothExpiredBoardWinner")]
    public void Resolve_BothGracePeriodsExpire_MatchesExpectedValues(string observationName)
    {
        GameRuntimeState blackLeft = GameConnectionRules.Disconnect(
            CreatePlaying(),
            StoneColor.Black,
            start);
        GameRuntimeState bothLeft = GameConnectionRules.Disconnect(
            blackLeft,
            StoneColor.White,
            start.AddSeconds(5));
        GameRuntimeState blackExpired = GameConnectionRules.Resolve(
            bothLeft,
            start.AddSeconds(30),
            new GameConnectionPresence(false, false));
        GameRuntimeState bothExpired = GameConnectionRules.Resolve(
            blackExpired,
            start.AddSeconds(35),
            new GameConnectionPresence(false, false));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesBlackExpiredStatus" => (
                (object? )(GameRuntimeState.Playing),
                (object? )(blackExpired.Status)),
            "MatchesBlackExpiredBlackGraceRemainingMilliseconds" => (
                (object? )(long)(0),
                (object? )(blackExpired.BlackGraceRemainingMilliseconds)),
            "MatchesBothExpiredStatus" => (
                (object? )(GameRuntimeState.Cancelled),
                (object? )(bothExpired.Status)),
            "MatchesBothExpiredEndReason" => (
                (object? )("BothDisconnected"),
                (object? )(bothExpired.EndReason)),
            "MatchesBothExpiredBoardWinner" => (
                (object? )(StoneColor.Empty),
                (object? )(bothExpired.Board.Winner)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesReturnedBlackGraceRemainingMilliseconds")]
    [DataRow("MatchesSecondBlackReconnectDeadlineUtc")]
    public void Disconnect_AfterReconnect_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        GameRuntimeState first = GameConnectionRules.Disconnect(
            CreatePlaying(),
            StoneColor.Black,
            start);
        GameRuntimeState returned = GameConnectionRules.Reconnect(
            first,
            StoneColor.Black,
            start.AddSeconds(20));
        GameRuntimeState second = GameConnectionRules.Disconnect(
            returned,
            StoneColor.Black,
            start.AddSeconds(22));
        observations["MatchesReturnedBlackGraceRemainingMilliseconds"] = (
            (object? )(long)(30000),
            (object? )(returned.BlackGraceRemainingMilliseconds));
        observations["MatchesSecondBlackReconnectDeadlineUtc"] = (
            (object? )(global::System.DateTime? )(start.AddSeconds(52)),
            (object? )(second.BlackReconnectDeadlineUtc));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static GameRuntimeState CreatePlaying()
    {
        return new GameRuntimeState
        {
            Status = GameRuntimeState.Playing,
            DeadlineUtc = start.AddSeconds(30)
        };
    }
}