using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Social.Support;
using AtariGo.Server.Infrastructure.Concurrency;
using AtariGo.Server.Features.Social.Application.Friends;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Features.Social.Application.Friends;

[TestClass]
[TestCategory("Integration")]
public sealed class FriendServiceTests
{

    [TestMethod]
    public async Task SearchUsers_ValidQuery_ProvidesResultsAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchAccountsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host",
            " Al ",
            CancellationToken.None);
        IReadOnlyList<FriendCandidateEntry>? requesterResults = await service.SearchUsersAsync(
            "host",
            "Host",
            CancellationToken.None);

        Assert.IsNotNull(results);
    }

    [TestMethod]
    public async Task
    SearchUsers_ValidQuery_PreservesResultsSelectAccountAccountUserNameToArraySequenceAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchAccountsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host",
            " Al ",
            CancellationToken.None);
        IReadOnlyList<FriendCandidateEntry>? requesterResults = await service.SearchUsersAsync(
            "host",
            "Host",
            CancellationToken.None);

        Assert.AreSequenceEqual(
            new[] { "Alfred", "Alina" },
            results?.Select(account => account.UserName).ToArray() ?? Array.Empty<string>());
    }

    [TestMethod]
    public async Task SearchUsers_ValidQuery_ProvidesRequesterResultsAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchAccountsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host",
            " Al ",
            CancellationToken.None);
        IReadOnlyList<FriendCandidateEntry>? requesterResults = await service.SearchUsersAsync(
            "host",
            "Host",
            CancellationToken.None);

        Assert.IsNotNull(requesterResults);
    }

    [TestMethod]
    public async Task SearchUsers_ValidQuery_ConfirmsRequesterResultsIsCountAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchAccountsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host",
            " Al ",
            CancellationToken.None);
        IReadOnlyList<FriendCandidateEntry>? requesterResults = await service.SearchUsersAsync(
            "host",
            "Host",
            CancellationToken.None);

        Assert.IsTrue(requesterResults is { Count: 0 });
    }

    [TestMethod]
    public async Task SearchUsers_MoreThanMaximumMatches_ReturnsFirstTwentyInOrderAsync()
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchResultLimitAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        // Act
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host", "Player", CancellationToken.None);

        // Assert
        Assert.IsNotNull(results);
        Assert.HasCount(20, results);
        Assert.AreEqual("Player00", results[0].UserName);
        Assert.AreEqual("Player19", results[^1].UserName);
    }

    [TestMethod]
    public async Task SearchUsers_InvalidSession_ReturnsNullAsync()
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        // Act
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "invalid", "Al", CancellationToken.None);

        // Assert
        Assert.IsNull(results);
    }

    [TestMethod]
    [DataRow("A")]
    [DataRow("ThisQueryIsTooLong")]
    [DataRow("  ")]
    public async Task SearchUsers_QueryOutsideAllowedLength_ThrowsArgumentExceptionAsync(
        string query)
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        // Act and Assert
        await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            service.SearchUsersAsync("host", query, CancellationToken.None));
    }

    [TestMethod]
    public async Task
    ListFriendRequestsBySender_MultipleSenders_ReturnsOwnedPendingRequestsNewestFirstAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<OutgoingFriendRequestEntry>? requests =
            await service.ListFriendRequestsBySenderAsync(
            "host",
            CancellationToken.None);

        Assert.AreSequenceEqual(
            new[] { 3L, 1L },
            requests!.Select(request => request.RequestId).ToArray());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ListPendingRequests_MoreThanTwenty_ReturnsAllNewestFirstAsync(bool sent)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedManyPendingRequestsAsync(context, sent);
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        long[] expected =
        {
            2,
            1,
            4,
            3,
            6,
            5,
            8,
            7,
            10,
            9,
            12,
            11,
            14,
            13,
            16,
            15,
            18,
            17,
            20,
            19,
            22,
            21,
            24,
            23,
            25
        };
        long[] identifiers;
        if (sent)
        {
            IReadOnlyList<OutgoingFriendRequestEntry>? requests =
                await service.ListFriendRequestsBySenderAsync(
                "host",
                CancellationToken.None);
            identifiers = requests!.Select(request => request.RequestId).ToArray();
        }
        else
        {
            IReadOnlyList<IncomingFriendRequestEntry>? requests =
                await service.GetIncomingFriendRequestsAsync(
                "host",
                CancellationToken.None);
            identifiers = requests!.Select(request => request.RequestId).ToArray();
        }

        Assert.AreSequenceEqual(expected, identifiers);
    }

    [TestMethod]
    public async Task
        CancelFriendRequest_OtherSenderAndRetry_ProtectsOwnershipAndIsIdempotentAsync()
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        // Act
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other", 1, CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);

        // Assert
        Assert.AreEqual(CancelFriendRequestResult.NoLongerPending, unauthorized);
        Assert.IsTrue(stillPending);
        Assert.AreEqual(CancelFriendRequestResult.Cancelled, cancelled);
        Assert.AreEqual(CancelFriendRequestResult.NoLongerPending, repeated);
        Assert.IsFalse(await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task CancelAndAccept_CompetingRequests_OnlyOneTransitionWinsAsync(bool cancelFirst)
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext senderContext = database.CreateContext();
        await using AtariGoDbContext recipientContext = database.CreateContext();
        await SeedRequestsAsync(senderContext);
        using var mutations = new FriendMutationCoordinator();
        using AsyncOperationLease held = await mutations.EnterAsync(CancellationToken.None);
        FriendService sender = CreateService(senderContext, mutations);
        FriendService recipient = CreateService(recipientContext, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);

        // Act
        Task<CancelFriendRequestResult?> cancel;
        Task<FriendRequestResponseResult?> accept;
        if (cancelFirst)
        {
            cancel = sender.CancelFriendRequestAsync("host", 1, CancellationToken.None);
            accept = recipient.RespondToFriendRequestAsync(command, CancellationToken.None);
        }
        else
        {
            accept = recipient.RespondToFriendRequestAsync(command, CancellationToken.None);
            cancel = sender.CancelFriendRequestAsync("host", 1, CancellationToken.None);
        }

        held.Dispose();
        await Task.WhenAll(cancel, accept);

        // Assert
        Assert.AreEqual(cancelFirst ? CancelFriendRequestResult.Cancelled
            : CancelFriendRequestResult.NoLongerPending, await cancel);
        Assert.AreEqual(cancelFirst ? FriendRequestResponseResult.NotFound
            : FriendRequestResponseResult.Accepted, await accept);
        Assert.AreEqual(!cancelFirst, await senderContext.Friendships.AnyAsync());
    }

    [TestMethod]
    public async Task SendFriendRequest_CrossedConcurrentRequests_PreservesResultsSequenceAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext firstContext = database.CreateContext();
        await using AtariGoDbContext secondContext = database.CreateContext();
        using var mutations = new FriendMutationCoordinator();
        using AsyncOperationLease held = await mutations.EnterAsync(CancellationToken.None);
        FriendService first = CreateService(firstContext, mutations);
        FriendService second = CreateService(secondContext, mutations);
        Task<SendFriendRequestResult?> send = first.SendFriendRequestAsync(
            "host",
            2,
            CancellationToken.None);
        Task<SendFriendRequestResult?> crossed = second.SendFriendRequestAsync(
            "guest",
            1,
            CancellationToken.None);
        held.Dispose();
        SendFriendRequestResult? [] results = await Task.WhenAll(send, crossed);

        Assert.AreSequenceEqual(
            new SendFriendRequestResult? [] {
                SendFriendRequestResult.Sent,
                SendFriendRequestResult.AlreadyPending },
            results,
            Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
    }

    [TestMethod]
    public async Task
    SendFriendRequest_CrossedConcurrentRequests_PersistsOnePendingRequestAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext firstContext = database.CreateContext();
        await using AtariGoDbContext secondContext = database.CreateContext();
        using var mutations = new FriendMutationCoordinator();
        using AsyncOperationLease held = await mutations.EnterAsync(CancellationToken.None);
        FriendService first = CreateService(firstContext, mutations);
        FriendService second = CreateService(secondContext, mutations);
        Task<SendFriendRequestResult?> send = first.SendFriendRequestAsync(
            "host",
            2,
            CancellationToken.None);
        Task<SendFriendRequestResult?> crossed = second.SendFriendRequestAsync(
            "guest",
            1,
            CancellationToken.None);
        held.Dispose();
        SendFriendRequestResult? [] results = await Task.WhenAll(send, crossed);

        Assert.AreEqual(1, await firstContext.FriendRequests.CountAsync());
    }

    [TestMethod]
    public async Task Requests_InvalidSession_CannotListOrCancelAsync()
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        // Act
        IReadOnlyList<OutgoingFriendRequestEntry>? requests =
            await service.ListFriendRequestsBySenderAsync("invalid", CancellationToken.None);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "invalid", 1, CancellationToken.None);

        // Assert
        Assert.IsNull(requests);
        Assert.IsNull(cancelled);
        Assert.AreEqual(4, await context.FriendRequests.CountAsync());
    }

    [TestMethod]
    public async Task RespondToFriendRequest_OtherRecipient_CannotAcceptOrRejectAsync()
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        // Act
        FriendRequestResponseResult? accepted = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, true), CancellationToken.None);
        FriendRequestResponseResult? rejected = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, false), CancellationToken.None);

        // Assert
        Assert.AreEqual(FriendRequestResponseResult.NotFound, accepted);
        Assert.AreEqual(FriendRequestResponseResult.NotFound, rejected);
        Assert.IsFalse(await context.Friendships.AnyAsync());
        Assert.AreEqual(4, await context.FriendRequests.CountAsync());
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    public async Task
        RespondToFriendRequest_InvalidIdentifier_RejectsWithoutChangesAsync(long requestId)
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", requestId, true);

        // Act
        ArgumentOutOfRangeException failure =
            await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
                service.RespondToFriendRequestAsync(command, CancellationToken.None));

        // Assert
        Assert.AreEqual(requestId, failure.ActualValue);
        Assert.AreEqual(4, await context.FriendRequests.CountAsync());
        Assert.IsFalse(await context.Friendships.AnyAsync());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RespondToFriendRequest_SaveFails_ThrowsDbUpdateExceptionAsync(
        bool failFriendshipInsert)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
            database.ConnectionString).Options;
        await using FriendAcceptanceTestDbContext context = new FriendAcceptanceTestDbContext(
            options);
        await SeedAcceptanceRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);

        await Assert.ThrowsExactlyAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RespondToFriendRequest_SaveFails_ProvidesFailureInnerExceptionAsync(
        bool failFriendshipInsert)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
            database.ConnectionString).Options;
        await using FriendAcceptanceTestDbContext context = new FriendAcceptanceTestDbContext(
            options);
        await SeedAcceptanceRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException? failure = await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));

        Assert.IsNotNull(failure?.InnerException);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
    RespondToFriendRequest_SaveFails_PreservesDatabaseFailureDetailAsync(
        bool failFriendshipInsert)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
            database.ConnectionString).Options;
        await using FriendAcceptanceTestDbContext context = new FriendAcceptanceTestDbContext(
            options);
        await SeedAcceptanceRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException? failure = await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));

        Assert.Contains("rejected by the test.", failure?.InnerException?.Message ?? string.Empty);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
    RespondToFriendRequest_SaveFails_PreservesRequestCountAsync(
        bool failFriendshipInsert)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
            database.ConnectionString).Options;
        await using FriendAcceptanceTestDbContext context = new FriendAcceptanceTestDbContext(
            options);
        await SeedAcceptanceRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException? failure = await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();

        Assert.AreEqual(4, await verificationContext.FriendRequests.CountAsync());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
    RespondToFriendRequest_SaveFails_ConfirmsVerificationContextFriendRequestsAnyAsyncRAsync(
        bool failFriendshipInsert)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
            database.ConnectionString).Options;
        await using FriendAcceptanceTestDbContext context = new FriendAcceptanceTestDbContext(
            options);
        await SeedAcceptanceRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException? failure = await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();

        Assert.IsTrue(
            await verificationContext.FriendRequests.AnyAsync(
                request => request.FriendRequestId == 1 && request.State == "Pending"));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
    RespondToFriendRequest_SaveFails_RejectsVerificationContextFriendshipsAnyAsyncAsync(
        bool failFriendshipInsert)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
            database.ConnectionString).Options;
        await using FriendAcceptanceTestDbContext context = new FriendAcceptanceTestDbContext(
            options);
        await SeedAcceptanceRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException? failure = await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();
        await verificationContext.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1 && request.State == "Pending");

        Assert.IsFalse(await verificationContext.Friendships.AnyAsync());
    }

    [TestMethod]
    [DataRow(true, false, FriendRequestResponseResult.Accepted)]
    [DataRow(false, false, FriendRequestResponseResult.Rejected)]
    [DataRow(true, true, FriendRequestResponseResult.AlreadyFriends)]
    public async Task RespondToFriendRequest_ValidDecision_CompletesRequestAsync(
        bool accept,
        bool alreadyFriends,
        FriendRequestResponseResult expectedResult)
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        if (alreadyFriends)
        {
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        }

        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, accept);

        // Act
        FriendRequestResponseResult? result = await service.RespondToFriendRequestAsync(
            command, CancellationToken.None);

        // Assert
        Assert.AreEqual(expectedResult, result);
        Assert.IsFalse(await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1));
        Assert.AreEqual(3, await context.FriendRequests.CountAsync());
        Assert.AreEqual(accept, await context.Friendships.AnyAsync());
    }

    [TestMethod]
    [DataRow(1, SendFriendRequestResult.CannotRequestSelf)]
    [DataRow(999, SendFriendRequestResult.UserNotFound)]
    [DataRow(2, SendFriendRequestResult.AlreadyFriends)]
    [DataRow(3, SendFriendRequestResult.AlreadyPending)]
    public async Task SendFriendRequest_Rejected_PreservesExistingDataAsync(
        int recipientUserId, SendFriendRequestResult expectedResult)
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        // Act
        SendFriendRequestResult? result = await service.SendFriendRequestAsync(
            "host", recipientUserId, CancellationToken.None);

        // Assert
        Assert.AreEqual(expectedResult, result);
        Assert.AreEqual(4, await context.FriendRequests.CountAsync());
        Assert.AreEqual(1, await context.Friendships.CountAsync());
    }

    private static FriendService CreateService(
        AtariGoDbContext context,
        FriendMutationCoordinator mutations)
    {
        return new FriendService(context, new TestRoomSessionService(),
            new SessionConnectionRegistry(), TimeProvider.System, mutations);
    }

    private static Task<int> SeedRequestsAsync(AtariGoDbContext context)
    {
        return context.Database.ExecuteSqlRawAsync("""
            INSERT INTO FriendRequests VALUES
                (1, 1, 2, 'Pending', '2026-01-01', NULL),
                (2, 3, 2, 'Pending', '2026-01-01', NULL),
                (3, 1, 3, 'Pending', '2026-01-01', NULL),
                (4, 1, 2, 'Rejected', '2026-01-01', '2026-01-02');
            """);
    }

    private static async Task SeedManyPendingRequestsAsync(AtariGoDbContext context, bool sent)
    {
        int requestCount = 25;
        DateTime newestDate = new DateTime(2026, 1, 20);
        for (int index = 0; index < requestCount; index++)
        {
            int userId = index + 4;
            string userName = $"Player{userId}";
            string email = $"player{userId}@example.test";
            int requesterId = 1;
            int recipientId = userId;
            if (!sent)
            {
                requesterId = userId;
                recipientId = 1;
            }
            DateTime requestedAt = newestDate.AddDays(-(index / 2));
            await context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO Users
                    (UserId, UserName, Email, State, RegistrationDate)
                VALUES ({userId}, {userName}, {email}, 'Active', '2026-01-01');
                INSERT INTO FriendRequests (RequesterId, RecipientId, State, RequestedAt)
                VALUES ({requesterId}, {recipientId}, 'Pending', {requestedAt});
                """);
        }
    }

    private static Task<int> InstallAcceptanceFailureAsync(
        AtariGoDbContext context,
        bool failFriendshipInsert)
    {
        string triggerSql;
        if (failFriendshipInsert)
        {
            triggerSql = """
                CREATE TRIGGER dbo.RejectFriendshipInsert ON dbo.Friendships AFTER INSERT AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 51000, 'Friendship insert rejected by the test.', 1;
                END;
                """;
        }
        else
        {
            triggerSql = """
                CREATE TRIGGER dbo.RejectRequestDeletion ON dbo.FriendRequests AFTER DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 51000, 'Request deletion rejected by the test.', 1;
                END;
                """;
        }
        return context.Database.ExecuteSqlRawAsync(triggerSql);
    }

    private static Task<int> SeedAcceptanceRequestsAsync(AtariGoDbContext context)
    {
        return context.Database.ExecuteSqlRawAsync("""
            SET IDENTITY_INSERT dbo.Users ON;
            INSERT INTO dbo.Users (UserId, UserName, Email, State, RegistrationDate) VALUES
                (1, 'Host', 'host@example.test', 'Active', '2026-01-01'),
                (2, 'GuestPlayer', 'player@example.test', 'Active', '2026-01-01'),
                (3, 'Other', 'other@example.test', 'Active', '2026-01-01');
            SET IDENTITY_INSERT dbo.Users OFF;
            SET IDENTITY_INSERT dbo.FriendRequests ON;
            INSERT INTO dbo.FriendRequests
                (FriendRequestId, RequesterId, RecipientId, State, RequestedAt, RespondedAt)
            VALUES
                (1, 1, 2, 'Pending', '2026-01-01', NULL),
                (2, 3, 2, 'Pending', '2026-01-01', NULL),
                (3, 1, 3, 'Pending', '2026-01-01', NULL),
                (4, 1, 2, 'Rejected', '2026-01-01', '2026-01-02');
            SET IDENTITY_INSERT dbo.FriendRequests OFF;
            """);
    }

    private static Task<int> SeedSearchAccountsAsync(AtariGoDbContext context)
    {
        return context.Database.ExecuteSqlRawAsync("""
            INSERT INTO Users VALUES
                (4, 'Alpine', 'alpine@example.test', 'Active', '2026-01-01', NULL),
                (5, 'Alpha', 'alpha@example.test', 'Active', '2026-01-01', NULL),
                (6, 'Ally', 'ally@example.test', 'Active', '2026-01-01', NULL),
                (7, 'Alina', 'alina@example.test', 'Active', '2026-01-01', NULL),
                (8, 'Alfred', 'alfred@example.test', 'Active', '2026-01-01', NULL),
                (9, 'Alberta', 'alberta@example.test', 'Inactive', '2026-01-01', NULL);
            INSERT INTO Friendships VALUES (4, 1, '2026-01-01');
            INSERT INTO FriendRequests VALUES
                (1, 1, 5, 'Pending', '2026-01-01', NULL),
                (2, 6, 1, 'Pending', '2026-01-01', NULL),
                (3, 1, 8, 'Rejected', '2026-01-01', '2026-01-02');
            """);
    }

    private static async Task SeedSearchResultLimitAsync(AtariGoDbContext context)
    {
        for (int userNumber = 0; userNumber < 25; userNumber++)
        {
            string userName = $"Player{userNumber:D2}";
            int userId = userNumber + 4;
            await context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO Users VALUES
                    ({userId}, {userName}, {userName + "@example.test"}, 'Active',
                     '2026-01-01', NULL);
                """);
        }
    }
}
