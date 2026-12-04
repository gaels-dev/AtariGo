using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.RoomInvitations;
using AtariGo.Server.Security;

namespace AtariGo.Server.Tests.Matchmaking;
[TestClass]
[TestCategory("Unit")]
public sealed class GuestIdentityRegistryTests
{
    [TestMethod]
    [DataRow(3599, true)]
    [DataRow(3600, false)]
    [DataRow(3601, false)]
    public void Find_ExpiryBoundary_MatchesIdentityIsNotNull(int elapsedSeconds, bool valid)
    {
        var time = new ManualTimeProvider();
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(time, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            time,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        GuestIdentity? identity = registry.Find(issued.Credential);
        Assert.AreEqual(valid, identity is not null);
        if (valid)
        {
            _ = time.GetUtcNow().AddHours(1);
        }
        else
        {
            (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
            _ = registry.Find(issued.Credential);
        }
    }


    [TestMethod]
    [DataRow(3599, true, "MatchesIdentityExpiresAt")]
    [DataRow(3599, true, "MatchesLogsEntriesCount")]
    [DataRow(3600, false, "MatchesLevel")]
    [DataRow(3601, false, "MatchesLevel")]
    public void Find_ExpiryBoundary_MatchesExpectedValues2(
        int elapsedSeconds,
        bool valid,
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesIdentityExpiresAt"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesLogsEntriesCount"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesLevel"] = new List<(object? Value0, object? Value1)>()
        };
        var time = new ManualTimeProvider();
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(time, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            time,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        GuestIdentity? identity = registry.Find(issued.Credential);
        if (valid)
        {
            observations["MatchesIdentityExpiresAt"].Add(
                ((object? )(time.GetUtcNow().AddHours(1)), (object? )(identity!.ExpiresAt)));
            observations["MatchesLogsEntriesCount"].Add(
                ((object? )(0), (object? )(logs.Entries.Count)));
        }
        else
        {
            (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
            observations["MatchesLevel"].Add(((object? )(LogLevel.Warning), (object? )(level)));
            _ = registry.Find(issued.Credential);
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(3600, false, "AcceptsGuestIdentityExpiredStringComparison")]
    [DataRow(3601, false, "AcceptsGuestIdentityExpiredStringComparison")]
    [DataRow(3600, false, "AcceptsIdentityGuestIdToStringStringComparison")]
    [DataRow(3601, false, "AcceptsIdentityGuestIdToStringStringComparison")]
    [DataRow(3600, false, "AcceptsAStoredGuestStringComparison")]
    [DataRow(3601, false, "AcceptsAStoredGuestStringComparison")]
    public void Find_ExpiryBoundary_AcceptsExpectedConditions(
        int elapsedSeconds,
        bool valid,
        string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["AcceptsGuestIdentityExpiredStringComparison"] = new List<bool?>(),
            ["AcceptsIdentityGuestIdToStringStringComparison"] = new List<bool?>(),
            ["AcceptsAStoredGuestStringComparison"] = new List<bool?>()
        };
        var time = new ManualTimeProvider();
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(time, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            time,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        GuestIdentity? identity = registry.Find(issued.Credential);
        if (valid)
        {
            _ = time.GetUtcNow().AddHours(1);
        }
        else
        {
            (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
            observations["AcceptsGuestIdentityExpiredStringComparison"].Add(
                message.Contains("guest identity expired", StringComparison.Ordinal));
            observations["AcceptsIdentityGuestIdToStringStringComparison"].Add(
                message.Contains(issued.Identity.GuestId.ToString(), StringComparison.Ordinal));
            _ = registry.Find(issued.Credential);
            observations["AcceptsAStoredGuestStringComparison"].Add(
                logs.Entries.Last().Message.Contains(
                    "does not match a stored guest",
                    StringComparison.Ordinal));
        }

        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == true));
    }


    [TestMethod]
    [DataRow(3600, false, "RejectsContainsIssuedCredentialStringComparison")]
    [DataRow(3601, false, "RejectsContainsIssuedCredentialStringComparison")]
    [DataRow(3600, false, "RejectsHashIssuedCredentialStringComparison")]
    [DataRow(3601, false, "RejectsHashIssuedCredentialStringComparison")]
    public void Find_ExpiryBoundary_RejectsExpectedConditions(
        int elapsedSeconds,
        bool valid,
        string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["RejectsContainsIssuedCredentialStringComparison"] = new List<bool?>(),
            ["RejectsHashIssuedCredentialStringComparison"] = new List<bool?>()
        };
        var time = new ManualTimeProvider();
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(time, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            time,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        GuestIdentity? identity = registry.Find(issued.Credential);
        if (valid)
        {
            _ = time.GetUtcNow().AddHours(1);
        }
        else
        {
            (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
            observations["RejectsContainsIssuedCredentialStringComparison"].Add(
                message.Contains(issued.Credential, StringComparison.Ordinal));
            observations["RejectsHashIssuedCredentialStringComparison"].Add(
                message.Contains(
                    new SessionTokenProvider().Hash(issued.Credential),
                    StringComparison.Ordinal));
            _ = registry.Find(issued.Credential);
        }

        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == false));
    }


    [TestMethod]
    [DataRow(3600, false, "OmitsException")]
    [DataRow(3601, false, "OmitsException")]
    [DataRow(3600, false, "OmitsRegistryFindIssuedCredential")]
    [DataRow(3601, false, "OmitsRegistryFindIssuedCredential")]
    public void Find_ExpiryBoundary_OmitsExpectedValues(
        int elapsedSeconds,
        bool valid,
        string observationName)
    {
        var observations = new Dictionary<string, List<object?>>
        {
            ["OmitsException"] = new List<object?>(),
            ["OmitsRegistryFindIssuedCredential"] = new List<object?>()
        };
        var time = new ManualTimeProvider();
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(time, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            time,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        GuestIdentity? identity = registry.Find(issued.Credential);
        if (valid)
        {
            _ = time.GetUtcNow().AddHours(1);
        }
        else
        {
            (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
            observations["OmitsException"].Add(exception);
            observations["OmitsRegistryFindIssuedCredential"].Add(registry.Find(issued.Credential));
        }

        List<object?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value is null));
    }


    [TestMethod]
    [DataRow("AcceptsRegistryRevokeAsyncIssuedCredential")]
    [DataRow("AcceptsGuestIdentityRevokedStringComparison")]
    [DataRow("AcceptsAStoredGuestStringComparison")]
    public async Task Revoke_KnownGuest_AcceptsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        observations["AcceptsRegistryRevokeAsyncIssuedCredential"] = await registry.RevokeAsync(
            issued.Credential);
        observations["AcceptsGuestIdentityRevokedStringComparison"] = logs.Entries.Single(
            ).Message.Contains(
            "Guest identity revoked",
            StringComparison.Ordinal);
        _ = registry.Find(issued.Credential);
        observations["AcceptsAStoredGuestStringComparison"] = logs.Entries.Last().Message.Contains(
            "does not match a stored guest",
            StringComparison.Ordinal);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task Revoke_KnownGuest_MatchesLogsEntriesSingleLevelAsync()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        _ = await registry.RevokeAsync(issued.Credential);
        Assert.AreEqual(LogLevel.Information, logs.Entries.Single().Level);
        _ = registry.Find(issued.Credential);
    }


    [TestMethod]
    public async Task Revoke_KnownGuest_RejectsContainsIssuedCredentialStringComparisonAsync()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        _ = await registry.RevokeAsync(issued.Credential);
        Assert.IsFalse(
            logs.Entries.Single().Message.Contains(issued.Credential, StringComparison.Ordinal));
        _ = registry.Find(issued.Credential);
    }


