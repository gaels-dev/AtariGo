using AtariGo.Client.Services.Games;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GameClockSynchronizationTests
{
    [TestMethod]
    public void ObserveServerTime_FirstSnapshot_AcceptsClockIsSynchronized()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        time.Advance(TimeSpan.FromMilliseconds(100));
        clock.ObserveServerTime(100000);
        double remaining = clock.GetRemainingMilliseconds(130000);
        Assert.IsTrue(clock.IsSynchronized);
    }


    [TestMethod]
    public void ObserveServerTime_FirstSnapshot_MatchesRemaining()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        time.Advance(TimeSpan.FromMilliseconds(100));
        clock.ObserveServerTime(100000);
        double remaining = clock.GetRemainingMilliseconds(130000);
        Assert.AreEqual(29950d, remaining);
    }


    [TestMethod]
    public void ObserveServerTime_DelayedSnapshot_DoesNotRestoreElapsedSeconds()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        clock.ObserveServerTime(100000);
        time.Advance(TimeSpan.FromSeconds(10));
        clock.ObserveServerTime(101000);
        double remaining = clock.GetRemainingMilliseconds(130000);
        Assert.AreEqual(20000d, remaining);
    }


    [TestMethod]
    public void GetRemainingMilliseconds_NewTurnDeliveredLate_UsesDeadlineInsteadOfFullInterval()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        clock.ObserveServerTime(100000);
        time.Advance(TimeSpan.FromSeconds(40));
        clock.ObserveServerTime(130000);
        double remaining = clock.GetRemainingMilliseconds(160000);
        Assert.AreEqual(20000d, remaining);
    }


    [TestMethod]
    public void GetRemainingMilliseconds_SystemClockChanges_UsesOnlyMonotonicElapsedTime()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        clock.ObserveServerTime(100000);
        time.Advance(TimeSpan.FromSeconds(5));
        time.UtcNow = time.UtcNow.AddDays(-2);
        double remaining = clock.GetRemainingMilliseconds(130000);
        Assert.AreEqual(25000d, remaining);
    }


    [TestMethod]
    public void GetRemainingMilliseconds_ExpiredDeadline_ReturnsZero()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        clock.ObserveServerTime(100000);
        time.Advance(TimeSpan.FromSeconds(31));
        double remaining = clock.GetRemainingMilliseconds(130000);
        Assert.AreEqual(0d, remaining);
    }


    [TestMethod]
    public void BeginConnection_Reconnects_RejectsSynchronizedBeforeSnapshot()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        clock.ObserveServerTime(100000);
        time.Advance(TimeSpan.FromSeconds(10));
        clock.BeginConnection();
        bool synchronizedBeforeSnapshot = clock.IsSynchronized;
        time.Advance(TimeSpan.FromMilliseconds(200));
        clock.ObserveServerTime(200000);
        double remaining = clock.GetRemainingMilliseconds(230000);
        Assert.IsFalse(synchronizedBeforeSnapshot);
    }


    [TestMethod]
    public void BeginConnection_Reconnects_AcceptsClockIsSynchronized()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        clock.ObserveServerTime(100000);
        time.Advance(TimeSpan.FromSeconds(10));
        clock.BeginConnection();
        bool synchronizedBeforeSnapshot = clock.IsSynchronized;
        time.Advance(TimeSpan.FromMilliseconds(200));
        clock.ObserveServerTime(200000);
        double remaining = clock.GetRemainingMilliseconds(230000);
        Assert.IsTrue(clock.IsSynchronized);
    }


    [TestMethod]
    public void BeginConnection_Reconnects_MatchesRemaining()
    {
        GameClockTimeProvider time = new GameClockTimeProvider();
        GameClockSynchronization clock = new GameClockSynchronization(time);
        clock.BeginConnection();
        clock.ObserveServerTime(100000);
        time.Advance(TimeSpan.FromSeconds(10));
        clock.BeginConnection();
        bool synchronizedBeforeSnapshot = clock.IsSynchronized;
        time.Advance(TimeSpan.FromMilliseconds(200));
        clock.ObserveServerTime(200000);
        double remaining = clock.GetRemainingMilliseconds(230000);
        Assert.AreEqual(29900d, remaining);
    }


    [TestMethod]
    public void ObserveServerTime_MissingTimestamp_DoesNotStartSynchronization()
    {
        GameClockSynchronization clock = new GameClockSynchronization(new GameClockTimeProvider());
        clock.BeginConnection();
        clock.ObserveServerTime(0);
        Assert.IsFalse(clock.IsSynchronized);
    }
}