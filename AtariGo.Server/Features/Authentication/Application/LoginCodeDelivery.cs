using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Features.Authentication.Application;

public sealed class LoginCodeDelivery
{
    public LoginCodeDelivery(PendingLogin pending, AuthenticationCode code, EmailMessage message)
    {
        ArgumentNullException.ThrowIfNull(pending);
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(message);
        Pending = pending;
        Code = code;
        Message = message;
    }

    public PendingLogin Pending
    {
        get;
    }

    public AuthenticationCode Code
    {
        get;
    }

    public EmailMessage Message
    {
        get;
    }
}
