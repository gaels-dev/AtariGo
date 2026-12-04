using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AtariGo.Contracts;
using AtariGo.Server.Configuration;
using AtariGo.Server.Tests.Games;

namespace AtariGo.Server.Tests.Configuration
{
    [TestClass]
    [TestCategory("Unit")]
    public sealed class DatabaseConnectionSettingsTests
    {
        private const string ConnectionKey = "ConnectionStrings:AtariGoConnection";

        [TestMethod]
        [DataRow("AcceptsDatabaseConnectionSettingsIsOperationFailureFailure")]
        [DataRow("AcceptsInvalidOperationExceptionPRIVATECONNECTIONFailure")]
        [DataRow("AcceptsContainsUpdateProfileStringComparison")]
        [DataRow("AcceptsContainsNameofDbUpdateExceptionStringComparison")]
        public void ReportOperationFailure_WrappedWriteFailure_AcceptsExpectedConditions(
            string observationName)
        {
            var observations = new Dictionary<string, bool?>();
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException(
                "PRIVATE_PASSWORD_MARKER",
                new Credentials.CredentialWriteFailureException());
            DatabaseConnectionSettings.ReportOperationFailure(
                failure,
                factory.CreateLogger("Runtime"),
                "Update profile");
            string message = logs.Entries.Single().Message;
            observations["AcceptsDatabaseConnectionSettingsIsOperationFailureFailure"] = DatabaseConnectionSettings.IsOperationFailure(
                failure);
            observations["AcceptsInvalidOperationExceptionPRIVATECONNECTIONFailure"] = DatabaseConnectionSettings.IsOperationFailure(
                new InvalidOperationException("PRIVATE_CONNECTION", failure));
            _ = DatabaseConnectionSettings.IsOperationFailure(
                new DbUpdateConcurrencyException("Expected concurrency conflict"));
            _ = DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());
            observations["AcceptsContainsUpdateProfileStringComparison"] = message.Contains(
                "Update profile",
                StringComparison.Ordinal);
            observations["AcceptsContainsNameofDbUpdateExceptionStringComparison"] = message.Contains(
                nameof(DbUpdateException),
                StringComparison.Ordinal);
            bool? actualObservation = observations[observationName];
            Assert.IsTrue(actualObservation);
        }


        [TestMethod]
        [DataRow("RejectsDbUpdateConcurrencyExceptionExpectedConcurrencyConflict")]
        [DataRow("RejectsDatabaseConnectionSettingsIsOperationFailureNewOperationCa")]
        [DataRow("RejectsMessageContainsPRIVATEStringComparison")]
        [DataRow("RejectsContainsPrivateTestStringComparison")]
        public void ReportOperationFailure_WrappedWriteFailure_RejectsExpectedConditions(
            string observationName)
        {
            var observations = new Dictionary<string, bool?>();
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException(
                "PRIVATE_PASSWORD_MARKER",
                new Credentials.CredentialWriteFailureException());
            DatabaseConnectionSettings.ReportOperationFailure(
                failure,
                factory.CreateLogger("Runtime"),
                "Update profile");
            string message = logs.Entries.Single().Message;
            _ = DatabaseConnectionSettings.IsOperationFailure(failure);
            _ = DatabaseConnectionSettings.IsOperationFailure(
                new InvalidOperationException("PRIVATE_CONNECTION", failure));
            observations["RejectsDbUpdateConcurrencyExceptionExpectedConcurrencyConflict"] = DatabaseConnectionSettings.IsOperationFailure(
                new DbUpdateConcurrencyException("Expected concurrency conflict"));
            observations["RejectsDatabaseConnectionSettingsIsOperationFailureNewOperationCa"] = DatabaseConnectionSettings.IsOperationFailure(
                new OperationCanceledException());
            _ = message.Contains(nameof(DbUpdateException), StringComparison.Ordinal);
            observations["RejectsMessageContainsPRIVATEStringComparison"] = message.Contains(
                "PRIVATE_",
                StringComparison.Ordinal);
            observations["RejectsContainsPrivateTestStringComparison"] = message.Contains(
                "Private test",
                StringComparison.Ordinal);
            bool? actualObservation = observations[observationName];
            Assert.IsFalse(actualObservation);
        }


        [TestMethod]
        public void ReportOperationFailure_WrappedWriteFailure_OmitsLogsEntriesSingleException()
        {
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException(
                "PRIVATE_PASSWORD_MARKER",
                new Credentials.CredentialWriteFailureException());
            DatabaseConnectionSettings.ReportOperationFailure(
                failure,
                factory.CreateLogger("Runtime"),
                "Update profile");
            string message = logs.Entries.Single().Message;
            _ = DatabaseConnectionSettings.IsOperationFailure(failure);
            _ = DatabaseConnectionSettings.IsOperationFailure(
                new InvalidOperationException("PRIVATE_CONNECTION", failure));
            _ = DatabaseConnectionSettings.IsOperationFailure(
                new DbUpdateConcurrencyException("Expected concurrency conflict"));
            _ = DatabaseConnectionSettings.IsOperationFailure(new OperationCanceledException());
            _ = message.Contains(nameof(DbUpdateException), StringComparison.Ordinal);
            Assert.IsNull(logs.Entries.Single().Exception);
        }