    [TestMethod]
    public async Task Revoke_KnownGuest_OmitsRegistryFindIssuedCredentialAsync()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        _ = await registry.RevokeAsync(issued.Credential);
        Assert.IsNull(registry.Find(issued.Credential));
    }


    [TestMethod]
    public void Create_MaximumGuestName_MatchesIssuedIdentityDisplayNameLength()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        GuestIdentityRegistry registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            NullLogger<GuestIdentityRegistry>.Instance);
        string name = "Guest-" + new string ('A', 15);
        IssuedGuestIdentity issued = registry.Create(name);
        Assert.AreEqual(21, issued.Identity.DisplayName.Length);
        void CreateLongerIdentity()
        {
            registry.Create(name + "A");
        }

        ExceptionRecorder.Record<ArgumentOutOfRangeException>(CreateLongerIdentity);
    }


    [TestMethod]
    public void Create_MaximumGuestName_ThrowsCreateLongerIdentity()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        GuestIdentityRegistry registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            NullLogger<GuestIdentityRegistry>.Instance);
        string name = "Guest-" + new string ('A', 15);
        IssuedGuestIdentity issued = registry.Create(name);
        void CreateLongerIdentity()
        {
            registry.Create(name + "A");
        }

        Assert.Throws<ArgumentOutOfRangeException>(CreateLongerIdentity);
    }


    [TestMethod]
    public async Task Create_FindAndRevoke_HasFoundIdentityAsync()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        IGuestIdentityRegistry registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity issuedIdentity = registry.Create("Guest-Alex");
        GuestIdentity? foundIdentity = registry.Find(issuedIdentity.Credential);
        bool wasRevoked = await registry.RevokeAsync(issuedIdentity.Credential);
        Assert.IsNotNull(foundIdentity);
        _ = registry.Find(issuedIdentity.Credential);
    }


    [TestMethod]
    [DataRow("MatchesFoundIdentityGuestId")]
    [DataRow("MatchesFoundIdentityDisplayName")]
    public async Task Create_FindAndRevoke_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        IGuestIdentityRegistry registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity issuedIdentity = registry.Create("Guest-Alex");
        GuestIdentity? foundIdentity = registry.Find(issuedIdentity.Credential);
        bool wasRevoked = await registry.RevokeAsync(issuedIdentity.Credential);
        observations["MatchesFoundIdentityGuestId"] = (
            (object? )(issuedIdentity.Identity.GuestId),
            (object? )(foundIdentity!.GuestId));
        observations["MatchesFoundIdentityDisplayName"] = (
            (object? )("Guest-Alex"),
            (object? )(foundIdentity!.DisplayName));
        _ = registry.Find(issuedIdentity.Credential);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Create_FindAndRevoke_AcceptsWasRevokedAsync()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        IGuestIdentityRegistry registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity issuedIdentity = registry.Create("Guest-Alex");
        GuestIdentity? foundIdentity = registry.Find(issuedIdentity.Credential);
        bool wasRevoked = await registry.RevokeAsync(issuedIdentity.Credential);
        Assert.IsTrue(wasRevoked);
        _ = registry.Find(issuedIdentity.Credential);
    }


    [TestMethod]
    public async Task Create_FindAndRevoke_OmitsRegistryFindIssuedIdentityCredentialAsync()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        IGuestIdentityRegistry registry = new GuestIdentityRegistry(
            TimeProvider.System,
            games,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity issuedIdentity = registry.Create("Guest-Alex");
        GuestIdentity? foundIdentity = registry.Find(issuedIdentity.Credential);
        bool wasRevoked = await registry.RevokeAsync(issuedIdentity.Credential);
        Assert.IsNull(registry.Find(issuedIdentity.Credential));
    }
}