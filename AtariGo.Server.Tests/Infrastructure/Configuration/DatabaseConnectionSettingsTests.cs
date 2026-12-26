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
        public void ReportOperationFailure_WrappedWriteFailure_OmitsPrivateMessages()
        {
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
                new CredentialWriteFailureException());
            DatabaseConnectionSettings.ReportOperationFailure(failure,
                factory.CreateLogger("Runtime"), "Update profile");
            string message = logs.Entries.Single().Message;
            Assert.IsTrue(DatabaseConnectionSettings.IsOperationFailure(failure));
            Assert.IsTrue(DatabaseConnectionSettings.IsOperationFailure(
                new InvalidOperationException("PRIVATE_CONNECTION", failure)));
            Assert.IsFalse(DatabaseConnectionSettings.IsOperationFailure(
                new DbUpdateConcurrencyException("Expected concurrency conflict")));
            Assert.IsFalse(DatabaseConnectionSettings.IsOperationFailure(
                new OperationCanceledException()));
            Assert.IsTrue(message.Contains("Update profile", StringComparison.Ordinal));
            Assert.IsTrue(message.Contains(nameof(DbUpdateException), StringComparison.Ordinal));
            Assert.IsFalse(message.Contains("PRIVATE_", StringComparison.Ordinal));
            Assert.IsFalse(message.Contains("Private test", StringComparison.Ordinal));
            Assert.IsNull(logs.Entries.Single().Exception);
        }

        [TestMethod]
        public void ReportStartupFailure_WriteFailure_ExplainsStageWithoutLoggingSecrets()
        {
            // Arrange
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            var failure = new DbUpdateException("PRIVATE_PASSWORD_MARKER",
                new InvalidOperationException("PRIVATE_CONNECTION_MARKER"));

            // Act
            string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
                factory.CreateLogger("Startup"), "recovering interrupted games");

            // Assert
            Assert.AreEqual(GrpcFailureCodes.DatabaseUnavailable, code);
            (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single();
            Assert.AreEqual(LogLevel.Error, entry.Level);
            Assert.IsTrue(entry.Message.Contains("recovering interrupted games",
                StringComparison.Ordinal));
            Assert.IsTrue(entry.Message.Contains("restart the server", StringComparison.Ordinal));
            Assert.IsTrue(entry.Message.Contains(nameof(DbUpdateException),
                StringComparison.Ordinal));
            Assert.IsFalse(entry.Message.Contains("PRIVATE_", StringComparison.Ordinal));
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
            // Arrange
            IConfiguration configuration = CreateConfiguration(value);

            // Act
            Action validate = () => DatabaseConnectionSettings.GetConnectionString(configuration);

            // Assert
            Assert.ThrowsExactly<InvalidOperationException>(validate);
        }

        [TestMethod]
        public void GetConnectionString_InvalidSyntax_PreservesCauseAndSanitizesOuterMessage()
        {
            // Arrange
            const string privateMarker = "PRIVATE_TEST_MARKER";
            IConfiguration configuration = CreateConfiguration(privateMarker);

            // Act
            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(
                () => DatabaseConnectionSettings.GetConnectionString(configuration));

            // Assert
            Assert.IsInstanceOfType<ArgumentException>(exception.InnerException);
            Assert.IsFalse(exception.Message.Contains(privateMarker, StringComparison.Ordinal));
        }

        [TestMethod]
        [DataRow("Server=example;Database=AtariGo;Integrated Security=True;")]
        [DataRow("Server=example;Database=AtariGo;User Id=test;Password=fake-test-password;")]
        public void GetConnectionString_ValidSettings_PreservesAuthenticationOptions(string value)
        {
            // Arrange
            IConfiguration configuration = CreateConfiguration(value);

            // Act
            string actual = DatabaseConnectionSettings.GetConnectionString(configuration);

            // Assert
            Assert.AreEqual(value, actual);
        }

        [TestMethod]
        public void Validate_InvalidSettings_ReturnsFailureWithoutThrowingPrivateCause()
        {
            // Arrange
            IConfiguration configuration = CreateConfiguration("PRIVATE_TEST_MARKER");

            // Act
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            bool valid = DatabaseConnectionSettings.Validate(configuration,
                factory.CreateLogger("Startup"));

            // Assert
            Assert.IsFalse(valid);
            string message = logs.Entries.Single().Message;
            Assert.IsTrue(message.Contains("invalid database configuration",
                StringComparison.Ordinal));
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