        [TestMethod]
        [DataRow("MatchesCode")]
        [DataRow("MatchesEntryLevel")]
        public void ReportStartupFailure_WriteFailure_MatchesExpectedValues(string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException(
                "PRIVATE_PASSWORD_MARKER",
                new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
            string code = DatabaseConnectionSettings.ReportStartupFailure(
                failure,
                factory.CreateLogger("Startup"),
                "recovering interrupted games");
            observations["MatchesCode"] = (
                (object? )(GrpcFailureCodes.DatabaseUnavailable),
                (object? )(code));
            (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();
            observations["MatchesEntryLevel"] = (
                (object? )(LogLevel.Error),
                (object? )(entry.Level));
            _ = entry.Message.Contains(nameof(DbUpdateException), StringComparison.Ordinal);
            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow("AcceptsRecoveringInterruptedGamesStringComparison")]
        [DataRow("AcceptsRestartTheServerStringComparison")]
        [DataRow("AcceptsContainsNameofDbUpdateExceptionStringComparison")]
        public void ReportStartupFailure_WriteFailure_AcceptsExpectedConditions(
            string observationName)
        {
            var observations = new Dictionary<string, bool?>();
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException(
                "PRIVATE_PASSWORD_MARKER",
                new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
            string code = DatabaseConnectionSettings.ReportStartupFailure(
                failure,
                factory.CreateLogger("Startup"),
                "recovering interrupted games");
            (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();
            observations["AcceptsRecoveringInterruptedGamesStringComparison"] = entry.Message.Contains(
                "recovering interrupted games",
                StringComparison.Ordinal);
            observations["AcceptsRestartTheServerStringComparison"] = entry.Message.Contains(
                "restart the server",
                StringComparison.Ordinal);
            observations["AcceptsContainsNameofDbUpdateExceptionStringComparison"] = entry.Message.Contains(
                nameof(DbUpdateException),
                StringComparison.Ordinal);
            bool? actualObservation = observations[observationName];
            Assert.IsTrue(actualObservation);
        }


        [TestMethod]
        public void
            ReportStartupFailure_WriteFailure_RejectsMessageContainsPRIVATEStringComparison()
        {
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException(
                "PRIVATE_PASSWORD_MARKER",
                new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
            string code = DatabaseConnectionSettings.ReportStartupFailure(
                failure,
                factory.CreateLogger("Startup"),
                "recovering interrupted games");
            (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();
            _ = entry.Message.Contains(nameof(DbUpdateException), StringComparison.Ordinal);
            Assert.IsFalse(entry.Message.Contains("PRIVATE_", StringComparison.Ordinal));
        }


        [TestMethod]
        public void ReportStartupFailure_WriteFailure_OmitsEntryException()
        {
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException(
                "PRIVATE_PASSWORD_MARKER",
                new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));
            string code = DatabaseConnectionSettings.ReportStartupFailure(
                failure,
                factory.CreateLogger("Startup"),
                "recovering interrupted games");
            (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();
            _ = entry.Message.Contains(nameof(DbUpdateException), StringComparison.Ordinal);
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
        public void
            GetConnectionString_InvalidSyntax_ThrowsExactlyDatabaseConnectionSettingsGetConnectionStringConfigu()
        {
            const string privateMarker = "PRIVATE_TEST_MARKER";
            IConfiguration configuration = CreateConfiguration(privateMarker);
            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(
                () => DatabaseConnectionSettings.GetConnectionString(configuration));
        }


        [TestMethod]
        public void GetConnectionString_InvalidSyntax_HasTypeExceptionInnerException()
        {
            const string privateMarker = "PRIVATE_TEST_MARKER";
            IConfiguration configuration = CreateConfiguration(privateMarker);
            InvalidOperationException exception = ExceptionRecorder.Record<InvalidOperationException>(
                () => DatabaseConnectionSettings.GetConnectionString(configuration));
            Assert.IsInstanceOfType<ArgumentException>(exception.InnerException);
        }


        [TestMethod]
        public void
            GetConnectionString_InvalidSyntax_RejectsMessageContainsPrivateMarkerStringComparison()
        {
            const string privateMarker = "PRIVATE_TEST_MARKER";
            IConfiguration configuration = CreateConfiguration(privateMarker);
            InvalidOperationException exception = ExceptionRecorder.Record<InvalidOperationException>(
                () => DatabaseConnectionSettings.GetConnectionString(configuration));
            Assert.IsFalse(exception.Message.Contains(privateMarker, StringComparison.Ordinal));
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
        [DataRow("RejectsValid")]
        [DataRow("RejectsPRIVATETESTMARKERStringComparison")]
        public void Validate_InvalidSettings_RejectsExpectedConditions(string observationName)
        {
            var observations = new Dictionary<string, bool?>();
            IConfiguration configuration = CreateConfiguration("PRIVATE_TEST_MARKER");
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            bool valid = DatabaseConnectionSettings.Validate(
                configuration,
                factory.CreateLogger("Startup"));
            observations["RejectsValid"] = valid;
            string message = logs.Entries.Single().Message;
            observations["RejectsPRIVATETESTMARKERStringComparison"] = message.Contains(
                "PRIVATE_TEST_MARKER",
                StringComparison.Ordinal);
            bool? actualObservation = observations[observationName];
            Assert.IsFalse(actualObservation);
        }


        [TestMethod]
        public void Validate_InvalidSettings_AcceptsInvalidDatabaseConfigurationStringComparison()
        {
            IConfiguration configuration = CreateConfiguration("PRIVATE_TEST_MARKER");
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            bool valid = DatabaseConnectionSettings.Validate(
                configuration,
                factory.CreateLogger("Startup"));
            string message = logs.Entries.Single().Message;
            Assert.IsTrue(
                message.Contains("invalid database configuration", StringComparison.Ordinal));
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