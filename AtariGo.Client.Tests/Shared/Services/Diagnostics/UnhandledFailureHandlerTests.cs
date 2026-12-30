using AtariGo.Client.Shared.Services.Diagnostics;

namespace AtariGo.Client.Tests.Shared.Services.Diagnostics;

[TestClass]
[TestCategory("Unit")]
public sealed class UnhandledFailureHandlerTests
{
    [TestMethod]
    public void Handle_ReentrantFailure_ShowsOnlyOneNotice()
    {
        UnhandledFailureHandler handler = new UnhandledFailureHandler();
        int noticeCount = 0;
        void ShowNotice()
        {
            noticeCount++;
            handler.Handle(new InvalidOperationException(), ShowNotice, IgnoreCallback);
        }

        handler.Handle(new InvalidOperationException(), ShowNotice, IgnoreCallback);

        Assert.AreEqual(1, noticeCount);
    }

    [TestMethod]
    public void Handle_SubsequentFailure_RequestsShutdownOnlyOnce()
    {
        UnhandledFailureHandler handler = new UnhandledFailureHandler();
        int shutdownCount = 0;
        void Shutdown()
        {
            shutdownCount++;
        }

        handler.Handle(new InvalidOperationException(), IgnoreCallback, Shutdown);
        handler.Handle(new InvalidOperationException(), IgnoreCallback, Shutdown);

        Assert.AreEqual(1, shutdownCount);
    }

    [TestMethod]
    public void Handle_NoticeFails_StillRequestsShutdown()
    {
        UnhandledFailureHandler handler = new UnhandledFailureHandler();
        int shutdownCount = 0;
        InvalidOperationException? noticeFailure = null;
        void Shutdown()
        {
            shutdownCount++;
        }

        try
        {
            handler.Handle(new InvalidOperationException(), ThrowNoticeFailure, Shutdown);
        }
        catch (InvalidOperationException exception)
        {
            noticeFailure = exception;
        }

        Assert.AreEqual(
            1,
            shutdownCount,
            $"Notice failure: {noticeFailure?.GetType().Name}.");
    }

    private static void IgnoreCallback()
    {
    }

    private static void ThrowNoticeFailure()
    {
        throw new InvalidOperationException("Notice unavailable.");
    }
}