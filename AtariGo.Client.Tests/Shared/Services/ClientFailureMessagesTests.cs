using System.Globalization;

using Grpc.Core;

using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shared.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class ClientFailureMessagesTests
{
    private const string PrivateSqlDetail = "PRIVATE_SQL_DETAIL";
    private const string PrivateTestMarker = "PRIVATE_TEST_MARKER";
    private const string PrivateAuthDetail = "PRIVATE_AUTH_DETAIL";

    [TestMethod]
    [DataRow("es", false)]
    [DataRow("es", true)]
    [DataRow("en", true)]
    [DataRow("de", true)]
    public void GetGameAccessMessage_SuspendedAccount_ShowsLocalizedReasonAndExpiry(
        string cultureName,
        bool wrapped)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            DateTimeOffset endsAt = new DateTimeOffset(2030, 1, 1, 12, 30, 0, TimeSpan.Zero);
            RpcException rpc = CreateSuspendedAccountException(endsAt);
            Exception failure = wrapped
                ? new ClientRequestException(
                    ClientFailureReason.PermissionDenied,
                    GrpcFailureCodes.AccountSuspended,
                    rpc)
                : rpc;
            string expected = Resources.ResourceManager.GetString(
                    "GameAccess_Err_Suspended",
                    CultureInfo.CurrentUICulture)
                + " "
                + Resources.ResourceManager.GetString(
                    "LoginVerification_Restriction_Inactivity",
                    CultureInfo.CurrentUICulture)
                + " "
                + string.Format(
                    CultureInfo.CurrentUICulture,
                    Resources.ResourceManager.GetString(
                        "GameAccess_Msg_SuspensionUntil",
                        CultureInfo.CurrentUICulture)!,
                    endsAt.ToLocalTime());

            string message = ClientFailureMessages.GetGameAccessMessage(failure);

            Assert.AreEqual(expected, message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    [DataRow("not-a-date")]
    [DataRow("9223372036854775807")]
    public void GetGameAccessMessage_InvalidSuspensionDetails_UsesSafeGeneralMessage(
        string expiry)
    {
        RpcException failure = new RpcException(
            new Status(StatusCode.PermissionDenied, "PRIVATE_DETAIL"),
            new Metadata
            {
                { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended },
                { GrpcFailureCodes.SuspensionCategoryTrailerKey, "PRIVATE_CATEGORY" },
                { GrpcFailureCodes.SuspensionEndsAtTrailerKey, expiry }
            });
        string expected = Resources.ResourceManager.GetString(
            "GameAccess_Err_Suspended",
            CultureInfo.CurrentUICulture)!;

        string message = ClientFailureMessages.GetGameAccessMessage(failure);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_InvalidAccess_UsesGeneralLocalizedText(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            RpcException invalid = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_ACCESS_DETAIL"));
            string expected = Resources.ResourceManager.GetString(
                "Connection_Err_SessionExpired",
                CultureInfo.CurrentUICulture)!;

            string message = ClientFailureMessages.GetMessage(invalid);

            Assert.AreEqual(expected, message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    public void GetReason_RuntimeDatabaseFailure_ReturnsServerUnavailable()
    {
        RpcException failure = CreateServerUnavailableException(
            StatusCode.Unavailable,
            PrivateSqlDetail);

        ClientFailureReason reason = GrpcClientFailures.GetReason(failure);

        Assert.AreEqual(ClientFailureReason.ServerUnavailable, reason);
    }

    [TestMethod]
    public void IsServerFailure_RuntimeDatabaseFailure_ReturnsTrue()
    {
        RpcException failure = CreateServerUnavailableException(
            StatusCode.Unavailable,
            PrivateSqlDetail);

        bool isServerFailure = GrpcClientFailures.IsServerFailure(failure);

        Assert.IsTrue(isServerFailure);
    }

    [TestMethod]
    public void GetMessage_RuntimeDatabaseFailure_UsesGeneralServerMessage()
    {
        RpcException failure = CreateServerUnavailableException(
            StatusCode.Unavailable,
            PrivateSqlDetail);
        string? expected = Resources.ResourceManager.GetString(
            "Server_Err_Unavailable",
            CultureInfo.CurrentUICulture);

        string message = ClientFailureMessages.GetMessage(failure);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    public void GetMessage_RuntimeDatabaseFailure_DoesNotLeakSqlDetail()
    {
        RpcException failure = CreateServerUnavailableException(
            StatusCode.Unavailable,
            PrivateSqlDetail);

        string message = ClientFailureMessages.GetMessage(failure);

        Assert.IsFalse(message.Contains(PrivateSqlDetail, StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetReason_UnexpectedServerFailure_ReturnsServerUnavailable()
    {
        RpcException failure = CreateServerUnavailableException(
            StatusCode.Internal,
            PrivateTestMarker);

        ClientFailureReason reason = GrpcClientFailures.GetReason(failure);

        Assert.AreEqual(ClientFailureReason.ServerUnavailable, reason);
    }

    [TestMethod]
    public void GetMessage_UnexpectedServerFailure_UsesGeneralServerMessage()
    {
        RpcException failure = CreateServerUnavailableException(
            StatusCode.Internal,
            PrivateTestMarker);
        string? expected = Resources.ResourceManager.GetString(
            "Server_Err_Unavailable",
            CultureInfo.CurrentUICulture);

        string message = ClientFailureMessages.GetMessage(failure);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    public void GetMessage_UnexpectedServerFailure_DoesNotLeakMarker()
    {
        RpcException failure = CreateServerUnavailableException(
            StatusCode.Internal,
            PrivateTestMarker);

        string message = ClientFailureMessages.GetMessage(failure);

        Assert.IsFalse(message.Contains(PrivateTestMarker, StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetReason_RevokedCredential_ReturnsCredentialRevoked()
    {
        RpcException failure = CreateRevokedCredentialException();

        ClientFailureReason reason = GrpcClientFailures.GetReason(failure);

        Assert.AreEqual(ClientFailureReason.CredentialRevoked, reason);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_RevokedCredential_UsesSpecificLocalizedReason(string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            RpcException failure = CreateRevokedCredentialException();
            string expected = Resources.ResourceManager.GetString(
                "Connection_Err_CredentialRevoked",
                CultureInfo.CurrentUICulture)!;

            string message = ClientFailureMessages.GetMessage(failure);

            Assert.AreEqual(expected, message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_RevokedCredential_DoesNotLeakAuthDetail(string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            RpcException failure = CreateRevokedCredentialException();

            string message = ClientFailureMessages.GetMessage(failure);

            Assert.IsFalse(message.Contains(PrivateAuthDetail, StringComparison.Ordinal));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "Database_Err_SchemaMissing", "es")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "Database_Err_SchemaMissing", "en")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "Database_Err_SchemaMissing", "de")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "Database_Err_Unavailable", "es")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "Database_Err_Unavailable", "en")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "Database_Err_Unavailable", "de")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "Server_Err_Unavailable", "es")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "Server_Err_Unavailable", "en")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "Server_Err_Unavailable", "de")]
    public void GetMessage_ConfirmedDatabaseFailure_UsesLocalizedSafeMessage(
        string code,
        string key,
        string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            RpcException failure = CreateDatabaseFailureException(code);
            string expected = Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture)!;

            string message = ClientFailureMessages.GetMessage(failure);

            Assert.AreEqual(expected, message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "Database_Err_SchemaMissing", "es")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "Database_Err_SchemaMissing", "en")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "Database_Err_SchemaMissing", "de")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "Database_Err_Unavailable", "es")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "Database_Err_Unavailable", "en")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "Database_Err_Unavailable", "de")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "Server_Err_Unavailable", "es")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "Server_Err_Unavailable", "en")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "Server_Err_Unavailable", "de")]
    public void GetRegistrationMessage_ConfirmedDatabaseFailure_UsesLocalizedSafeMessage(
        string code,
        string key,
        string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            RpcException failure = CreateDatabaseFailureException(code);
            string expected = Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture)!;

            string registrationMessage = ClientFailureMessages.GetRegistrationMessage(failure);

            Assert.AreEqual(expected, registrationMessage);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "es")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "en")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "de")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "es")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "en")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "de")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "es")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "en")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "de")]
    public void GetMessage_ConfirmedDatabaseFailure_DoesNotLeakSqlDetail(
        string code,
        string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            RpcException failure = CreateDatabaseFailureException(code);

            string message = ClientFailureMessages.GetMessage(failure);

            Assert.IsFalse(message.Contains(PrivateSqlDetail, StringComparison.Ordinal));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    public void GetMessage_SpanishDatabaseSchemaMissing_UsesExpectedServerMessage()
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es");
            RpcException failure = CreateDatabaseFailureException(
                GrpcFailureCodes.DatabaseSchemaMissing);

            string message = ClientFailureMessages.GetMessage(failure);

            Assert.AreEqual(
                "No se pudo completar la operación por un problema del servidor. "
                    + "Inténtalo más tarde.",
                message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    [DataRow(StatusCode.Unavailable, false)]
    [DataRow(StatusCode.Unavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, false)]
    public void IsServerFailure_UnconfirmedDatabaseCause_ReturnsFalse(
        StatusCode status,
        bool metadata)
    {
        RpcException failure = CreateUnconfirmedDatabaseException(status, metadata);

        bool databaseFailure = GrpcClientFailures.IsServerFailure(failure);

        Assert.IsFalse(databaseFailure);
    }

    [TestMethod]
    [DataRow(StatusCode.Unavailable, false)]
    [DataRow(StatusCode.Unavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, false)]
    public void GetReason_UnconfirmedDatabaseCause_DoesNotLabelTransportAsDatabaseFailure(
        StatusCode status,
        bool metadata)
    {
        RpcException failure = CreateUnconfirmedDatabaseException(status, metadata);

        ClientFailureReason reason = GrpcClientFailures.GetReason(failure);

        Assert.AreNotEqual(ClientFailureReason.DatabaseSchemaMissing, reason);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.AccountSuspended, "GameAccess_Err_Suspended")]
    [DataRow(GrpcFailureCodes.ParticipantSuspended, "GameAccess_Err_ParticipantSuspended")]
    [DataRow("room-membership-required", "GameAccess_Err_PermissionDenied")]
    public void GetGameAccessMessage_PermissionDenied_UsesExactReason(
        string errorCode,
        string expectedResourceKey)
    {
        Metadata trailers = new Metadata { { GrpcFailureCodes.TrailerKey, errorCode } };
        RpcException failure = new RpcException(
            new Status(StatusCode.PermissionDenied, "Transport detail"),
            trailers);
        string expected = Resources.ResourceManager.GetString(
            expectedResourceKey,
            CultureInfo.CurrentUICulture)!;

        string message = ClientFailureMessages.GetGameAccessMessage(failure);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    public void GetRoomJoinMessage_UnrelatedPermissionDenied_UsesGenericMessage()
    {
        RpcException failure = new RpcException(
            new Status(StatusCode.PermissionDenied, "Room membership is required."));
        string expected = Resources.ResourceManager.GetString(
            "GameAccess_Err_PermissionDenied",
            CultureInfo.CurrentUICulture)!;

        string message = ClientFailureMessages.GetRoomJoinMessage(failure);

        Assert.AreEqual(expected, message);
    }

    private static RpcException CreateSuspendedAccountException(DateTimeOffset endsAt)
    {
        return new RpcException(
            new Status(StatusCode.PermissionDenied, "PRIVATE_DETAIL"),
            new Metadata
            {
                { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended },
                { GrpcFailureCodes.SuspensionCategoryTrailerKey, "Inactivity" },
                {
                    GrpcFailureCodes.SuspensionEndsAtTrailerKey,
                    endsAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)
                }
            });
    }

    private static RpcException CreateServerUnavailableException(
        StatusCode statusCode,
        string detail)
    {
        return new RpcException(
            new Status(statusCode, detail),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } });
    }

    private static RpcException CreateRevokedCredentialException()
    {
        return new RpcException(
            new Status(StatusCode.Unauthenticated, PrivateAuthDetail),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked } });
    }

    private static RpcException CreateDatabaseFailureException(string code)
    {
        return new RpcException(
            new Status(StatusCode.FailedPrecondition, PrivateSqlDetail),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
    }

    private static RpcException CreateUnconfirmedDatabaseException(
        StatusCode status,
        bool metadata)
    {
        Metadata trailers = new Metadata();
        if (metadata)
        {
            trailers.Add(GrpcFailureCodes.TrailerKey, GrpcFailureCodes.DatabaseSchemaMissing);
        }
        return new RpcException(
            new Status(status, GrpcFailureCodes.DatabaseSchemaMissing),
            trailers);
    }
}