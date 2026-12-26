namespace AtariGo.Server.Infrastructure.Security;

public interface ISessionTokenProvider
{
    IssuedSessionToken Create();

    string Hash(string token);
}
