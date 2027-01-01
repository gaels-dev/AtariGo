using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using AtariGo.Contracts;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Infrastructure.Configuration;

[TestClass]
[TestCategory("Unit")]
public sealed class DatabaseConnectionSettingsTests
{
    private const string ConnectionKey = "ConnectionStrings:AtariGoConnection";
    private const string PrivateDetail = "PRIVATE_DATABASE_VALUE";

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void IsOperationFailure_DatabaseException_RecognizesWrappedFailures(bool wrapped)
    {
        Exception failure = new DbUpdateException(PrivateDetail,
            new DatabaseOperationTestException());
        if (wrapped)
        {
            failure = new InvalidOperationException(PrivateDetail, failure);
        }

        bool recognized = DatabaseConnectionSettings.IsOperationFailure(failure);

        Assert.IsTrue(recognized);
    }

    [TestMethod]
    public void IsOperationFailure_ConcurrencyConflict_ReturnsFalse()
    {
        var failure = new DbUpdateConcurrencyException("Expected concurrency conflict");

        bool recognized = DatabaseConnectionSettings.IsOperationFailure(failure);

        Assert.IsFalse(recognized);
    }

    [TestMethod]
    public void IsOperationFailure_Cancellation_ReturnsFalse()
    {
        var failure = new OperationCanceledException();

        bool recognized = DatabaseConnectionSettings.IsOperationFailure(failure);

        Assert.IsFalse(recognized);
    }

    [TestMethod]
    public void ReportOperationFailure_DatabaseException_RecordsOperation()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException(PrivateDetail, new DatabaseOperationTestException());

        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger("Runtime"),
            "Update profile");

        Assert.Contains("Update profile", logs.Entries.Single().Message);
    }

    [TestMethod]
    public void ReportOperationFailure_PrivateDetails_OmitsExceptionMessage()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException(PrivateDetail, new DatabaseOperationTestException());

        DatabaseConnectionSettings.ReportOperationFailure(failure, factory.CreateLogger("Runtime"),
            "Update profile");

        Assert.DoesNotContain(PrivateDetail, logs.Entries.Single().Message);
    }

    [TestMethod]
    public void ReportStartupFailure_DatabaseException_ReturnsUnavailableCode()
    {
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var failure = new DbUpdateException(PrivateDetail);

        string code = DatabaseConnectionSettings.ReportStartupFailure(failure,
            factory.CreateLogger("Startup"), "recovering interrupted games");

        Assert.AreEqual(GrpcFailureCodes.DatabaseUnavailable, code);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("...")]
    [DataRow("Server=example;")]
    [DataRow("Database=AtariGo;")]
    public void GetConnectionString_MissingSettings_RejectsConfiguration(string? value)
    {
        IConfiguration configuration = CreateConfiguration(value);

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            DatabaseConnectionSettings.GetConnectionString(configuration));
    }

    [TestMethod]
    public void GetConnectionString_InvalidSyntax_RejectsConfiguration()
    {
        IConfiguration configuration = CreateConfiguration(PrivateDetail);

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            DatabaseConnectionSettings.GetConnectionString(configuration));
    }

    [TestMethod]
    [DataRow("Server=example;Database=AtariGo;Integrated Security=True;")]
    [DataRow("Server=example;Database=AtariGo;User Id=test;Password=fake-test-password;")]
    public void GetConnectionString_ValidSettings_PreservesConfiguration(string value)
    {
        IConfiguration configuration = CreateConfiguration(value);

        string actual = DatabaseConnectionSettings.GetConnectionString(configuration);

        Assert.AreEqual(value, actual);
    }

    [TestMethod]
    public void Validate_InvalidConfiguration_ReturnsFalse()
    {
        IConfiguration configuration = CreateConfiguration(PrivateDetail);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);

        bool valid = DatabaseConnectionSettings.Validate(configuration,
            factory.CreateLogger("Startup"));

        Assert.IsFalse(valid);
    }

    [TestMethod]
    public void Validate_ValidConfiguration_ReturnsTrue()
    {
        IConfiguration configuration = CreateConfiguration(
            "Server=example;Database=AtariGo;Integrated Security=True;");
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);

        bool valid = DatabaseConnectionSettings.Validate(configuration,
            factory.CreateLogger("Startup"));

        Assert.IsTrue(valid);
    }

    private static IConfiguration CreateConfiguration(string? connectionString)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [ConnectionKey] = connectionString
        }).Build();
    }
}
