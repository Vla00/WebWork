using DomainComputer.Web.Models;
using DomainComputer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomainComputer.Web.Controllers
{
    [Authorize]
    public class PoliciesController : Controller
    {
        private readonly GroupPolicyService _groupPolicyService;

        public PoliciesController(GroupPolicyService groupPolicyService)
        {
            _groupPolicyService = groupPolicyService;
        }

        private string? GetDomain()
        {
            return User.FindFirst("Domain")?.Value;
        }

        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var model = new PoliciesPageViewModel
            {
                DomainName = GetDomain() ?? ""
            };

            if (string.IsNullOrWhiteSpace(model.DomainName))
            {
                model.ErrorMessage =
                    "Не удалось определить домен текущего подключения. Выйдите из системы и войдите повторно.";

                return View(model);
            }

            try
            {
                model.Policies = await _groupPolicyService.GetAllAsync(
                    model.DomainName,
                    cancellationToken);

                model.LastUpdated = DateTime.Now;
            }
            catch (Exception ex)
            {
                model.ErrorMessage = ex.Message;
            }

            return View(model);
        }

        public async Task<IActionResult> Details(
            Guid id,
            CancellationToken cancellationToken)
        {
            var domain = GetDomain();

            if (string.IsNullOrWhiteSpace(domain))
                return Forbid();

            try
            {
                var policy = await _groupPolicyService.GetByIdAsync(
                    domain,
                    id,
                    cancellationToken);

                if (policy == null)
                    return NotFound();

                return View(policy);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (string.IsNullOrWhiteSpace(GetDomain()))
                return Forbid();

            return View(new GroupPolicyCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            GroupPolicyCreateViewModel model,
            CancellationToken cancellationToken)
        {
            var domain = GetDomain();

            if (string.IsNullOrWhiteSpace(domain))
                return Forbid();

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                await _groupPolicyService.CreateAsync(
                    domain,
                    model.Name,
                    model.Description,
                    cancellationToken);

                TempData["SuccessMessage"] =
                    $"Политика «{model.Name}» успешно создана.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(
            Guid id,
            CancellationToken cancellationToken)
        {
            var domain = GetDomain();

            if (string.IsNullOrWhiteSpace(domain))
                return Forbid();

            try
            {
                var policy = await _groupPolicyService.GetByIdAsync(
                    domain,
                    id,
                    cancellationToken);

                if (policy == null)
                    return NotFound();

                var model = new GroupPolicyEditViewModel
                {
                    Id = policy.Id,
                    Name = policy.Name,
                    Description = policy.Description
                };

                return View(model);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            GroupPolicyEditViewModel model,
            CancellationToken cancellationToken)
        {
            var domain = GetDomain();

            if (string.IsNullOrWhiteSpace(domain))
                return Forbid();

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                await _groupPolicyService.UpdateAsync(
                    domain,
                    model.Id,
                    model.Name,
                    model.Description,
                    cancellationToken);

                TempData["SuccessMessage"] =
                    $"Политика «{model.Name}» успешно изменена.";

                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            Guid id,
            CancellationToken cancellationToken)
        {
            var domain = GetDomain();

            if (string.IsNullOrWhiteSpace(domain))
                return Forbid();

            try
            {
                var policy = await _groupPolicyService.GetByIdAsync(
                    domain,
                    id,
                    cancellationToken);

                if (policy == null)
                {
                    TempData["ErrorMessage"] =
                        "Политика не найдена или уже удалена.";

                    return RedirectToAction(nameof(Index));
                }

                if (policy.Name.Equals(
                    "Default Domain Policy",
                    StringComparison.OrdinalIgnoreCase)
                || policy.Name.Equals(
                    "Default Domain Controllers Policy",
                    StringComparison.OrdinalIgnoreCase))
                {
                    TempData["ErrorMessage"] =
                        "Удаление стандартных политик домена через приложение запрещено.";

                    return RedirectToAction(nameof(Details), new { id });
                }

                await _groupPolicyService.DeleteAsync(
                    domain,
                    id,
                    cancellationToken);

                TempData["SuccessMessage"] =
                    $"Политика «{policy.Name}» удалена.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
