using Alone.Web.Models;
using Alone.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;
using System.Security.Claims;

namespace Alone.Web.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly IAloneAuthenticationService _authenticationService;
    private readonly AloneDbContext _dbContext;

    public AccountController(
        IAloneAuthenticationService authenticationService,
        AloneDbContext dbContext)
    {
        _authenticationService = authenticationService;
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        await SetDatabaseStatusAsync(cancellationToken);
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        ViewData["ReturnUrl"] = returnUrl;
        await SetDatabaseStatusAsync(cancellationToken);

        if (ViewData["DatabaseAvailable"] is not true)
        {
            ModelState.AddModelError(string.Empty, "Нет подключения к базе данных. Вход временно недоступен.");
            return View(model);
        }

        if (!ModelState.IsValid)
            return View(model);

        var result = await _authenticationService.LoginAsync(
            model.Login.Trim(),
            model.Password,
            cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.UserKey.ToString()),
            new(ClaimTypes.Name, result.UserName),
            new("AloneUserKey", result.UserKey.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false,
                AllowRefresh = true
            });

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    private async Task SetDatabaseStatusAsync(CancellationToken cancellationToken)
    {
        var isAvailable = false;

        try
        {
            isAvailable = await _dbContext.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            // Ошибка подключения отображается как недоступность БД.
        }

        ViewData["DatabaseAvailable"] = isAvailable;
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}
