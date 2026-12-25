using DomainComputer.Web.Models;
using DomainComputer.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.DirectoryServices.AccountManagement;
using System.Security.Claims;

namespace DomainComputer.Web.Controllers
{
    public class AccountController(DomainCredentialStore credentialStore, ILogger<AccountController> logger) : Controller
    {
        private readonly DomainCredentialStore _credentialStore = credentialStore;
        private readonly ILogger<AccountController> _logger = logger;

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");

            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                bool isValid;

                using (var context = new PrincipalContext(
                    ContextType.Domain,
                    model.Domain.Trim()))
                {
                    isValid = context.ValidateCredentials(
                        model.Username.Trim(),
                        model.Password,
                        ContextOptions.Negotiate
                    );
                }

                if (!isValid)
                {
                    ModelState.AddModelError("", "Неверный домен, логин или пароль.");
                    return View(model);
                }

                var sessionId = Guid.NewGuid().ToString("N");

                _credentialStore.Save(
                    sessionId,
                    model.Domain.Trim(),
                    model.Username.Trim(),
                    model.Password
                );

                var claims = new List<Claim>
            {
                new(ClaimTypes.Name, model.Username.Trim()),
                new("Domain", model.Domain.Trim()),
                new("DomainSessionId", sessionId)
            };

                var identity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults.AuthenticationScheme
                );

                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal,
                    new AuthenticationProperties
                    {
                        IsPersistent = false,
                        AllowRefresh = true
                    }
                );

                return RedirectToAction("Index", "Dashboard");
            }
            catch (PrincipalServerDownException)
            {
                ModelState.AddModelError(
                    "",
                    "Не удалось связаться с контроллером домена."
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка входа в TNAdmin.");

                ModelState.AddModelError(
                    "",
                    "Не удалось выполнить вход. Проверьте настройки домена."
                );
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var sessionId = User.FindFirst("DomainSessionId")?.Value;

            if (!string.IsNullOrEmpty(sessionId))
                _credentialStore.Remove(sessionId);

            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            return RedirectToAction("Login");
        }
    }
}
