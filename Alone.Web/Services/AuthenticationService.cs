using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;

namespace Alone.Web.Services;

public sealed class AuthenticationService : IAloneAuthenticationService
{
    private readonly AloneDbContext _dbContext;

    public AuthenticationService(AloneDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<LoginResult> LoginAsync(
        string login,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.speziolists
            .FirstOrDefaultAsync(x => x.logins == login, cancellationToken);

        if (user is null)
            return new LoginResult(false, "Пользователь не найден.");

        if (user.del)
            return new LoginResult(false, "Пользователь удален.");

        // Совместимость со старой WinForms-системой: пароль сравнивается
        // напрямую со значением поля speziolist.passwords.
        if (user.passwords != password)
            return new LoginResult(false, "Пароль неверный.");

        user.date_last = DateTime.Now;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var userName = $"{user.family} {user.name} {user.surname}".Trim();

        return new LoginResult(true, "Пользователь успешно зашел.", user.key_speziolist, userName);
    }
}
