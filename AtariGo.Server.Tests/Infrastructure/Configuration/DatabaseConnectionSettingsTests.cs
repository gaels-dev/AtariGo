using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using AtariGo.Server.Tests.Support;
using AtariGo.Contracts;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Features.Authentication.Transport.Credentials;

namespace AtariGo.Server.Tests.Infrastructure.Configuration
{
    [TestClass]
    [TestCategory("Unit")]
    public sealed class DatabaseConnectionSettingsTests
    {
        private const string ConnectionKey = "ConnectionStrings:AtariGoConnection";

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_ConfirmsIsOperationFailure()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;

        Assert.IsTrue(DatabaseConnectionSettings.IsOperationFailure(failure));
        DatabaseConnectionSettings.IsOperationFailure(new InvalidOperationException(
            "PRIVATE_CONNECTION", failure));
        DatabaseConnectionSettings.IsOperationFailure(new DbUpdateConcurrencyException(
            "Expected concurrency conflict"));
        DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());
    }

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_ConfirmsIsOperationFailureAfterRetry()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;
        DatabaseConnectionSettings.IsOperationFailure(failure);

        Assert.IsTrue(DatabaseConnectionSettings.IsOperationFailure(
            new InvalidOperationException("PRIVATE_CONNECTION", failure)));
        DatabaseConnectionSettings.IsOperationFailure(new DbUpdateConcurrencyException(
            "Expected concurrency conflict"));
        DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());
    }

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_RejectsIsOperationFailure()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;
        DatabaseConnectionSettings.IsOperationFailure(failure);
        DatabaseConnectionSettings.IsOperationFailure(new InvalidOperationException(
            "PRIVATE_CONNECTION", failure));

        Assert.IsFalse(DatabaseConnectionSettings.IsOperationFailure(
            new DbUpdateConcurrencyException("Expected concurrency conflict")));
        DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());
    }

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_RejectsIsOperationFailureAfterRetry()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;
        DatabaseConnectionSettings.IsOperationFailure(failure);
        DatabaseConnectionSettings.IsOperationFailure(new InvalidOperationException(
            "PRIVATE_CONNECTION", failure));
        DatabaseConnectionSettings.IsOperationFailure(new DbUpdateConcurrencyException(
            "Expected concurrency conflict"));

        Assert.IsFalse(DatabaseConnectionSettings.IsOperationFailure(
            new OperationCanceledException()));
    }

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_ConfirmsMessageContainingUpdateProfile()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;
        DatabaseConnectionSettings.IsOperationFailure(failure);
        DatabaseConnectionSettings.IsOperationFailure(new InvalidOperationException(
            "PRIVATE_CONNECTION", failure));
        DatabaseConnectionSettings.IsOperationFailure(new DbUpdateConcurrencyException(
            "Expected concurrency conflict"));
        DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());

        Assert.IsTrue(message.Contains("Update profile", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_ConfirmsMessageContainingnameof()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;
        DatabaseConnectionSettings.IsOperationFailure(failure);
        DatabaseConnectionSettings.IsOperationFailure(new InvalidOperationException(
            "PRIVATE_CONNECTION", failure));
        DatabaseConnectionSettings.IsOperationFailure(new DbUpdateConcurrencyException(
            "Expected concurrency conflict"));
        DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());

        Assert.IsTrue(message.Contains(nameof(DbUpdateException), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_RejectsMessageContainingPRIVATE()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;
        DatabaseConnectionSettings.IsOperationFailure(failure);
        DatabaseConnectionSettings.IsOperationFailure(new InvalidOperationException(
            "PRIVATE_CONNECTION", failure));
        DatabaseConnectionSettings.IsOperationFailure(new DbUpdateConcurrencyException(
            "Expected concurrency conflict"));
        DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());

        Assert.IsFalse(message.Contains("PRIVATE_", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_RejectsMessageContainingPrivateTest()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;
        DatabaseConnectionSettings.IsOperationFailure(failure);
        DatabaseConnectionSettings.IsOperationFailure(new InvalidOperationException(
            "PRIVATE_CONNECTION", failure));
        DatabaseConnectionSettings.IsOperationFailure(new DbUpdateConcurrencyException(
            "Expected concurrency conflict"));
        DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());

        Assert.IsFalse(message.Contains("Private test", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportOperationFailure_WrappedWriteFailure_LeavesExceptionUnset()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new CredentialWriteFailureException());
        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger(
            "Runtime"), "Update profile");
        string message = logs.Entries.Single().Message;
        DatabaseConnectionSettings.IsOperationFailure(failure);
        DatabaseConnectionSettings.IsOperationFailure(new InvalidOperationException(
            "PRIVATE_CONNECTION", failure));
        DatabaseConnectionSettings.IsOperationFailure(new DbUpdateConcurrencyException(
            "Expected concurrency conflict"));
        DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());

        Assert.IsNull(logs.Entries.Single().Exception);
    }

    [TestMethod]
    public void ReportStartupFailure_WriteFailure_ReturnsDatabaseUnavailableCode()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
        string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
            factory.CreateLogger("Startup"), "recovering interrupted games");

        Assert.AreEqual(GrpcFailureCodes.DatabaseUnavailable, code);
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();
    }

    [TestMethod]
    public void ReportStartupFailure_WriteFailure_ReturnsErrorEntryLevel()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
        string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
            factory.CreateLogger("Startup"), "recovering interrupted games");
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();

        Assert.AreEqual(LogLevel.Error, entry.Level);
    }

    [TestMethod]
    public void ReportStartupFailure_WriteFailure_ConfirmsEntryMessageContainingExpectedText()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
        string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
            factory.CreateLogger("Startup"), "recovering interrupted games");
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();

        Assert.IsTrue(entry.Message.Contains("recovering interrupted games",
            StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportStartupFailure_WriteFailure_ConfirmsEntryMessageContainingRestartTheServer()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
        string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
            factory.CreateLogger("Startup"), "recovering interrupted games");
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();

        Assert.IsTrue(entry.Message.Contains("restart the server", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportStartupFailure_WriteFailure_ConfirmsEntryMessageContainingnameof()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
        string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
            factory.CreateLogger("Startup"), "recovering interrupted games");
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();

        Assert.IsTrue(entry.Message.Contains(nameof(DbUpdateException), StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportStartupFailure_WriteFailure_RejectsEntryMessageContainingPRIVATE()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
        string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
            factory.CreateLogger("Startup"), "recovering interrupted games");
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();

        Assert.IsFalse(entry.Message.Contains("PRIVATE_", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ReportStartupFailure_WriteFailure_LeavesEntryExceptionUnset()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
            new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
        string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
            factory.CreateLogger("Startup"), "recovering interrupted games");
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();

        Assert.IsNull(entry.Exception);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("...")]
    [DataRow("Server=example;")]
    [DataRow("Database=AtariGo;")]
    public void GetConnectionString_MissingRequiredSettings_RejectsConfiguration(string? value)
    {
        IConfiguration configuration = CreateConfiguration(value);
        Action validate = () => DatabaseConnectionSettings.GetConnectionString(configuration);
        Assert.ThrowsExactly<InvalidOperationException>(validate);
    }

    [TestMethod]
    public void GetConnectionString_InvalidSyntax_ThrowsInvalidOperationException()
    {
        const string privateMarker = "PRIVATE_TEST_MARKER";
        IConfiguration configuration = CreateConfiguration(privateMarker);
        InvalidOperationException exception =
            Assert.ThrowsExactly<InvalidOperationException>(
                () => DatabaseConnectionSettings.GetConnectionString(configuration));
    }

    [TestMethod]
    public void GetConnectionString_InvalidSyntax_IsInstanceOfTypeExceptionInnerException()
    {
        const string privateMarker = "PRIVATE_TEST_MARKER";
        IConfiguration configuration = CreateConfiguration(privateMarker);
        InvalidOperationException? exception =
            TestExceptionCapture.Capture<InvalidOperationException>(
                () => DatabaseConnectionSettings.GetConnectionString(configuration));

        Assert.IsInstanceOfType<ArgumentException>(exception?.InnerException);
    }

    [TestMethod]
    public void GetConnectionString_InvalidSyntax_RejectsMessageContainingPrivateMarker()
    {
        const string privateMarker = "PRIVATE_TEST_MARKER";
        IConfiguration configuration = CreateConfiguration(privateMarker);
        InvalidOperationException? exception =
            TestExceptionCapture.Capture<InvalidOperationException>(
                () => DatabaseConnectionSettings.GetConnectionString(configuration));

        Assert.IsFalse(exception?.Message.Contains(privateMarker, StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("Server=example;Database=AtariGo;Integrated Security=True;")]
    [DataRow("Server=example;Database=AtariGo;User Id=test;Password=fake-test-password;")]
    public void GetConnectionString_ValidSettings_PreservesAuthenticationOptions(string value)
    {
        IConfiguration configuration = CreateConfiguration(value);
        string actual = DatabaseConnectionSettings.GetConnectionString(configuration);
        Assert.AreEqual(value, actual);
    }

    [TestMethod]
    public void Validate_InvalidSettings_RejectsValid()
    {
        IConfiguration configuration = CreateConfiguration("PRIVATE_TEST_MARKER");
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        bool valid = DatabaseConnectionSettings.Validate(configuration,
            factory.CreateLogger("Startup"));

        Assert.IsFalse(valid);
        string message = logs.Entries.Single().Message;
    }

    [TestMethod]
    public void Validate_InvalidSettings_ConfirmsMessageContainingExpectedText()
    {
        IConfiguration configuration = CreateConfiguration("PRIVATE_TEST_MARKER");
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        bool valid = DatabaseConnectionSettings.Validate(configuration,
            factory.CreateLogger("Startup"));
        string message = logs.Entries.Single().Message;

        Assert.IsTrue(message.Contains("invalid database configuration", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Validate_InvalidSettings_RejectsMessageContainingPRIVATETESTMARKER()
    {
        IConfiguration configuration = CreateConfiguration("PRIVATE_TEST_MARKER");
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        bool valid = DatabaseConnectionSettings.Validate(configuration,
            factory.CreateLogger("Startup"));
        string message = logs.Entries.Single().Message;

        Assert.IsFalse(message.Contains("PRIVATE_TEST_MARKER", StringComparison.Ordinal));
    }

        private static IConfiguration CreateConfiguration(string? connectionString)
        {
            var settings = new Dictionary<string, string?>
            {
                [ConnectionKey] = connectionString
            };
            return new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        }
    }
}
