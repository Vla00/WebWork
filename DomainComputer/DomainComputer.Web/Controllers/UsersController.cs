using DomainComputer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomainComputer.Web.Controllers
{
    [Authorize]
    public class UsersController : Controller
    {
        private readonly ActiveDirectoryService _activeDirectory;
        private readonly DomainCredentialStore _credentialStore;
        private readonly ILogger<UsersController> _logger;

        public UsersController(
            ActiveDirectoryService activeDirectory,
            DomainCredentialStore credentialStore,
            ILogger<UsersController> logger)
        {
            _activeDirectory = activeDirectory;
            _credentialStore = credentialStore;
            _logger = logger;
        }

        public IActionResult Index()
        {
            var sessionId = User.FindFirst("DomainSessionId")?.Value;

            if (string.IsNullOrWhiteSpace(sessionId))
                return RedirectToAction("Login", "Account");

            var credential = _credentialStore.Get(sessionId);

            if (credential == null)
                return RedirectToAction("Login", "Account");

            var domain = User.FindFirst("Domain")?.Value;

            try
            {
                var users = _activeDirectory.GetUsers(
                    domain!,
                    credential
                );

                return View(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка получения списка пользователей AD.");

                TempData["Error"] =
                    "Не удалось получить пользователей Active Directory.";

                return View(new List<DomainComputer.Web.Models.DomainUser>());
            }
        }
    }
}
