using DomainComputer.Web.Models;
using DomainComputer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomainComputer.Web.Controllers
{
    [Authorize]
    public class PowerHistoryController : Controller
    {
        private readonly ActiveDirectoryService _adService;
        private readonly DomainCredentialStore _credentialStore;
        private readonly RemoteComputerPowerHistoryService _powerHistoryService;

        public PowerHistoryController(
            ActiveDirectoryService adService,
            DomainCredentialStore credentialStore,
            RemoteComputerPowerHistoryService powerHistoryService)
        {
            _adService = adService;
            _credentialStore = credentialStore;
            _powerHistoryService = powerHistoryService;
        }

        public async Task<IActionResult> Index(DateOnly? date)
        {
            var domain = User.FindFirst("Domain")?.Value;
            var sessionId = User.FindFirst("DomainSessionId")?.Value;

            if (string.IsNullOrWhiteSpace(domain) ||
                string.IsNullOrWhiteSpace(sessionId))
            {
                return RedirectToAction("Login", "Account");
            }

            var credential = _credentialStore.Get(sessionId);

            if (credential == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);

            var pageModel = new PowerHistoryPageViewModel
            {
                SelectedDate = selectedDate
            };

            try
            {
                var computers = _adService.GetComputers(domain, credential);

                // Ограничиваем число одновременных подключений.
                using var semaphore = new SemaphoreSlim(6);

                var tasks = computers.Select(async computer =>
                {
                    await semaphore.WaitAsync();

                    try
                    {
                        var computerName = string.IsNullOrWhiteSpace(computer.DnsHostName)
                            ? computer.Name
                            : computer.DnsHostName;

                        return await Task.Run(() =>
                            _powerHistoryService.GetHistory(
                                computerName,
                                credential,
                                selectedDate));
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                pageModel.Computers = (await Task.WhenAll(tasks))
                    .OrderBy(x => x.ComputerName)
                    .ToList();
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Ошибка получения списка компьютеров: " + ex.Message;
            }

            return View(pageModel);
        }
    }
}
