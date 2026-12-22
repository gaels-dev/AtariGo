namespace AtariGo.Server.Features.Authentication.Application;

public sealed record LoginPreparation(LoginOperationResult Result,
    LoginCodeDelivery? Delivery = null)
{
    public bool StartsLogin
    {
        get; init;
    }
}
