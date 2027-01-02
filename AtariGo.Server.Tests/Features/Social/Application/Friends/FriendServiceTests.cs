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
    public async Task
    SearchUsers_ValidQuery_PreservesResultsSelectAccountAccountUserNameToArraySequenceAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchAccountsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host", " Al ", CancellationToken.None);
        IReadOnlyList<FriendCandidateEntry>? requesterResults =
            await service.SearchUsersAsync("host", "Host", CancellationToken.None);
        Assert.AreSequenceEqual(new[] { "Alfred", "Alina" }, results?.Select(
            account => account.UserName).ToArray() ?? Array.Empty<string>());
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
            "host", " Al ", CancellationToken.None);
        IReadOnlyList<FriendCandidateEntry>? requesterResults =
            await service.SearchUsersAsync("host", "Host", CancellationToken.None);
        Assert.IsTrue(requesterResults is { Count: 0 });
    }

    [TestMethod]
    public async Task SearchUsers_MoreThanMaximumMatches_ReturnsFirstTwentyInOrderAsync()
    {
        const int MaximumResults = 20;
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchResultLimitAsync(context);
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        string[] expected = Enumerable.Range(0, MaximumResults)
            .Select(index => $"Player{index:D2}").ToArray();

        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host", "Player", CancellationToken.None);

        Assert.AreSequenceEqual(expected, results?.Select(user => user.UserName).ToArray()
            ?? Array.Empty<string>());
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
            await service.ListFriendRequestsBySenderAsync("host", CancellationToken.None);
        Assert.AreSequenceEqual(new[] { 3L, 1L }, requests!.Select(
            request => request.RequestId).ToArray());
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
                await service.ListFriendRequestsBySenderAsync("host", CancellationToken.None);
            identifiers = requests!.Select(request => request.RequestId).ToArray();
        }
        else
        {
            IReadOnlyList<IncomingFriendRequestEntry>? requests =
                await service.GetIncomingFriendRequestsAsync("host", CancellationToken.None);
            identifiers = requests!.Select(request => request.RequestId).ToArray();
        }

        Assert.AreSequenceEqual(expected, identifiers);
    }

    [TestMethod]
    public async Task
    CancelFriendRequest_OtherSenderAndRetry_ReturnsNoLongerPendingUnauthorizedAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other", 1, CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);

        Assert.AreEqual(CancelFriendRequestResult.NoLongerPending, unauthorized);
    }

    [TestMethod]
    public async Task CancelFriendRequest_OtherSenderAndRetry_ConfirmsStillPendingAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other", 1, CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);

        Assert.IsTrue(stillPending);
    }

    [TestMethod]
    public async Task CancelFriendRequest_OtherSenderAndRetry_ReturnsCancelledCancelledAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other", 1, CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);

        Assert.AreEqual(CancelFriendRequestResult.Cancelled, cancelled);
    }

    [TestMethod]
    public async Task CancelFriendRequest_OtherSenderAndRetry_ReturnsNoLongerPendingRepeatedAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other", 1, CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);

        Assert.AreEqual(CancelFriendRequestResult.NoLongerPending, repeated);
    }

    [TestMethod]
    public async Task CancelFriendRequest_OtherSenderAndRetry_RejectsFriendRequestsCountAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other", 1, CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host", 1, CancellationToken.None);

        Assert.IsFalse(await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task CancelAndAccept_CompetingRequests_PreservesExpectedCancelAsync(
        bool cancelFirst)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext senderContext = database.CreateContext();
        await using AtariGoDbContext recipientContext = database.CreateContext();
        await SeedRequestsAsync(senderContext);
        using var mutations = new FriendMutationCoordinator();
        using AsyncOperationLease held = await mutations.EnterAsync(CancellationToken.None);
        FriendService sender = CreateService(senderContext, mutations);
        FriendService recipient = CreateService(recipientContext, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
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

        Assert.AreEqual(
            cancelFirst ? CancelFriendRequestResult.Cancelled : CancelFriendRequestResult
                .NoLongerPending, await cancel);
        await accept;
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task CancelAndAccept_CompetingRequests_PreservesExpectedAcceptAsync(
        bool cancelFirst)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext senderContext = database.CreateContext();
        await using AtariGoDbContext recipientContext = database.CreateContext();
        await SeedRequestsAsync(senderContext);
        using var mutations = new FriendMutationCoordinator();
        using AsyncOperationLease held = await mutations.EnterAsync(CancellationToken.None);
        FriendService sender = CreateService(senderContext, mutations);
        FriendService recipient = CreateService(recipientContext, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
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
        await cancel;

        Assert.AreEqual(
            cancelFirst ? FriendRequestResponseResult
                .NotFound : FriendRequestResponseResult.Accepted, await accept);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
    CancelAndAccept_CompetingRequests_PreservesExpectedSenderContextFriendshipsCountAsync(
        bool cancelFirst)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext senderContext = database.CreateContext();
        await using AtariGoDbContext recipientContext = database.CreateContext();
        await SeedRequestsAsync(senderContext);
        using var mutations = new FriendMutationCoordinator();
        using AsyncOperationLease held = await mutations.EnterAsync(CancellationToken.None);
        FriendService sender = CreateService(senderContext, mutations);
        FriendService recipient = CreateService(recipientContext, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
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
        await cancel;
        await accept;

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
        Task<SendFriendRequestResult?> send = first.SendFriendRequestAsync("host", 2,
            CancellationToken.None);
        Task<SendFriendRequestResult?> crossed = second.SendFriendRequestAsync("guest",
            1, CancellationToken.None);
        held.Dispose();
        SendFriendRequestResult? [] results = await Task.WhenAll(send, crossed);
        Assert.AreSequenceEqual(

            new SendFriendRequestResult?[]
            {
                SendFriendRequestResult.Sent, SendFriendRequestResult.AlreadyPending
            }, results, SequenceOrder.InAnyOrder);
    }

    [TestMethod]
    public async Task SendFriendRequest_CrossedConcurrentRequests_PersistsOnePendingRequestAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext firstContext = database.CreateContext();
        await using AtariGoDbContext secondContext = database.CreateContext();
        using var mutations = new FriendMutationCoordinator();
        using AsyncOperationLease held = await mutations.EnterAsync(CancellationToken.None);
        FriendService first = CreateService(firstContext, mutations);
        FriendService second = CreateService(secondContext, mutations);
        Task<SendFriendRequestResult?> send = first.SendFriendRequestAsync("host", 2,
            CancellationToken.None);
        Task<SendFriendRequestResult?> crossed = second.SendFriendRequestAsync("guest",
            1, CancellationToken.None);
        held.Dispose();
        SendFriendRequestResult? [] results = await Task.WhenAll(send, crossed);
        Assert.AreEqual(1, await firstContext.FriendRequests.CountAsync());
    }

    [TestMethod]
    public async Task RespondToFriendRequest_OtherRecipient_ReturnsNotFoundAcceptedAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        FriendRequestResponseResult? accepted = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, true), CancellationToken.None);
        FriendRequestResponseResult? rejected = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, false), CancellationToken.None);

        Assert.AreEqual(FriendRequestResponseResult.NotFound, accepted);
    }

    [TestMethod]
    public async Task RespondToFriendRequest_OtherRecipient_ReturnsNotFoundRejectedAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        FriendRequestResponseResult? accepted = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, true), CancellationToken.None);
        FriendRequestResponseResult? rejected = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, false), CancellationToken.None);

        Assert.AreEqual(FriendRequestResponseResult.NotFound, rejected);
    }

    [TestMethod]
    public async Task RespondToFriendRequest_OtherRecipient_RejectsFriendshipsCountAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        FriendRequestResponseResult? accepted = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, true), CancellationToken.None);
        FriendRequestResponseResult? rejected = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, false), CancellationToken.None);

        Assert.IsFalse(await context.Friendships.AnyAsync());
    }

    [TestMethod]
    public async Task RespondToFriendRequest_OtherRecipient_HasFourFriendRequestsCountAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        FriendRequestResponseResult? accepted = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, true), CancellationToken.None);
        FriendRequestResponseResult? rejected = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, false), CancellationToken.None);

        Assert.AreEqual(4, await context.FriendRequests.CountAsync());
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
        await using FriendAcceptanceTestDbContext context =
            new FriendAcceptanceTestDbContext(options);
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
    public async Task
    RespondToFriendRequest_SaveFails_PreservesPendingRequestAsync(bool failFriendshipInsert)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
            database.ConnectionString).Options;
        await using FriendAcceptanceTestDbContext context =
            new FriendAcceptanceTestDbContext(options);
        await SeedAcceptanceRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException? failure =
            await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();
        Assert.IsTrue(await verificationContext.FriendRequests.AnyAsync(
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
        await using FriendAcceptanceTestDbContext context =
            new FriendAcceptanceTestDbContext(options);
        await SeedAcceptanceRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException? failure =
            await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();
        Assert.IsFalse(await verificationContext.Friendships.AnyAsync());
    }

    [TestMethod]
    [DataRow(true, false, FriendRequestResponseResult.Accepted)]
    [DataRow(false, false, FriendRequestResponseResult.Rejected)]
    [DataRow(true, true, FriendRequestResponseResult.AlreadyFriends)]
    public async Task RespondToFriendRequest_ValidDecision_PreservesExpectedResultAsync(
        bool accept, bool alreadyFriends, FriendRequestResponseResult expectedResult)
    {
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
        FriendRequestResponseResult? result = await service.RespondToFriendRequestAsync(
            command, CancellationToken.None);

        Assert.AreEqual(expectedResult, result);
    }

    [TestMethod]
    [DataRow(true, false)]
    [DataRow(false, false)]
    [DataRow(true, true)]
    public async Task RespondToFriendRequest_ValidDecision_RemovesOnlyProcessedRequestAsync(
        bool accept, bool alreadyFriends)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        if (alreadyFriends)
        {
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        }
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        RespondToFriendRequestCommand command =
            new RespondToFriendRequestCommand("guest", 1, accept);

        await service.RespondToFriendRequestAsync(command, CancellationToken.None);
        long[] remaining = await context.FriendRequests.OrderBy(request => request.FriendRequestId)
            .Select(request => request.FriendRequestId).ToArrayAsync();

        Assert.AreSequenceEqual(new[] { 2L, 3L, 4L }, remaining);
    }

    [TestMethod]
    [DataRow(true, false, FriendRequestResponseResult.Accepted)]
    [DataRow(false, false, FriendRequestResponseResult.Rejected)]
    [DataRow(true, true, FriendRequestResponseResult.AlreadyFriends)]
    public async Task
    RespondToFriendRequest_ValidDecision_PreservesExpectedFriendshipsCountAsync(
        bool accept, bool alreadyFriends, FriendRequestResponseResult expectedResult)
    {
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
        FriendRequestResponseResult? result = await service.RespondToFriendRequestAsync(
            command, CancellationToken.None);

        Assert.AreEqual(accept, await context.Friendships.AnyAsync());
    }

    [TestMethod]
    [DataRow(999, SendFriendRequestResult.UserNotFound)]
    [DataRow(2, SendFriendRequestResult.AlreadyFriends)]
    [DataRow(3, SendFriendRequestResult.AlreadyPending)]
    public async Task SendFriendRequest_Rejected_ReturnsReasonAsync(
        int recipientUserId, SendFriendRequestResult expected)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        SendFriendRequestResult? result = await service.SendFriendRequestAsync(
            "host", recipientUserId, CancellationToken.None);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow(999, SendFriendRequestResult.UserNotFound)]
    [DataRow(2, SendFriendRequestResult.AlreadyFriends)]
    [DataRow(3, SendFriendRequestResult.AlreadyPending)]
    public async Task SendFriendRequest_Rejected_DoesNotInsertRequestAsync(
        int recipientUserId, SendFriendRequestResult expected)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);

        SendFriendRequestResult? result = await service.SendFriendRequestAsync(
            "host", recipientUserId, CancellationToken.None);

        Assert.AreEqual(4, await context.FriendRequests.CountAsync());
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
            INSERT INTO FriendRequests
                (FriendRequestId, RequesterId, RecipientId, State, RequestedAt)
            VALUES
                (1, 1, 2, 'Pending', '2026-01-01'),
                (2, 3, 2, 'Pending', '2026-01-01'),
                (3, 1, 3, 'Pending', '2026-01-01'),
                (4, 1, 2, 'Rejected', '2026-01-01');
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
                (FriendRequestId, RequesterId, RecipientId, State, RequestedAt)
            VALUES
                (1, 1, 2, 'Pending', '2026-01-01'),
                (2, 3, 2, 'Pending', '2026-01-01'),
                (3, 1, 3, 'Pending', '2026-01-01'),
                (4, 1, 2, 'Rejected', '2026-01-01');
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
            INSERT INTO FriendRequests
                (FriendRequestId, RequesterId, RecipientId, State, RequestedAt)
            VALUES
                (1, 1, 5, 'Pending', '2026-01-01'),
                (2, 6, 1, 'Pending', '2026-01-01'),
                (3, 1, 8, 'Rejected', '2026-01-01');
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
