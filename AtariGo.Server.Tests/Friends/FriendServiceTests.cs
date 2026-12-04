using Microsoft.EntityFrameworkCore;
using AtariGo.Server.Concurrency;
using AtariGo.Server.Application.Friends;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Application.Social;
using AtariGo.Server.Data;
using AtariGo.Server.Tests.Rooms;

namespace AtariGo.Server.Tests.Friends;
[TestClass]
[TestCategory("Integration")]
public sealed class FriendServiceTests
{
    [TestMethod]
    [DataRow("HasResults")]
    [DataRow("HasRequesterResults")]
    public async Task SearchUsers_ValidQuery_ProvidesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, object?>();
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
        observations["HasResults"] = results;
        _ = results!.Select(account => account.UserName).ToArray();
        observations["HasRequesterResults"] = requesterResults;
        object? actualObservation = observations[observationName];
        Assert.IsNotNull(actualObservation);
    }


    [TestMethod]
    public async Task SearchUsers_ValidQuery_MatchesAccountAccountUserNameToArrayAsync()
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
        CollectionAssert.AreEqual(
            new[] { "Alfred", "Alina" },
            results!.Select(account => account.UserName).ToArray());
    }


    [TestMethod]
    public async Task SearchUsers_ValidQuery_IsEmptyRequesterResultsAsync()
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
        _ = results!.Select(account => account.UserName).ToArray();
        Assert.IsEmpty(requesterResults!);
    }


    [TestMethod]
    public async Task SearchUsers_MoreThanMaximumMatches_HasResultsAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchResultLimitAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host",
            "Player",
            CancellationToken.None);
        Assert.IsNotNull(results);
    }


    [TestMethod]
    public async Task SearchUsers_MoreThanMaximumMatches_HasCountAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchResultLimitAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host",
            "Player",
            CancellationToken.None);
        Assert.HasCount(20, results!);
    }


    [TestMethod]
    [DataRow("MatchesResultsUserName")]
    [DataRow("MatchesResultsUserName2")]
    public async Task SearchUsers_MoreThanMaximumMatches_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedSearchResultLimitAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "host",
            "Player",
            CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultsUserName" => ((object? )("Player00"), (object? )(results![0].UserName)),
            "MatchesResultsUserName2" => (
                (object? )("Player19"),
                (object? )(results![^1].UserName)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SearchUsers_InvalidSession_ReturnsNullAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        IReadOnlyList<FriendCandidateEntry>? results = await service.SearchUsersAsync(
            "invalid",
            "Al",
            CancellationToken.None);
        Assert.IsNull(results);
    }


    [TestMethod]
    [DataRow("A")]
    [DataRow("ThisQueryIsTooLong")]
    [DataRow("  ")]
    public async Task SearchUsers_QueryOutsideAllowedLength_ThrowsArgumentExceptionAsync(
        string query)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => service.SearchUsersAsync("host", query, CancellationToken.None));
    }


    [TestMethod]
    [DataRow("HasCount")]
    [DataRow("HasCount2")]
    public async Task ListFriendRequestsBySender_MultipleSenders_HasCountExpectedValuesAsync(
        string observationName)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        SentFriendRequestsPage? first = await service.ListFriendRequestsBySenderAsync(
            "host",
            new SentFriendRequestsQuery(1, 0),
            CancellationToken.None);
        SentFriendRequestsPage? second = await service.ListFriendRequestsBySenderAsync(
            "host",
            new SentFriendRequestsQuery(1, first!.NextRequestId!.Value),
            CancellationToken.None);
        (int expectedObservation, int actualObservation) = observationName switch
        {
            "HasCount" => (1, System.Linq.Enumerable.Count(first.Requests)),
            "HasCount2" => (1, System.Linq.Enumerable.Count(second!.Requests)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesFirstRequestsRequestId")]
    [DataRow("MatchesFirstRequestsRecipientUserName")]
    [DataRow("MatchesSecondRequestsRequestId")]
    public async Task ListFriendRequestsBySender_MultipleSenders_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        SentFriendRequestsPage? first = await service.ListFriendRequestsBySenderAsync(
            "host",
            new SentFriendRequestsQuery(1, 0),
            CancellationToken.None);
        SentFriendRequestsPage? second = await service.ListFriendRequestsBySenderAsync(
            "host",
            new SentFriendRequestsQuery(1, first!.NextRequestId!.Value),
            CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesFirstRequestsRequestId" => (
                (object? )(1L),
                (object? )(first.Requests[0].RequestId)),
            "MatchesFirstRequestsRecipientUserName" => (
                (object? )("GuestPlayer"),
                (object? )(first.Requests[0].RecipientUserName)),
            "MatchesSecondRequestsRequestId" => (
                (object? )(3L),
                (object? )(second!.Requests[0].RequestId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ListFriendRequestsBySender_MultipleSenders_OmitsSecondNextRequestIdAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        SentFriendRequestsPage? first = await service.ListFriendRequestsBySenderAsync(
            "host",
            new SentFriendRequestsQuery(1, 0),
            CancellationToken.None);
        SentFriendRequestsPage? second = await service.ListFriendRequestsBySenderAsync(
            "host",
            new SentFriendRequestsQuery(1, first!.NextRequestId!.Value),
            CancellationToken.None);
        Assert.IsNull(second!.NextRequestId);
    }


    [TestMethod]
    [DataRow("MatchesUnauthorized")]
    [DataRow("MatchesCancelled")]
    [DataRow("MatchesRepeated")]
    public async Task CancelFriendRequest_OtherSenderAndRetry_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other",
            1,
            CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host",
            1,
            CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host",
            1,
            CancellationToken.None);
        observations["MatchesUnauthorized"] = (
            (object? )(global::AtariGo.Server.Application.Friends.CancelFriendRequestResult? )(CancelFriendRequestResult.NoLongerPending),
            (object? )(unauthorized));
        observations["MatchesCancelled"] = (
            (object? )(global::AtariGo.Server.Application.Friends.CancelFriendRequestResult? )(CancelFriendRequestResult.Cancelled),
            (object? )(cancelled));
        observations["MatchesRepeated"] = (
            (object? )(global::AtariGo.Server.Application.Friends.CancelFriendRequestResult? )(CancelFriendRequestResult.NoLongerPending),
            (object? )(repeated));
        _ = await context.FriendRequests.AnyAsync(request => request.FriendRequestId == 1);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task CancelFriendRequest_OtherSenderAndRetry_AcceptsStillPendingAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other",
            1,
            CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host",
            1,
            CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host",
            1,
            CancellationToken.None);
        Assert.IsTrue(stillPending);
        _ = await context.FriendRequests.AnyAsync(request => request.FriendRequestId == 1);
    }


    [TestMethod]
    public async Task
        CancelFriendRequest_OtherSenderAndRetry_RejectsAnyAsyncRequestRequestFriendRequestIdAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        CancelFriendRequestResult? unauthorized = await service.CancelFriendRequestAsync(
            "other",
            1,
            CancellationToken.None);
        bool stillPending = await context.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "host",
            1,
            CancellationToken.None);
        CancelFriendRequestResult? repeated = await service.CancelFriendRequestAsync(
            "host",
            1,
            CancellationToken.None);
        Assert.IsFalse(
            await context.FriendRequests.AnyAsync(request => request.FriendRequestId == 1));
    }


    [TestMethod]
    [DataRow(true, "MatchesCancel")]
    [DataRow(false, "MatchesCancel")]
    [DataRow(true, "MatchesAccept")]
    [DataRow(false, "MatchesAccept")]
    [DataRow(true, "MatchesSenderContextFriendshipsAnyAsync")]
    [DataRow(false, "MatchesSenderContextFriendshipsAnyAsync")]
    public async Task CancelAndAccept_CompetingRequests_MatchesExpectedValuesAsync(
        bool cancelFirst,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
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
        observations["MatchesCancel"] = (
            (object? )(global::AtariGo.Server.Application.Friends.CancelFriendRequestResult? )(cancelFirst ? CancelFriendRequestResult.Cancelled : CancelFriendRequestResult.NoLongerPending),
            (object? )(await cancel));
        observations["MatchesAccept"] = (
            (object? )(global::AtariGo.Server.Application.Friends.FriendRequestResponseResult? )(cancelFirst ? FriendRequestResponseResult.NotFound : FriendRequestResponseResult.Accepted),
            (object? )(await accept));
        observations["MatchesSenderContextFriendshipsAnyAsync"] = (
            (object? )(!cancelFirst),
            (object? )(await senderContext.Friendships.AnyAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SendFriendRequest_CrossedConcurrentRequests_AreEquivalentResultsAsync()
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
        CollectionAssert.AreEquivalent(
            new SendFriendRequestResult? [] {
                SendFriendRequestResult.Sent,
                SendFriendRequestResult.AlreadyPending },
            results);
        _ = await firstContext.FriendRequests.CountAsync();
    }


    [TestMethod]
    public async Task
        SendFriendRequest_CrossedConcurrentRequests_MatchesFirstContextFriendRequestsCountAsyncAsync()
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
    [DataRow("OmitsPage")]
    [DataRow("OmitsCancelled")]
    public async Task Requests_InvalidSession_OmitsExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        SentFriendRequestsPage? page = await service.ListFriendRequestsBySenderAsync(
            "invalid",
            new SentFriendRequestsQuery(20, 0),
            CancellationToken.None);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "invalid",
            1,
            CancellationToken.None);
        observations["OmitsPage"] = page;
        observations["OmitsCancelled"] = cancelled;
        _ = await context.FriendRequests.CountAsync();
        object? actualObservation = observations[observationName];
        Assert.IsNull(actualObservation);
    }


    [TestMethod]
    public async Task Requests_InvalidSession_MatchesContextFriendRequestsCountAsyncAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        SentFriendRequestsPage? page = await service.ListFriendRequestsBySenderAsync(
            "invalid",
            new SentFriendRequestsQuery(20, 0),
            CancellationToken.None);
        CancelFriendRequestResult? cancelled = await service.CancelFriendRequestAsync(
            "invalid",
            1,
            CancellationToken.None);
        Assert.AreEqual(4, await context.FriendRequests.CountAsync());
    }


    [TestMethod]
    [DataRow("MatchesAccepted")]
    [DataRow("MatchesRejected")]
    [DataRow("MatchesContextFriendRequestsCountAsync")]
    public async Task RespondToFriendRequest_OtherRecipient_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        FriendRequestResponseResult? accepted = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, true),
            CancellationToken.None);
        FriendRequestResponseResult? rejected = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, false),
            CancellationToken.None);
        observations["MatchesAccepted"] = (
            (object? )(global::AtariGo.Server.Application.Friends.FriendRequestResponseResult? )(FriendRequestResponseResult.NotFound),
            (object? )(accepted));
        observations["MatchesRejected"] = (
            (object? )(global::AtariGo.Server.Application.Friends.FriendRequestResponseResult? )(FriendRequestResponseResult.NotFound),
            (object? )(rejected));
        _ = await context.Friendships.AnyAsync();
        observations["MatchesContextFriendRequestsCountAsync"] = (
            (object? )(4),
            (object? )(await context.FriendRequests.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task RespondToFriendRequest_OtherRecipient_RejectsContextFriendshipsAnyAsyncAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        FriendRequestResponseResult? accepted = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, true),
            CancellationToken.None);
        FriendRequestResponseResult? rejected = await service.RespondToFriendRequestAsync(
            new RespondToFriendRequestCommand("other", 1, false),
            CancellationToken.None);
        Assert.IsFalse(await context.Friendships.AnyAsync());
        _ = await context.FriendRequests.CountAsync();
    }


    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    public async Task
        RespondToFriendRequest_InvalidIdentifier_ThrowsExactlyAsyncRespondToFriendRequestAsyncCommandCancellationTAsync(
        long requestId)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", requestId, true);
        ArgumentOutOfRangeException failure = await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        _ = await context.FriendRequests.CountAsync();
        _ = await context.Friendships.AnyAsync();
    }


    [TestMethod]
    [DataRow(0L, "MatchesFailureActualValue")]
    [DataRow(-1L, "MatchesFailureActualValue")]
    [DataRow(0L, "MatchesContextFriendRequestsCountAsync")]
    [DataRow(-1L, "MatchesContextFriendRequestsCountAsync")]
    public async Task RespondToFriendRequest_InvalidIdentifier_MatchesExpectedValuesAsync(
        long requestId,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", requestId, true);
        ArgumentOutOfRangeException failure = await ExceptionRecorder.RecordAsync<ArgumentOutOfRangeException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        observations["MatchesFailureActualValue"] = (
            (object? )(requestId),
            (object? )(failure.ActualValue));
        observations["MatchesContextFriendRequestsCountAsync"] = (
            (object? )(4),
            (object? )(await context.FriendRequests.CountAsync()));
        _ = await context.Friendships.AnyAsync();
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    public async Task
        RespondToFriendRequest_InvalidIdentifier_RejectsContextFriendshipsAnyAsyncAsync(
        long requestId)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", requestId, true);
        ArgumentOutOfRangeException failure = await ExceptionRecorder.RecordAsync<ArgumentOutOfRangeException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        _ = await context.FriendRequests.CountAsync();
        Assert.IsFalse(await context.Friendships.AnyAsync());
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
        RespondToFriendRequest_SaveFails_ThrowsExactlyAsyncRespondToFriendRequestAsyncCommandCancellationTAsync(
        bool failFriendshipInsert)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException failure = await Assert.ThrowsExactlyAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();
        _ = await verificationContext.FriendRequests.CountAsync();
        _ = await verificationContext.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1 && request.State == "Pending");
        _ = await verificationContext.Friendships.AnyAsync();
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RespondToFriendRequest_SaveFails_HasFailureInnerExceptionAsync(
        bool failFriendshipInsert)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException failure = await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        Assert.IsNotNull(failure.InnerException);
        await using AtariGoDbContext verificationContext = database.CreateContext();
        _ = await verificationContext.FriendRequests.CountAsync();
        _ = await verificationContext.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1 && request.State == "Pending");
        _ = await verificationContext.Friendships.AnyAsync();
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task RespondToFriendRequest_SaveFails_ContainsFailureInnerExceptionMessageAsync(
        bool failFriendshipInsert)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException failure = await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        StringAssert.Contains(failure.InnerException!.Message, "rejected by the test.");
        await using AtariGoDbContext verificationContext = database.CreateContext();
        _ = await verificationContext.FriendRequests.CountAsync();
        _ = await verificationContext.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1 && request.State == "Pending");
        _ = await verificationContext.Friendships.AnyAsync();
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
        RespondToFriendRequest_SaveFails_MatchesVerificationContextFriendRequestsCountAsyncAsync(
        bool failFriendshipInsert)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException failure = await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();
        Assert.AreEqual(4, await verificationContext.FriendRequests.CountAsync());
        _ = await verificationContext.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1 && request.State == "Pending");
        _ = await verificationContext.Friendships.AnyAsync();
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
        RespondToFriendRequest_SaveFails_AcceptsFriendRequestIdRequestStatePendingAsync(
        bool failFriendshipInsert)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException failure = await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();
        _ = await verificationContext.FriendRequests.CountAsync();
        Assert.IsTrue(
            await verificationContext.FriendRequests.AnyAsync(
                request => request.FriendRequestId == 1 && request.State == "Pending"));
        _ = await verificationContext.Friendships.AnyAsync();
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task
        RespondToFriendRequest_SaveFails_RejectsVerificationContextFriendshipsAnyAsyncAsync(
        bool failFriendshipInsert)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await InstallAcceptanceFailureAsync(context, failFriendshipInsert);
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        var command = new RespondToFriendRequestCommand("guest", 1, true);
        DbUpdateException failure = await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => service.RespondToFriendRequestAsync(command, CancellationToken.None));
        await using AtariGoDbContext verificationContext = database.CreateContext();
        _ = await verificationContext.FriendRequests.CountAsync();
        _ = await verificationContext.FriendRequests.AnyAsync(
            request => request.FriendRequestId == 1 && request.State == "Pending");
        Assert.IsFalse(await verificationContext.Friendships.AnyAsync());
    }


    [TestMethod]
    [DataRow(true, false, FriendRequestResponseResult.Accepted)]
    [DataRow(false, false, FriendRequestResponseResult.Rejected)]
    [DataRow(true, true, FriendRequestResponseResult.AlreadyFriends)]
    public async Task RespondToFriendRequest_ValidDecision_MatchesResultAsync(
        bool accept,
        bool alreadyFriends,
        FriendRequestResponseResult expectedResult)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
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
            command,
            CancellationToken.None);
        {
            expectedObservation = (object? )(global::AtariGo.Server.Application.Friends.FriendRequestResponseResult? )(expectedResult);
            actualObservation = (object? )(result);
        }

        _ = await context.FriendRequests.AnyAsync(request => request.FriendRequestId == 1);
        {
            _ = await context.FriendRequests.CountAsync();
        }

        {
            _ = await context.Friendships.AnyAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, false, FriendRequestResponseResult.Accepted)]
    [DataRow(false, false, FriendRequestResponseResult.Rejected)]
    [DataRow(true, true, FriendRequestResponseResult.AlreadyFriends)]
    public async Task
        RespondToFriendRequest_ValidDecision_MatchesContextFriendRequestsCountAsyncAsync(
        bool accept,
        bool alreadyFriends,
        FriendRequestResponseResult expectedResult)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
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
            command,
            CancellationToken.None);
        _ = await context.FriendRequests.AnyAsync(request => request.FriendRequestId == 1);
        {
            expectedObservation = (object? )(3);
            actualObservation = (object? )(await context.FriendRequests.CountAsync());
        }

        {
            _ = await context.Friendships.AnyAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, false, FriendRequestResponseResult.Accepted)]
    [DataRow(false, false, FriendRequestResponseResult.Rejected)]
    [DataRow(true, true, FriendRequestResponseResult.AlreadyFriends)]
    public async Task RespondToFriendRequest_ValidDecision_MatchesContextFriendshipsAnyAsyncAsync(
        bool accept,
        bool alreadyFriends,
        FriendRequestResponseResult expectedResult)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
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
            command,
            CancellationToken.None);
        _ = await context.FriendRequests.AnyAsync(request => request.FriendRequestId == 1);
        {
            _ = await context.FriendRequests.CountAsync();
        }

        {
            expectedObservation = (object? )(accept);
            actualObservation = (object? )(await context.Friendships.AnyAsync());
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, false, FriendRequestResponseResult.Accepted)]
    [DataRow(false, false, FriendRequestResponseResult.Rejected)]
    [DataRow(true, true, FriendRequestResponseResult.AlreadyFriends)]
    public async Task
        RespondToFriendRequest_ValidDecision_RejectsAnyAsyncRequestRequestFriendRequestIdAsync(
        bool accept,
        bool alreadyFriends,
        FriendRequestResponseResult expectedResult)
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
            command,
            CancellationToken.None);
        Assert.IsFalse(
            await context.FriendRequests.AnyAsync(request => request.FriendRequestId == 1));
        _ = await context.FriendRequests.CountAsync();
        _ = await context.Friendships.AnyAsync();
    }


    [TestMethod]
    [DataRow(1, SendFriendRequestResult.CannotRequestSelf, "MatchesResult")]
    [DataRow(999, SendFriendRequestResult.UserNotFound, "MatchesResult")]
    [DataRow(2, SendFriendRequestResult.AlreadyFriends, "MatchesResult")]
    [DataRow(3, SendFriendRequestResult.AlreadyPending, "MatchesResult")]
    [DataRow(
        1,
        SendFriendRequestResult.CannotRequestSelf,
        "MatchesContextFriendRequestsCountAsync")]
    [DataRow(999, SendFriendRequestResult.UserNotFound, "MatchesContextFriendRequestsCountAsync")]
    [DataRow(2, SendFriendRequestResult.AlreadyFriends, "MatchesContextFriendRequestsCountAsync")]
    [DataRow(3, SendFriendRequestResult.AlreadyPending, "MatchesContextFriendRequestsCountAsync")]
    [DataRow(1, SendFriendRequestResult.CannotRequestSelf, "MatchesContextFriendshipsCountAsync")]
    [DataRow(999, SendFriendRequestResult.UserNotFound, "MatchesContextFriendshipsCountAsync")]
    [DataRow(2, SendFriendRequestResult.AlreadyFriends, "MatchesContextFriendshipsCountAsync")]
    [DataRow(3, SendFriendRequestResult.AlreadyPending, "MatchesContextFriendshipsCountAsync")]
    public async Task SendFriendRequest_Rejected_MatchesExpectedValuesAsync(
        int recipientUserId,
        SendFriendRequestResult expectedResult,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedRequestsAsync(context);
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using var mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, mutations);
        SendFriendRequestResult? result = await service.SendFriendRequestAsync(
            "host",
            recipientUserId,
            CancellationToken.None);
        observations["MatchesResult"] = (
            (object? )(global::AtariGo.Server.Application.Friends.SendFriendRequestResult? )(expectedResult),
            (object? )(result));
        observations["MatchesContextFriendRequestsCountAsync"] = (
            (object? )(4),
            (object? )(await context.FriendRequests.CountAsync()));
        observations["MatchesContextFriendshipsCountAsync"] = (
            (object? )(1),
            (object? )(await context.Friendships.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static FriendService CreateService(
        AtariGoDbContext context,
        FriendMutationCoordinator mutations)
    {
        return new FriendService(
            context,
            new TestRoomSessionService(),
            new SessionConnectionRegistry(),
            TimeProvider.System,
            mutations);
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


    private static Task<int> InstallAcceptanceFailureAsync(
        AtariGoDbContext context,
        bool failFriendshipInsert)
    {
        string triggerSql = failFriendshipInsert ? """
            CREATE TRIGGER RejectFriendshipInsert BEFORE INSERT ON Friendships
            BEGIN
                SELECT RAISE(ABORT, 'Friendship insert rejected by the test.');
            END;
            """ : """
            CREATE TRIGGER RejectRequestDeletion BEFORE DELETE ON FriendRequests
            BEGIN
                SELECT RAISE(ABORT, 'Request deletion rejected by the test.');
            END;
            """;
        return context.Database.ExecuteSqlRawAsync(triggerSql);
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