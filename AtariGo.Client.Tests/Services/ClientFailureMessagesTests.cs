using System.Globalization;
using Grpc.Core;
using AtariGo.Client.Services;
using AtariGo.Client.Services.Transport;
using AtariGo.Client.Models;
using AtariGo.Client.Properties;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class ClientFailureMessagesTests
{
    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_AccessRejections_MatchesClientFailureMessagesGetMessageRevoked(
        string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var invalid = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_ACCESS_DETAIL"));
            var revoked = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_REVOCATION_DETAIL"),
                new Metadata {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked } });
            string message = ClientFailureMessages.GetMessage(invalid);
            Assert.AreEqual(message, ClientFailureMessages.GetMessage(revoked));
            if (culture == "es")
            {
            }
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
    public void GetMessage_AccessRejections_RejectsMessageContainsPRIVATEStringComparison(
        string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var invalid = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_ACCESS_DETAIL"));
            var revoked = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_REVOCATION_DETAIL"),
                new Metadata {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked } });
            string message = ClientFailureMessages.GetMessage(invalid);
            _ = ClientFailureMessages.GetMessage(revoked);
            Assert.IsFalse(message.Contains("PRIVATE_", StringComparison.Ordinal));
            if (culture == "es")
            {
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }


    [TestMethod]
    [DataRow("es")]
    public void GetMessage_AccessRejections_MatchesMessage3(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var invalid = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_ACCESS_DETAIL"));
            var revoked = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_REVOCATION_DETAIL"),
                new Metadata {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked } });
            string message = ClientFailureMessages.GetMessage(invalid);
            _ = ClientFailureMessages.GetMessage(revoked);
            if (culture == "es")
            {
                Assert.AreEqual(
                    "No se pudo validar tu acceso. Vuelve a ingresar al sistema.",
                    message);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }


    [TestMethod]
    [DataRow("MatchesGrpcClientFailuresGetReasonFailure")]
    [DataRow("MatchesClientFailureMessagesGetMessageFailure")]
    public void GetMessage_RuntimeDatabaseFailure_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var failure = new RpcException(
            new Status(StatusCode.Unavailable, "PRIVATE_SQL_DETAIL"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } });
        observations["MatchesGrpcClientFailuresGetReasonFailure"] = (
            (object? )(ClientFailureReason.ServerUnavailable),
            (object? )(GrpcClientFailures.GetReason(failure)));
        _ = GrpcClientFailures.IsServerFailure(failure);
        observations["MatchesClientFailureMessagesGetMessageFailure"] = (
            (object? )(Resources.ResourceManager.GetString(
                "Server_Err_Unavailable",
                CultureInfo.CurrentUICulture)),
            (object? )(ClientFailureMessages.GetMessage(failure)));
        _ = ClientFailureMessages.GetMessage(failure).Contains(
            "PRIVATE_SQL_DETAIL",
            StringComparison.Ordinal);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void GetMessage_RuntimeDatabaseFailure_AcceptsGrpcClientFailuresIsServerFailureFailure()
    {
        var failure = new RpcException(
            new Status(StatusCode.Unavailable, "PRIVATE_SQL_DETAIL"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } });
        _ = GrpcClientFailures.GetReason(failure);
        Assert.IsTrue(GrpcClientFailures.IsServerFailure(failure));
        {
            _ = Resources.ResourceManager.GetString(
                "Server_Err_Unavailable",
                CultureInfo.CurrentUICulture);
            _ = ClientFailureMessages.GetMessage(failure);
        }

        _ = ClientFailureMessages.GetMessage(failure).Contains(
            "PRIVATE_SQL_DETAIL",
            StringComparison.Ordinal);
    }


    [TestMethod]
    public void GetMessage_RuntimeDatabaseFailure_RejectsPRIVATESQLDETAILStringComparison()
    {
        var failure = new RpcException(
            new Status(StatusCode.Unavailable, "PRIVATE_SQL_DETAIL"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } });
        _ = GrpcClientFailures.GetReason(failure);
        _ = GrpcClientFailures.IsServerFailure(failure);
        {
            _ = Resources.ResourceManager.GetString(
                "Server_Err_Unavailable",
                CultureInfo.CurrentUICulture);
            _ = ClientFailureMessages.GetMessage(failure);
        }

        Assert.IsFalse(
            ClientFailureMessages.GetMessage(failure).Contains(
                "PRIVATE_SQL_DETAIL",
                StringComparison.Ordinal));
    }


    [TestMethod]
    [DataRow("es", "MatchesGrpcClientFailuresGetReasonFailure")]
    [DataRow("en", "MatchesGrpcClientFailuresGetReasonFailure")]
    [DataRow("de", "MatchesGrpcClientFailuresGetReasonFailure")]
    [DataRow("es", "MatchesMessage")]
    [DataRow("en", "MatchesMessage")]
    [DataRow("de", "MatchesMessage")]
    public void GetMessage_RevokedCredential_MatchesExpectedValues(
        string cultureName,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_AUTH_DETAIL"),
                new Metadata {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked } });
            string expected = Resources.ResourceManager.GetString(
                "Connection_Err_CredentialRevoked",
                CultureInfo.CurrentUICulture)!;
            string message = ClientFailureMessages.GetMessage(failure);
            observations["MatchesGrpcClientFailuresGetReasonFailure"] = (
                (object? )(ClientFailureReason.CredentialRevoked),
                (object? )(GrpcClientFailures.GetReason(failure)));
            observations["MatchesMessage"] = ((object? )(expected), (object? )(message));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_RevokedCredential_RejectsPRIVATEAUTHDETAILStringComparison(
        string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(
                new Status(StatusCode.Unauthenticated, "PRIVATE_AUTH_DETAIL"),
                new Metadata {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked } });
            string expected = Resources.ResourceManager.GetString(
                "Connection_Err_CredentialRevoked",
                CultureInfo.CurrentUICulture)!;
            string message = ClientFailureMessages.GetMessage(failure);
            _ = GrpcClientFailures.GetReason(failure);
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
    public void GetMessage_ConfirmedDatabaseFailure_HasExpected(
        string code,
        string key,
        string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(
                new Status(StatusCode.FailedPrecondition, "PRIVATE_SQL_DETAIL"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            string? expected = Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture);
            string message = ClientFailureMessages.GetMessage(failure);
            string registrationMessage = ClientFailureMessages.GetRegistrationMessage(failure);
            Assert.IsNotNull(expected);
            if (cultureName == "es" && code == GrpcFailureCodes.DatabaseSchemaMissing)
            {
            }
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
    public void GetMessage_ConfirmedDatabaseFailure_MatchesMessage(
        string code,
        string key,
        string cultureName)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(
                new Status(StatusCode.FailedPrecondition, "PRIVATE_SQL_DETAIL"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            string? expected = Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture);
            string message = ClientFailureMessages.GetMessage(failure);
            string registrationMessage = ClientFailureMessages.GetRegistrationMessage(failure);
            {
                expectedObservation = (object? )(expected);
                actualObservation = (object? )(message);
            }

            if (cultureName == "es" && code == GrpcFailureCodes.DatabaseSchemaMissing)
            {
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        Assert.AreEqual(expectedObservation, actualObservation);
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
    public void GetMessage_ConfirmedDatabaseFailure_MatchesRegistrationMessage(
        string code,
        string key,
        string cultureName)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(
                new Status(StatusCode.FailedPrecondition, "PRIVATE_SQL_DETAIL"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            string? expected = Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture);
            string message = ClientFailureMessages.GetMessage(failure);
            string registrationMessage = ClientFailureMessages.GetRegistrationMessage(failure);
            {
                expectedObservation = (object? )(expected);
                actualObservation = (object? )(registrationMessage);
            }

            if (cultureName == "es" && code == GrpcFailureCodes.DatabaseSchemaMissing)
            {
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        Assert.AreEqual(expectedObservation, actualObservation);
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
    public void GetMessage_ConfirmedDatabaseFailure_RejectsPRIVATESQLDETAILStringComparison(
        string code,
        string key,
        string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(
                new Status(StatusCode.FailedPrecondition, "PRIVATE_SQL_DETAIL"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            string? expected = Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture);
            string message = ClientFailureMessages.GetMessage(failure);
            string registrationMessage = ClientFailureMessages.GetRegistrationMessage(failure);
            Assert.IsFalse(message.Contains("PRIVATE_SQL_DETAIL", StringComparison.Ordinal));
            if (cultureName == "es" && code == GrpcFailureCodes.DatabaseSchemaMissing)
            {
            }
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
    public void GetMessage_ConfirmedDatabaseFailure_MatchesMessage4(
        string code,
        string key,
        string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var failure = new RpcException(
                new Status(StatusCode.FailedPrecondition, "PRIVATE_SQL_DETAIL"),
                new Metadata { { GrpcFailureCodes.TrailerKey, code } });
            string? expected = Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture);
            string message = ClientFailureMessages.GetMessage(failure);
            string registrationMessage = ClientFailureMessages.GetRegistrationMessage(failure);
            if (cultureName == "es" && code == GrpcFailureCodes.DatabaseSchemaMissing)
            {
                Assert.AreEqual(
                    "No se pudo completar la operación por un problema del servidor. " + "Inténtalo más tarde.",
                    message);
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
    public void GetReason_UnconfirmedDatabaseCause_RejectsDatabaseFailure(
        StatusCode status,
        bool metadata)
    {
        var trailers = new Metadata();
        if (metadata)
        {
            trailers.Add(GrpcFailureCodes.TrailerKey, GrpcFailureCodes.DatabaseSchemaMissing);
        }

        var failure = new RpcException(
            new Status(status, GrpcFailureCodes.DatabaseSchemaMissing),
            trailers);
        bool databaseFailure = GrpcClientFailures.IsServerFailure(failure);
        Assert.IsFalse(databaseFailure);
        _ = GrpcClientFailures.GetReason(failure);
    }


    [TestMethod]
    [DataRow(StatusCode.Unavailable, false)]
    [DataRow(StatusCode.Unavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, false)]
    public void GetReason_UnconfirmedDatabaseCause_AreNotEqualGrpcClientFailuresGetReasonFailure(
        StatusCode status,
        bool metadata)
    {
        var trailers = new Metadata();
        if (metadata)
        {
            trailers.Add(GrpcFailureCodes.TrailerKey, GrpcFailureCodes.DatabaseSchemaMissing);
        }

        var failure = new RpcException(
            new Status(status, GrpcFailureCodes.DatabaseSchemaMissing),
            trailers);
        bool databaseFailure = GrpcClientFailures.IsServerFailure(failure);
        Assert.AreNotEqual(
            ClientFailureReason.DatabaseSchemaMissing,
            GrpcClientFailures.GetReason(failure));
    }


    [TestMethod]
    [DataRow(GrpcFailureCodes.AccountSuspended, "GameAccess_Err_Suspended")]
    [DataRow(GrpcFailureCodes.ParticipantSuspended, "GameAccess_Err_ParticipantSuspended")]
    [DataRow("room-membership-required", "GameAccess_Err_PermissionDenied")]
    public void GetGameAccessMessage_PermissionDenied_UsesExactReason(
        string errorCode,
        string expectedResourceKey)
    {
        var trailers = new Metadata
        {
            {
                GrpcFailureCodes.TrailerKey,
                errorCode
            }
        };
        var failure = new RpcException(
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
        var failure = new RpcException(
            new Status(StatusCode.PermissionDenied, "Room membership is required."));
        string expected = Resources.ResourceManager.GetString(
            "GameAccess_Err_PermissionDenied",
            CultureInfo.CurrentUICulture)!;
        string message = ClientFailureMessages.GetRoomJoinMessage(failure);
        Assert.AreEqual(expected, message);
    }
}