using System.Globalization;

using AtariGo.Client.Shared.Models;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Shared.Services
{
    public static class ClientFailureMessages
    {
        public static string GetMessage(Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);
            ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
            ReportTechnicalFailure(exception, reason);
            string resourceKey = GetResourceKey(reason);

            return GetLocalizedMessage(resourceKey);
        }

        public static string GetRoomJoinMessage(Exception exception)
        {
            string message = GetMessage(exception);
            ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
            if (reason == ClientFailureReason.NotFound)
            {
                message = GetLocalizedMessage("JoinPrivateRoom_Err_UnknownCode");
            }
            else if (reason == ClientFailureReason.CapacityExceeded)
            {
                message = GetLocalizedMessage("JoinPrivateRoom_Err_Full");
            }
            else if (reason == ClientFailureReason.PermissionDenied)
            {
                message = GetPermissionMessage(exception);
            }

            return message;
        }

        public static string GetGameAccessMessage(Exception exception)
        {
            string message = GetMessage(exception);
            if (GrpcClientFailures.GetReason(exception) == ClientFailureReason.PermissionDenied)
            {
                message = GetPermissionMessage(exception);
            }

            return message;
        }

        public static string GetRegistrationMessage(Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);
            ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
            ReportTechnicalFailure(exception, reason);

            string resourceKey = reason switch
            {
                ClientFailureReason.Timeout or ClientFailureReason.Unavailable
                    or ClientFailureReason.Cancelled
                    => "Registration_Err_Unconfirmed",
                _ => GetResourceKey(reason)
            };

            return GetLocalizedMessage(resourceKey);
        }

        public static string GetResourceKey(ClientFailureReason reason)
        {
            return reason switch
            {
                ClientFailureReason.Timeout => "Connection_Err_Timeout",
                ClientFailureReason.Unavailable => "Connection_Err_Unavailable",
                ClientFailureReason.SessionExpired => "Connection_Err_SessionExpired",
                ClientFailureReason.CredentialRevoked => "Connection_Err_CredentialRevoked",
                ClientFailureReason.GuestIdentityInvalid => "Connection_Err_GuestIdentityInvalid",
                ClientFailureReason.Cancelled => "Connection_Err_Cancelled",
                ClientFailureReason.DatabaseUnavailable => "Database_Err_Unavailable",
                ClientFailureReason.DatabaseSchemaMissing => "Database_Err_SchemaMissing",
                ClientFailureReason.ServerUnavailable => "Server_Err_Unavailable",
                _ => "Connection_Err_RequestFailed"
            };
        }

        private static string GetPermissionMessage(Exception exception)
        {
            if (GrpcClientFailures.GetErrorCode(exception) == GrpcFailureCodes.AccountSuspended)
            {
                return GetSuspensionMessage(exception);
            }
            string resourceKey = GrpcClientFailures.GetErrorCode(exception) switch
            {
                GrpcFailureCodes.ParticipantSuspended =>
                    "GameAccess_Err_ParticipantSuspended",
                _ => "GameAccess_Err_PermissionDenied"
            };
            return GetLocalizedMessage(resourceKey);
        }

        private static string GetSuspensionMessage(Exception exception)
        {
            string message = GetLocalizedMessage("GameAccess_Err_Suspended");
            string? category = GrpcClientFailures.GetTrailerValue(exception,
                GrpcFailureCodes.SuspensionCategoryTrailerKey);
            string? reason = Resources.ResourceManager.GetString(
                "LoginVerification_Restriction_" + category, CultureInfo.CurrentUICulture);
            if (!string.IsNullOrWhiteSpace(reason))
            {
                message += " " + reason;
            }
            string? expiry = GrpcClientFailures.GetTrailerValue(exception,
                GrpcFailureCodes.SuspensionEndsAtTrailerKey);
            if (long.TryParse(expiry, NumberStyles.None, CultureInfo.InvariantCulture,
                out long unixSeconds) && unixSeconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds())
            {
                DateTimeOffset endsAt = DateTimeOffset.FromUnixTimeSeconds(unixSeconds)
                    .ToLocalTime();
                message += " " + string.Format(CultureInfo.CurrentUICulture,
                    GetLocalizedMessage("GameAccess_Msg_SuspensionUntil"), endsAt);
            }
            return message;
        }

        private static void ReportTechnicalFailure(Exception exception, ClientFailureReason reason)
        {
            if (reason is ClientFailureReason.Unavailable or ClientFailureReason.Timeout
                or ClientFailureReason.RequestFailed or ClientFailureReason.ServerUnavailable
                or ClientFailureReason.DatabaseUnavailable
                or ClientFailureReason.DatabaseSchemaMissing)
            {
                ClientDiagnostics.ReportFailure(exception, "Complete client request");
            }
        }

        private static string GetLocalizedMessage(string resourceKey)
        {
            return Resources.ResourceManager.GetString(
                resourceKey,
                CultureInfo.CurrentUICulture) ?? resourceKey;
        }
    }
}
