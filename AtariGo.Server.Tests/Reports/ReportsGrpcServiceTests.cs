using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Grpc.Core;
using AtariGo.Contracts;
using AtariGo.Server.Application.Reports;
using AtariGo.Server.Configuration;
using AtariGo.Server.Data;
using AtariGo.Server.Services;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.Rooms;

namespace AtariGo.Server.Tests.Reports;
[TestClass]
[TestCategory("Integration")]
public sealed partial class ReportsGrpcServiceTests
{
    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task SubmitReport_DatabaseFailure_ThrowsAsyncCategoryReportCategoryChatCallAsync(
        bool concurrency,
        StatusCode expectedStatus)
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat },
                call));
        if (!concurrency)
        {
        }
    }


    [TestMethod]
    [DataRow(false, StatusCode.Unavailable, "MatchesFailureStatusCode")]
    [DataRow(true, StatusCode.Aborted, "MatchesFailureStatusCode")]
    [DataRow(false, StatusCode.Unavailable, "MatchesLogsEntriesSingleLevel")]
    [DataRow(true, StatusCode.Aborted, "MatchesLogsEntriesSingleLevel")]
    public async Task SubmitReport_DatabaseFailure_MatchesExpectedValuesAsync(
        bool concurrency,
        StatusCode expectedStatus,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat },
                call));
        observations["MatchesFailureStatusCode"] = (
            (object? )(expectedStatus),
            (object? )(failure.StatusCode));
        observations["MatchesLogsEntriesSingleLevel"] = (
            (object? )(concurrency ? LogLevel.Warning : LogLevel.Error),
            (object? )(logs.Entries.Single().Level));
        if (!concurrency)
        {
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task
        SubmitReport_DatabaseFailure_RejectsMessageContainsPRIVATEStringComparisonAsync(
        bool concurrency,
        StatusCode expectedStatus)
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat },
                call));
        Assert.IsFalse(
            logs.Entries.Single().Message.Contains("PRIVATE_", StringComparison.Ordinal));
        if (!concurrency)
        {
        }
    }


    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task SubmitReport_DatabaseFailure_OmitsLogsEntriesSingleExceptionAsync(
        bool concurrency,
        StatusCode expectedStatus)
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat },
                call));
        Assert.IsNull(logs.Entries.Single().Exception);
        if (!concurrency)
        {
        }
    }


    [TestMethod]
    [DataRow(false, StatusCode.Unavailable, "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow(false, StatusCode.Unavailable, "MatchesFailureStatusDetail")]
    public async Task SubmitReport_DatabaseFailure_MatchesExpectedValues5Async(
        bool concurrency,
        StatusCode expectedStatus,
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesFailureStatusDetail"] = new List<(object? Value0, object? Value1)>()
        };
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var reports = new FailingReportService
        {
            Failure = concurrency ? new DbUpdateConcurrencyException(
                "PRIVATE_REPORT_VALUE") : new DbUpdateException("PRIVATE_REPORT_VALUE")
        };
        var service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            factory.CreateLogger<ReportsGrpcService>());
        var call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.SubmitReport(
                new SubmitReportRequest { GameId = 1, Category = ReportCategory.Chat },
                call));
        if (!concurrency)
        {
            observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"].Add(
                (
                    (object? )(GrpcFailureCodes.ServerUnavailable),
                    (object? )(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey))));
            observations["MatchesFailureStatusDetail"].Add(
                (
                    (object? )(DatabaseConnectionSettings.OperationFailureMessage),
                    (object? )(failure.Status.Detail)));
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow("MatchesResultResult")]
    [DataRow("MatchesResultReportId")]
    [DataRow("MatchesLevel")]
    public async Task SubmitReport_TooLongDescription_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(
            new ReportService(context, TimeProvider.System),
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description = "private-report-content" + new string ('x', 200);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest {
                GameId = 123,
                Category = ReportCategory.Inactivity,
                Description = description },
            call);
        observations["MatchesResultResult"] = (
            (object? )(ReportResult.DescriptionTooLong),
            (object? )(result.Result));
        observations["MatchesResultReportId"] = ((object? )(long)(0), (object? )(result.ReportId));
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        observations["MatchesLevel"] = ((object? )(LogLevel.Information), (object? )(level));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SubmitReport_TooLongDescription_HasCountAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(
            new ReportService(context, TimeProvider.System),
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description = "private-report-content" + new string ('x', 200);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest {
                GameId = 123,
                Category = ReportCategory.Inactivity,
                Description = description },
            call);
        Assert.HasCount(1, logs.Entries);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
    }


    [TestMethod]
    public async Task SubmitReport_TooLongDescription_OmitsExceptionAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(
            new ReportService(context, TimeProvider.System),
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description = "private-report-content" + new string ('x', 200);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest {
                GameId = 123,
                Category = ReportCategory.Inactivity,
                Description = description },
            call);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        Assert.IsNull(exception);
    }


    [TestMethod]
    [DataRow("AcceptsMessageContainsDescriptionTooLongStringComparison")]
    [DataRow("AcceptsDescriptionLengthDescriptionLengthStringComparison")]
    [DataRow("AcceptsMessageContainsMaximumDescriptionLengthStringComparison")]
    public async Task SubmitReport_TooLongDescription_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(
            new ReportService(context, TimeProvider.System),
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description = "private-report-content" + new string ('x', 200);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest {
                GameId = 123,
                Category = ReportCategory.Inactivity,
                Description = description },
            call);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        observations["AcceptsMessageContainsDescriptionTooLongStringComparison"] = message.Contains(
            "DescriptionTooLong",
            StringComparison.Ordinal);
        observations["AcceptsDescriptionLengthDescriptionLengthStringComparison"] = message.Contains(
            "DescriptionLength: " + description.Length,
            StringComparison.Ordinal);
        observations["AcceptsMessageContainsMaximumDescriptionLengthStringComparison"] = message.Contains(
            "MaximumDescriptionLength: 200",
            StringComparison.Ordinal);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsMessageContainsDescriptionStringComparison")]
    [DataRow("RejectsContainsPrivateCredentialStringComparison")]
    [DataRow("RejectsMessageContainsBearerStringComparison")]
    [DataRow("RejectsMessageContainsHostStringComparison")]
    [DataRow("RejectsMessageContainsUserIdStringComparison")]
    public async Task SubmitReport_TooLongDescription_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        ReportsGrpcService service = new ReportsGrpcService(
            new ReportService(context, TimeProvider.System),
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        string description = "private-report-content" + new string ('x', 200);
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest {
                GameId = 123,
                Category = ReportCategory.Inactivity,
                Description = description },
            call);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        observations["RejectsMessageContainsDescriptionStringComparison"] = message.Contains(
            description,
            StringComparison.Ordinal);
        observations["RejectsContainsPrivateCredentialStringComparison"] = message.Contains(
            "private-credential",
            StringComparison.Ordinal);
        observations["RejectsMessageContainsBearerStringComparison"] = message.Contains(
            "Bearer",
            StringComparison.Ordinal);
        observations["RejectsMessageContainsHostStringComparison"] = message.Contains(
            "Host",
            StringComparison.Ordinal);
        observations["RejectsMessageContainsUserIdStringComparison"] = message.Contains(
            "UserId",
            StringComparison.Ordinal);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task SubmitReport_TechnicalFailure_ThrowsAsyncSubmitAsyncAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest {
                    GameId = 1,
                    Category = ReportCategory.Chat,
                    Description = "private-report-content" },
                call);
        }

        RpcException failure = await Assert.ThrowsAsync<RpcException>(SubmitAsync);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
    }


    [TestMethod]
    [DataRow("MatchesFailureStatusCode")]
    [DataRow("MatchesLevel")]
    public async Task SubmitReport_TechnicalFailure_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest {
                    GameId = 1,
                    Category = ReportCategory.Chat,
                    Description = "private-report-content" },
                call);
        }

        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(SubmitAsync);
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.Internal),
            (object? )(failure.StatusCode));
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        observations["MatchesLevel"] = ((object? )(LogLevel.Error), (object? )(level));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SubmitReport_TechnicalFailure_OmitsExceptionAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest {
                    GameId = 1,
                    Category = ReportCategory.Chat,
                    Description = "private-report-content" },
                call);
        }

        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(SubmitAsync);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        Assert.IsNull(exception);
    }


    [TestMethod]
    public async Task
        SubmitReport_TechnicalFailure_AcceptsMessageContainsInvalidOperationExceptionStringComparisonAsync()
    {
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest {
                    GameId = 1,
                    Category = ReportCategory.Chat,
                    Description = "private-report-content" },
                call);
        }

        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(SubmitAsync);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        Assert.IsTrue(message.Contains("InvalidOperationException", StringComparison.Ordinal));
    }


    [TestMethod]
    [DataRow("RejectsMessageContainsPrivateStringComparison")]
    [DataRow("RejectsDetailContainsPrivateStringComparison")]
    public async Task SubmitReport_TechnicalFailure_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = new LoggerFactory();
        loggerFactory.AddProvider(logs);
        FailingReportService reports = new FailingReportService
        {
            Failure = new InvalidOperationException("private-error-content")
        };
        ReportsGrpcService service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<ReportsGrpcService>());
        GameSessionTestCallContext call = new GameSessionTestCallContext("private-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        Task SubmitAsync()
        {
            return service.SubmitReport(
                new SubmitReportRequest {
                    GameId = 1,
                    Category = ReportCategory.Chat,
                    Description = "private-report-content" },
                call);
        }

        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(SubmitAsync);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        observations["RejectsMessageContainsPrivateStringComparison"] = message.Contains(
            "private-",
            StringComparison.Ordinal);
        observations["RejectsDetailContainsPrivateStringComparison"] = failure.Status.Detail.Contains(
            "private-",
            StringComparison.Ordinal);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }
}