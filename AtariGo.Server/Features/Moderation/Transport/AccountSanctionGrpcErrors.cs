using System.Globalization;

using Grpc.Core;

using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Contracts;

namespace AtariGo.Server.Features.Moderation.Transport;

internal static class AccountSanctionGrpcErrors
{
    public static RpcException CreateAccountSuspended(AccountSuspension? suspension = null)
    {
        return Create(GrpcFailureCodes.AccountSuspended,
            "The account is temporarily suspended.", suspension);
    }

    public static RpcException CreateParticipantSuspended()
    {
        return Create(GrpcFailureCodes.ParticipantSuspended,
            "A player is temporarily suspended.");
    }

    private static RpcException Create(string errorCode, string detail,
        AccountSuspension? suspension = null)
    {
        Metadata trailers = new Metadata { { GrpcFailureCodes.TrailerKey, errorCode } };
        if (suspension is not null)
        {
            DateTime endsAtUtc = DateTime.SpecifyKind(suspension.EndsAtUtc, DateTimeKind.Utc);
            long endsAt = new DateTimeOffset(endsAtUtc).ToUnixTimeSeconds();
            trailers.Add(GrpcFailureCodes.SuspensionCategoryTrailerKey, suspension.Category);
            trailers.Add(GrpcFailureCodes.SuspensionEndsAtTrailerKey,
                endsAt.ToString(CultureInfo.InvariantCulture));
        }
        return new RpcException(new Status(StatusCode.PermissionDenied, detail), trailers);
    }
}
