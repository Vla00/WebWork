using DomainComputer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomainComputer.Web.Controllers
{
    [Authorize]
    public class ComputersController : Controller
    {
        private readonly ActiveDirectoryService _activeDirectory;
        private readonly ComputerReachabilityService _reachability;
        private readonly DomainCredentialStore _credentialStore;
        private readonly ILogger<ComputersController> _logger;
        private readonly RemoteUserSessionService _userSessionService;

        private readonly RemoteComputerInfoService _remoteComputerInfo;

        public ComputersController(
            ActiveDirectoryService activeDirectory,
            ComputerReachabilityService reachability,
            DomainCredentialStore credentialStore,
            RemoteComputerInfoService remoteComputerInfo,
            ILogger<ComputersController> logger,
            RemoteUserSessionService userSessionService)
        {
            _activeDirectory = activeDirectory;
            _reachability = reachability;
            _credentialStore = credentialStore;
            _logger = logger;
            _remoteComputerInfo = remoteComputerInfo;
            _userSessionService = userSessionService;
        }

        public async Task<IActionResult> Index()
        {
            var credential = GetCredential();

            if (credential == null)
                return RedirectToAction("Login", "Account");

            var domain = User.FindFirst("Domain")?.Value;

            try
            {
                var computers = _activeDirectory.GetComputers(
                    domain!,
                    credential
                );

                await _reachability.CheckComputersAsync(computers);

                return View(computers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка получения списка компьютеров AD.");

                TempData["Error"] =
                    "Не удалось получить компьютеры из Active Directory. " +
                    "Проверьте доступность домена и права пользователя.";

                return View(new List<Models.DomainComputer>());
            }
        }

        public async Task<IActionResult> Details(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var credential = GetCredential();

            if (credential == null)
                return RedirectToAction("Login", "Account");

            var domain = User.FindFirst("Domain")?.Value;

            try
            {
                var computer = _activeDirectory.GetComputer(
                    domain!,
                    credential,
                    id
                );

                if (computer == null)
                    return NotFound();

                await _reachability.CheckComputerAsync(computer);

                return View(computer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка получения карточки компьютера.");

                TempData["Error"] = "Не удалось получить информацию о компьютере.";

                return RedirectToAction(nameof(Index));
            }
        }

        private System.Net.NetworkCredential? GetCredential()
        {
            var sessionId = User.FindFirst("DomainSessionId")?.Value;

            if (string.IsNullOrWhiteSpace(sessionId))
                return null;

            return _credentialStore.Get(sessionId);
        }

        public async Task<IActionResult> SystemInfo(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var sessionId = User.FindFirst("DomainSessionId")?.Value;

            if (string.IsNullOrWhiteSpace(sessionId))
                return RedirectToAction("Login", "Account");

            var credential = _credentialStore.Get(sessionId);

            if (credential == null)
                return RedirectToAction("Login", "Account");

            var domain = User.FindFirst("Domain")?.Value;

            try
            {
                var computer = _activeDirectory.GetComputer(
                    domain!,
                    credential,
                    id
                );

                if (computer == null)
                    return NotFound();

                var info = await Task.Run(() =>
                    _remoteComputerInfo.GetComputerInfo(
                        computer.DnsHostName ?? computer.Name,
                        credential
                    )
                );

                return View(info);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Не удалось получить WMI-информацию компьютера {ComputerName}",
                    id
                );

                TempData["Error"] =
                    "Не удалось получить техническую информацию. " +
                    "Проверьте доступность WMI, брандмауэр и разрешения удалённого доступа.";

                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Sessions(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var sessionId = User.FindFirst("DomainSessionId")?.Value;

            if (string.IsNullOrWhiteSpace(sessionId))
                return RedirectToAction("Login", "Account");

            var credential = _credentialStore.Get(sessionId);

            if (credential == null)
                return RedirectToAction("Login", "Account");

            var domain = User.FindFirst("Domain")?.Value;

            try
            {
                var computer = _activeDirectory.GetComputer(
                    domain!,
                    credential,
                    id);

                if (computer == null)
                    return NotFound();

                var computerName = computer.DnsHostName ?? computer.Name;

                var sessions = await Task.Run(() =>
                    _userSessionService.GetSessions(
                        computerName,
                        credential));

                ViewBag.ComputerName = computer.Name;
                ViewBag.ComputerId = computer.SamAccountName;

                return View(sessions);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Ошибка получения сеансов компьютера {ComputerName}",
                    id);

                TempData["Error"] =
                    $"Ошибка получения сеансов: {ex.Message}";

                return RedirectToAction(nameof(Details), new { id });
            }
        }
    }
}
