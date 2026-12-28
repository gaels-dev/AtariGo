using System.Globalization;

using Grpc.Core;

using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Properties;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shared.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class ClientFailureMessagesTests
{
    [TestMethod]
    [DataRow("es", false)]
    [DataRow("es", true)]
    [DataRow("en", true)]
    [DataRow("de", true)]
    public void GetGameAccessMessage_SuspendedAccount_ShowsLocalizedReasonAndExpiry(
        string cultureName, bool wrapped)
    {
        // Arrange
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            DateTimeOffset endsAt = new DateTimeOffset(2030, 1, 1, 12, 30, 0, TimeSpan.Zero);
            var rpc = new RpcException(new Status(StatusCode.PermissionDenied, "PRIVATE_DETAIL"),
                new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended },
                    { GrpcFailureCodes.SuspensionCategoryTrailerKey, "Inactivity" },
                    { GrpcFailureCodes.SuspensionEndsAtTrailerKey,
                        endsAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture) }
                });
            Exception failure = rpc;
            if (wrapped)
            {
                failure = new ClientRequestException(ClientFailureReason.PermissionDenied,
                    GrpcFailureCodes.AccountSuspended, rpc);
            }
            string expected = Resources.ResourceManager.GetString("GameAccess_Err_Suspended",
                CultureInfo.CurrentUICulture) + " " + Resources.ResourceManager.GetString(
                    "LoginVerification_Restriction_Inactivity", CultureInfo.CurrentUICulture)
                + " " + string.Format(CultureInfo.CurrentUICulture,
                    Resources.ResourceManager.GetString("GameAccess_Msg_SuspensionUntil",
                        CultureInfo.CurrentUICulture)!, endsAt.ToLocalTime());

            // Act
            string message = ClientFailureMessages.GetGameAccessMessage(failure);

            // Assert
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
    public void GetGameAccessMessage_InvalidSuspensionDetails_UsesSafeGeneralMessage(string expiry)
    {
        // Arrange
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "PRIVATE_DETAIL"),
            new Metadata
            {
                { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended },
                { GrpcFailureCodes.SuspensionCategoryTrailerKey, "PRIVATE_CATEGORY" },
                { GrpcFailureCodes.SuspensionEndsAtTrailerKey, expiry }
            });
        string expected = Resources.ResourceManager.GetString("GameAccess_Err_Suspended",
            CultureInfo.CurrentUICulture)!;

        // Act
        string message = ClientFailureMessages.GetGameAccessMessage(failure);

        // Assert
        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_InvalidAccess_UsesGeneralLocalizedText(string culture)
    {
        // Arrange
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var invalid = new RpcException(new Status(StatusCode.Unauthenticated,
                "PRIVATE_ACCESS_DETAIL"));
            string expected = Resources.ResourceManager.GetString(
                "Connection_Err_SessionExpired", CultureInfo.CurrentUICulture)!;

            // Act
            string message = ClientFailureMessages.GetMessage(invalid);

            // Assert
            Assert.AreEqual(expected, message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    public void GetMessage_RuntimeDatabaseFailure_UsesGeneralServerMessage()
    {
        var failure = new RpcException(new Status(StatusCode.Unavailable, "PRIVATE_SQL_DETAIL"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } });
        Assert.AreEqual(ClientFailureReason.ServerUnavailable,
            GrpcClientFailures.GetReason(failure));
        Assert.IsTrue(GrpcClientFailures.IsServerFailure(failure));
        Assert.AreEqual(Resources.ResourceManager.GetString("Server_Err_Unavailable",
                CultureInfo.CurrentUICulture),
            ClientFailureMessages.GetMessage(failure));
        Assert.IsFalse(ClientFailureMessages.GetMessage(failure).Contains("PRIVATE_SQL_DETAIL",
            StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetMessage_UnexpectedServerFailure_UsesGeneralServerMessage()
    {
        // Arrange
        var failure = new RpcException(new Status(StatusCode.Internal, "PRIVATE_TEST_MARKER"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } });

        // Act
        string message = ClientFailureMessages.GetMessage(failure);

        // Assert
        Assert.AreEqual(ClientFailureReason.ServerUnavailable,
            GrpcClientFailures.GetReason(failure));
        Assert.AreEqual(Resources.ResourceManager.GetString("Server_Err_Unavailable",
            CultureInfo.CurrentUICulture), message);
        Assert.IsFalse(message.Contains("PRIVATE_TEST_MARKER", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_RevokedCredential_UsesSpecificLocalizedReason(string cultureName)
    {
        // Arrange
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(new Status(StatusCode.Unauthenticated,
                "PRIVATE_AUTH_DETAIL"), new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked }
                });
            string expected = Resources.ResourceManager.GetString(
                "Connection_Err_CredentialRevoked", CultureInfo.CurrentUICulture)!;

            // Act
            string message = ClientFailureMessages.GetMessage(failure);

            // Assert
            Assert.AreEqual(ClientFailureReason.CredentialRevoked,
                GrpcClientFailures.GetReason(failure));
            Assert.AreEqual(expected, message);
            Assert.IsFalse(message.Contains("PRIVATE_AUTH_DETAIL", StringComparison.Ordinal));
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
        string code, string key, string cultureName)
    {
        // Arrange
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(new Status(StatusCode.FailedPrecondition,
                "PRIVATE_SQL_DETAIL"), new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            string? expected = Resources.ResourceManager.GetString(key,
                CultureInfo.CurrentUICulture);

            // Act
            string message = ClientFailureMessages.GetMessage(failure);
            string registrationMessage = ClientFailureMessages.GetRegistrationMessage(failure);

            // Assert
            Assert.IsNotNull(expected);
            Assert.AreEqual(expected, message);
            Assert.AreEqual(expected, registrationMessage);
            Assert.IsFalse(message.Contains("PRIVATE_SQL_DETAIL", StringComparison.Ordinal));
            if (cultureName == "es" && code == GrpcFailureCodes.DatabaseSchemaMissing)
            {
                Assert.AreEqual("No se pudo completar la operación por un problema del servidor. "
                    + "Inténtalo más tarde.", message);
            }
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
    public void GetReason_UnconfirmedDatabaseCause_DoesNotLabelTransportAsDatabaseFailure(
        StatusCode status, bool metadata)
    {
        // Arrange
        var trailers = new Metadata();
        if (metadata)
        {
            trailers.Add(GrpcFailureCodes.TrailerKey, GrpcFailureCodes.DatabaseSchemaMissing);
        }
        var failure = new RpcException(new Status(status, GrpcFailureCodes.DatabaseSchemaMissing),
            trailers);

        // Act
        bool databaseFailure = GrpcClientFailures.IsServerFailure(failure);

        // Assert
        Assert.IsFalse(databaseFailure);
        Assert.AreNotEqual(ClientFailureReason.DatabaseSchemaMissing,
            GrpcClientFailures.GetReason(failure));
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.AccountSuspended, "GameAccess_Err_Suspended")]
    [DataRow(GrpcFailureCodes.ParticipantSuspended,
        "GameAccess_Err_ParticipantSuspended")]
    [DataRow("room-membership-required", "GameAccess_Err_PermissionDenied")]
    public void GetGameAccessMessage_PermissionDenied_UsesExactReason(
        string errorCode, string expectedResourceKey)
    {
        // Arrange
        var trailers = new Metadata { { GrpcFailureCodes.TrailerKey, errorCode } };
        var failure = new RpcException(new Status(StatusCode.PermissionDenied,
            "Transport detail"), trailers);
        string expected = Resources.ResourceManager.GetString(
            expectedResourceKey, CultureInfo.CurrentUICulture)!;

        // Act
        string message = ClientFailureMessages.GetGameAccessMessage(failure);

        // Assert
        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    public void GetRoomJoinMessage_UnrelatedPermissionDenied_UsesGenericMessage()
    {
        // Arrange
        var failure = new RpcException(new Status(StatusCode.PermissionDenied,
            "Room membership is required."));
        string expected = Resources.ResourceManager.GetString(
            "GameAccess_Err_PermissionDenied", CultureInfo.CurrentUICulture)!;

        // Act
        string message = ClientFailureMessages.GetRoomJoinMessage(failure);

        // Assert
        Assert.AreEqual(expected, message);
    }
}
