namespace Alone.Web.Services;

public interface IAloneAuthenticationService
{
    Task<LoginResult> LoginAsync(string login, string password, CancellationToken cancellationToken = default);
}

public sealed record LoginResult(bool Success, string Message, int UserKey = 0, string UserName = "");
