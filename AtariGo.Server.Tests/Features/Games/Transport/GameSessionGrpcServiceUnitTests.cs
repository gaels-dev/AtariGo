using Microsoft.Extensions.Logging;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed partial class GameSessionGrpcServiceUnitTests
{
    private const int InvalidCredentialLength = 45;
    private const string ForwardedAddress = "203.0.113.5";

    [TestMethod]
    [DataRow("missing")]
    [DataRow("duplicate-user")]
    [DataRow("duplicate-guest")]
    [DataRow("mixed")]
    [DataRow("empty")]
    [DataRow("empty-guest")]
    [DataRow("scheme")]
    [DataRow("spaces")]
    [DataRow("control")]
    [DataRow("nonAscii")]
    [DataRow("oversized")]
    [DataRow("combined")]
    public async Task Connect_InvalidHeaders_ReturnsUnauthenticatedAsync(string scenario)
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, scenario);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow("missing", "registered credential is missing")]
    [DataRow("duplicate-user", "more than once")]
    [DataRow("duplicate-guest", "more than once")]
    [DataRow("mixed", "supplied together")]
    [DataRow("empty", "credential is empty")]
    [DataRow("empty-guest", "credential is empty")]
    [DataRow("scheme", "scheme is not Bearer")]
    [DataRow("spaces", "prohibited characters")]
    [DataRow("control", "prohibited characters")]
    [DataRow("nonAscii", "prohibited characters")]
    [DataRow("oversized", "permitted length")]
    [DataRow("combined", "combined values")]
    public async Task Connect_InvalidHeaders_LogsRejectionReasonAsync(
        string scenario, string expectedReason)
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, scenario);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.Contains(expectedReason, test.Logs.Entries.Single().Message);
    }

    [TestMethod]
    public async Task Connect_InvalidHeaders_ReturnsSafeMessageAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, "mixed");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual("The access could not be validated. Sign in again.",
            failure?.Status.Detail);
    }

    [TestMethod]
    public async Task Connect_InvalidHeaders_ReturnsNoTrailersAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, "mixed");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual(0, failure?.Trailers.Count);
    }

    [TestMethod]
    public async Task Connect_InvalidHeaders_LogsWarningAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, "mixed");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual(LogLevel.Warning, test.Logs.Entries.Single().Level);
    }

    [TestMethod]
    public async Task Connect_InvalidHeaders_LogsOperationAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, "mixed");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.Contains("GameSession.Connect", test.Logs.Entries.Single().Message);
    }

    [TestMethod]
    public async Task Connect_InvalidHeaders_LogsPeerAddressAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, "mixed");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.Contains(GameSessionAdmissionTestContext.PeerAddress,
            test.Logs.Entries.Single().Message);
    }

    [TestMethod]
    public async Task Connect_InvalidHeaders_IgnoresForwardedAddressAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, "mixed");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.DoesNotContain(ForwardedAddress, test.Logs.Entries.Single().Message);
    }

    [TestMethod]
    public async Task Connect_InvalidHeaders_OmitsCredentialsFromLogsAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, "mixed");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.DoesNotContain("PRIVATE_TOKEN_MARKER", test.Logs.Entries.Single().Message);
    }

    [TestMethod]
    public async Task Connect_InvalidHeaders_DoesNotLogExceptionAsync()
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        SetInvalidAuthenticationHeaders(test.Call.RequestHeaders, "mixed");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.IsNull(test.Logs.Entries.Single().Exception);
    }

    [TestMethod]
    [DataRow("authorization", "Bearer expired")]
    [DataRow("x-guest-credential", "not-a-credential")]
    public async Task Connect_UnknownCredential_ReturnsUnauthenticatedAsync(
        string header, string credential)
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        test.Call.RequestHeaders.Clear();
        test.Call.RequestHeaders.Add(header, credential);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(test.Transport, test.Transport, test.Call));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow("empty")]
    [DataRow("chat")]
    [DataRow("zero")]
    [DataRow("negative")]
    public async Task Connect_InvalidInitialEvent_ReturnsInvalidArgumentAsync(string scenario)
    {
        using GameSessionAdmissionTestContext test = new GameSessionAdmissionTestContext();
        GameSessionAdmissionTransport transport = new GameSessionAdmissionTransport(
            CreateInitialEvent(scenario));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            test.Service.Connect(transport, transport, test.Call));

        Assert.AreEqual(StatusCode.InvalidArgument, failure?.StatusCode);
    }

    private static GameSessionClientEvent? CreateInitialEvent(string scenario)
    {
        return scenario switch
        {
            "empty" => null,
            "chat" => new GameSessionClientEvent
            {
                SendChatMessage = new SendChatMessage { Text = "Hello" }
            },
            "zero" => new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 0 } },
            "negative" => new GameSessionClientEvent { JoinGame = new JoinGame { GameId = -1 } },
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
    }

    private static void SetInvalidAuthenticationHeaders(Metadata headers, string scenario)
    {
        headers.Clear();
        headers.Add("x-forwarded-for", ForwardedAddress);
        if (scenario == "missing")
        {
            return;
        }
        if (scenario is "duplicate-user" or "duplicate-guest")
        {
            string key = scenario == "duplicate-user" ? "authorization" : "x-guest-credential";
            string value = scenario == "duplicate-user"
                ? "Bearer PRIVATE_TOKEN_MARKER" : "PRIVATE_TOKEN_MARKER";
            headers.Add(key, value);
            headers.Add(key, value);
            return;
        }
        if (scenario == "mixed")
        {
            headers.Add("authorization", "Bearer PRIVATE_TOKEN_MARKER");
            headers.Add("x-guest-credential", "PRIVATE_TOKEN_MARKER");
            return;
        }
        var values = new Dictionary<string, string>
        {
            ["empty"] = "Bearer ", ["empty-guest"] = "",
            ["scheme"] = "Basic PRIVATE_TOKEN_MARKER",
            ["spaces"] = "Bearer PRIVATE_TOKEN_MARKER X",
            ["control"] = "Bearer PRIVATE_TOKEN_MARKER\t",
            ["nonAscii"] = "Bearer PRIVATE_TOKEN_MARKERé",
            ["oversized"] = "Bearer " + new string('A', InvalidCredentialLength),
            ["combined"] = "Bearer PRIVATE_TOKEN_MARKER,PRIVATE_TOKEN_MARKER"
        };
        headers.Add(scenario == "empty-guest" ? "x-guest-credential" : "authorization",
            values[scenario]);
    }
}
