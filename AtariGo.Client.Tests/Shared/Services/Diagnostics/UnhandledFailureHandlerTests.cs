using AtariGo.Client.Shared.Services.Diagnostics;

namespace AtariGo.Client.Tests.Shared.Services.Diagnostics;

[TestClass]
[TestCategory("Unit")]
public sealed class UnhandledFailureHandlerTests
{
    [TestMethod]
    public void Handle_ReentrantFailure_ShowsOnlyOneNotice()
    {
        // Arrange
        var handler = new UnhandledFailureHandler();
        int noticeCount = 0;
        void ShowNotice()
        {
            noticeCount++;
            handler.Handle(new InvalidOperationException(), ShowNotice, IgnoreCallback);
        }

        // Act
        handler.Handle(new InvalidOperationException(), ShowNotice, IgnoreCallback);

        // Assert
        Assert.AreEqual(1, noticeCount);
    }

    [TestMethod]
    public void Handle_SubsequentFailure_RequestsShutdownOnlyOnce()
    {
        // Arrange
        var handler = new UnhandledFailureHandler();
        int shutdownCount = 0;
        void Shutdown()
        {
            shutdownCount++;
        }

        // Act
        handler.Handle(new InvalidOperationException(), IgnoreCallback, Shutdown);
        handler.Handle(new InvalidOperationException(), IgnoreCallback, Shutdown);

        // Assert
        Assert.AreEqual(1, shutdownCount);
    }

    [TestMethod]
    public void Handle_NoticeFails_StillRequestsShutdown()
    {
        // Arrange
        var handler = new UnhandledFailureHandler();
        int shutdownCount = 0;
        InvalidOperationException? noticeFailure = null;
        void Shutdown()
        {
            shutdownCount++;
        }

        // Act
        try
        {
            handler.Handle(new InvalidOperationException(), ThrowNoticeFailure, Shutdown);
        }
        catch (InvalidOperationException exception)
        {
            noticeFailure = exception;
        }

        // Assert
        Assert.AreEqual(1, shutdownCount,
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
