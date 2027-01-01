using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Grpc.Core;

using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Features.Moderation.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed partial class ReportsGrpcServiceTests
{
    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task SubmitReport_DatabaseFailure_PreservesExpectedStatusCodeAsync(
        bool concurrency, StatusCode expectedStatus)
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(reports, new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat }, call));

        Assert.AreEqual(expectedStatus, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SubmitReport_DatabaseFailure_PreservesExpectedLevelAsync(
        bool concurrency)
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(reports, new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat }, call));

        Assert.AreEqual(concurrency ? LogLevel.Warning : LogLevel.Error,
            logs.Entries.Single().Level);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SubmitReport_DatabaseFailure_RejectsMessageContainingPRIVATEAsync(
        bool concurrency)
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(reports, new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat }, call));

        Assert.IsFalse(logs.Entries.Single().Message.Contains("PRIVATE_",
            StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SubmitReport_DatabaseFailure_LeavesExceptionUnsetAsync(
        bool concurrency)
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(reports, new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat }, call));

        Assert.IsNull(logs.Entries.Single().Exception);
    }

    [TestMethod]
    public async Task SubmitReport_DatabaseFailure_ReturnsServerUnavailableFailureCodeAsync()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(reports, new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat }, call));

        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task SubmitReport_DatabaseFailure_ReturnsOperationFailureMessageDetailAsync()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(reports, new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat }, call));

        Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage,
            failure?.Status.Detail);
    }

    [TestMethod]
    public async Task SubmitReport_TooLongDescription_ReturnsDescriptionTooLongResultResultAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);

        Assert.AreEqual(ReportResult.DescriptionTooLong, result.Result);
    }

    [TestMethod]
    public async Task SubmitReport_TooLongDescription_ReturnsInformationLevelAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        LogLevel level = logs.Entries.Single().Level;

        Assert.AreEqual(LogLevel.Information, level);
    }

    [TestMethod]
    public async Task SubmitReport_TooLongDescription_LeavesExceptionUnsetAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        Exception? exception = logs.Entries.Single().Exception;

        Assert.IsNull(exception);
    }

    [TestMethod]
    public async Task
    SubmitReport_TooLongDescription_ConfirmsMessageContainingDescriptionTooLongAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        string message = logs.Entries.Single().Message;

        Assert.IsTrue(message.Contains("DescriptionTooLong", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task
    SubmitReport_TooLongDescription_ConfirmsMessageContainingDescriptionLengthAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        string message = logs.Entries.Single().Message;

        Assert.IsTrue(message.Contains("DescriptionLength: " + description.Length,
            StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SubmitReport_TooLongDescription_ConfirmsMessageContainingExpectedTextAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        string message = logs.Entries.Single().Message;

        Assert.IsTrue(message.Contains(
            "MaximumDescriptionLength: " + DescriptionRules.MaximumLength, StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SubmitReport_TooLongDescription_RejectsMessageContainingDescriptionAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        string message = logs.Entries.Single().Message;

        Assert.IsFalse(message.Contains(description, StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task
    SubmitReport_TooLongDescription_RejectsMessageContainingPrivateCredentialAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        string message = logs.Entries.Single().Message;

        Assert.IsFalse(message.Contains("private-credential", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SubmitReport_TooLongDescription_RejectsMessageContainingBearerAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        string message = logs.Entries.Single().Message;

        Assert.IsFalse(message.Contains("Bearer", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SubmitReport_TooLongDescription_RejectsMessageContainingHostAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        string message = logs.Entries.Single().Message;

        Assert.IsFalse(message.Contains("Host", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SubmitReport_TooLongDescription_RejectsMessageContainingUserIdAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description =
            "private-report-content" + new string('x', DescriptionRules.MaximumLength);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = ReportCategory
                .Inactivity, Description = description }, call);
        string message = logs.Entries.Single().Message;

        Assert.IsFalse(message.Contains("UserId", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SubmitReport_TechnicalFailure_ReturnsInternalStatusCodeAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory
                    .Chat, Description = "private-report-content" }, call);
        }

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(SubmitAsync);

        Assert.AreEqual(StatusCode.Internal, failure?.StatusCode);
    }

    [TestMethod]
    public async Task SubmitReport_TechnicalFailure_ReturnsErrorLevelAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory
                    .Chat, Description = "private-report-content" }, call);
        }

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(SubmitAsync);
        LogLevel level = logs.Entries.Single().Level;

        Assert.AreEqual(LogLevel.Error, level);
    }

    [TestMethod]
    public async Task SubmitReport_TechnicalFailure_LeavesExceptionUnsetAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory
                    .Chat, Description = "private-report-content" }, call);
        }

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(SubmitAsync);
        Exception? exception = logs.Entries.Single().Exception;

        Assert.IsNull(exception);
    }

    [TestMethod]
    public async Task
    SubmitReport_TechnicalFailure_ConfirmsMessageContainingInvalidOperationExceptionAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory
                    .Chat, Description = "private-report-content" }, call);
        }

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(SubmitAsync);
        string message = logs.Entries.Single().Message;

        Assert.IsTrue(message.Contains("InvalidOperationException", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SubmitReport_TechnicalFailure_RejectsMessageContainingPrivateAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory
                    .Chat, Description = "private-report-content" }, call);
        }

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(SubmitAsync);
        string message = logs.Entries.Single().Message;

        Assert.IsFalse(message.Contains("private-", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task SubmitReport_TechnicalFailure_RejectsDetailContainingPrivateAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory
                    .Chat, Description = "private-report-content" }, call);
        }

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(SubmitAsync);

        Assert.IsFalse(failure?.Status.Detail.Contains("private-", StringComparison.Ordinal));
    }

    private static AtariGoDbContext CreateContextWithoutProvider()
    {
        return new AtariGoDbContext(new DbContextOptionsBuilder<AtariGoDbContext>().Options);
    }
}
