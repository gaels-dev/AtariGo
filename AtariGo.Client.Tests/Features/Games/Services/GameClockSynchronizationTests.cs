using AtariGo.Client.Features.Games.Services;

namespace AtariGo.Client.Tests.Features.Games.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GameClockSynchronizationTests
{
    private const long MissingServerTimeMs = 0;
    private const long InitialServerTimeMs = 100000;
    private const long DelayedServerTimeMs = 101000;
    private const long FirstDeadlineMs = 130000;
    private const long SecondDeadlineMs = 160000;
    private const long ReconnectServerTimeMs = 200000;
    private const long ReconnectDeadlineMs = 230000;
    private const int HandshakeLatencyMs = 100;
    private const int ReconnectLatencyMs = 200;
    private const int ShortElapsedSeconds = 5;
    private const int ElapsedSeconds = 10;
    private const int ExpiredElapsedSeconds = 31;
    private const int LateTurnElapsedSeconds = 40;
    private const int BackwardClockShiftDays = -2;
    private const double ZeroRemainingMs = 0d;
    private const double ExpectedTwentySecondsMs = 20000d;
    private const double ExpectedTwentyFiveSecondsMs = 25000d;
    private const double ExpectedReconnectRemainingMs = 29900d;
    private const double ExpectedHandshakeRemainingMs = 29950d;

    [TestMethod]
    public void ObserveServerTime_FirstSnapshot_MarksClockAsSynchronized()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        time.Advance(TimeSpan.FromMilliseconds(HandshakeLatencyMs));

        clock.ObserveServerTime(InitialServerTimeMs);

        Assert.IsTrue(clock.IsSynchronized);
    }

    [TestMethod]
    public void ObserveServerTime_FirstSnapshot_EstimatesTransitFromHandshake()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        time.Advance(TimeSpan.FromMilliseconds(HandshakeLatencyMs));

        clock.ObserveServerTime(InitialServerTimeMs);
        double remaining = clock.GetRemainingMilliseconds(FirstDeadlineMs);

        Assert.AreEqual(ExpectedHandshakeRemainingMs, remaining);
    }

    [TestMethod]
    public void ObserveServerTime_DelayedSnapshot_DoesNotRestoreElapsedSeconds()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        clock.ObserveServerTime(InitialServerTimeMs);
        time.Advance(TimeSpan.FromSeconds(ElapsedSeconds));

        clock.ObserveServerTime(DelayedServerTimeMs);
        double remaining = clock.GetRemainingMilliseconds(FirstDeadlineMs);

        Assert.AreEqual(ExpectedTwentySecondsMs, remaining);
    }

    [TestMethod]
    public void GetRemainingMilliseconds_NewTurnDeliveredLate_UsesDeadlineInsteadOfFullInterval()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        clock.ObserveServerTime(InitialServerTimeMs);
        time.Advance(TimeSpan.FromSeconds(LateTurnElapsedSeconds));

        clock.ObserveServerTime(FirstDeadlineMs);
        double remaining = clock.GetRemainingMilliseconds(SecondDeadlineMs);

        Assert.AreEqual(ExpectedTwentySecondsMs, remaining);
    }

    [TestMethod]
    public void GetRemainingMilliseconds_SystemClockChanges_UsesOnlyMonotonicElapsedTime()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        clock.ObserveServerTime(InitialServerTimeMs);
        time.Advance(TimeSpan.FromSeconds(ShortElapsedSeconds));

        time.UtcNow = time.UtcNow.AddDays(BackwardClockShiftDays);
        double remaining = clock.GetRemainingMilliseconds(FirstDeadlineMs);

        Assert.AreEqual(ExpectedTwentyFiveSecondsMs, remaining);
    }

    [TestMethod]
    public void GetRemainingMilliseconds_ExpiredDeadline_ReturnsZero()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        clock.ObserveServerTime(InitialServerTimeMs);

        time.Advance(TimeSpan.FromSeconds(ExpiredElapsedSeconds));
        double remaining = clock.GetRemainingMilliseconds(FirstDeadlineMs);

        Assert.AreEqual(ZeroRemainingMs, remaining);
    }

    [TestMethod]
    public void BeginConnection_Reconnects_ClearsSynchronizedStateBeforeSnapshot()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        clock.ObserveServerTime(InitialServerTimeMs);
        time.Advance(TimeSpan.FromSeconds(ElapsedSeconds));

        clock.BeginConnection();

        Assert.IsFalse(clock.IsSynchronized);
    }

    [TestMethod]
    public void BeginConnection_Reconnects_SynchronizesAfterNewSnapshot()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        clock.ObserveServerTime(InitialServerTimeMs);
        time.Advance(TimeSpan.FromSeconds(ElapsedSeconds));

        clock.BeginConnection();
        time.Advance(TimeSpan.FromMilliseconds(ReconnectLatencyMs));
        clock.ObserveServerTime(ReconnectServerTimeMs);

        Assert.IsTrue(clock.IsSynchronized);
    }

    [TestMethod]
    public void BeginConnection_Reconnects_RecalibratesFromNewHandshake()
    {
        (GameClockTimeProvider time, GameClockSynchronization clock) = CreateStartedClock();
        clock.ObserveServerTime(InitialServerTimeMs);
        time.Advance(TimeSpan.FromSeconds(ElapsedSeconds));

        clock.BeginConnection();
        time.Advance(TimeSpan.FromMilliseconds(ReconnectLatencyMs));
        clock.ObserveServerTime(ReconnectServerTimeMs);
        double remaining = clock.GetRemainingMilliseconds(ReconnectDeadlineMs);

        Assert.AreEqual(ExpectedReconnectRemainingMs, remaining);
    }

    [TestMethod]
    public void ObserveServerTime_MissingTimestamp_DoesNotStartSynchronization()
    {
        (_, GameClockSynchronization clock) = CreateStartedClock();

        clock.ObserveServerTime(MissingServerTimeMs);

        Assert.IsFalse(clock.IsSynchronized);
    }

    private static (GameClockTimeProvider Time, GameClockSynchronization Clock)
        CreateStartedClock()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        return (time, clock);
    }
}