using Alone.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;
using MyPrograms.Data.Entities.Alone;

namespace Alone.Web.Controllers;

public sealed class FamilyMembersController(
    AloneDbContext dbContext,
    ILogger<FamilyMembersController> logger) : Controller
{
    private readonly AloneDbContext _dbContext = dbContext;
    private readonly ILogger<FamilyMembersController> _logger = logger;

    [HttpGet]
    public async Task<IActionResult> Index(
        int id, string? returnUrl, int? editRelativeId, int? editChildId,
        CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();

        var model = await LoadPageAsync(id, returnUrl, cancellationToken);
        if (model is null) return NotFound();

        if (editRelativeId.HasValue)
        {
            var item = await _dbContext.relatives.AsNoTracking()
                .FirstOrDefaultAsync(x => x.key_relative == editRelativeId && x.fk_family == id, cancellationToken);
            if (item is null) return NotFound();

            model.RelativeForm = new RelativeViewModel
            {
                Id = item.key_relative,
                FullName = item.fio,
                AdditionalInfo = item.dop,
                RelationshipId = item.relationships
            };
        }

        if (editChildId.HasValue)
        {
            var item = await _dbContext.kinders.AsNoTracking()
                .FirstOrDefaultAsync(x => x.key_kinder == editChildId && x.fk_alone == id, cancellationToken);
            if (item is null) return NotFound();

            model.ChildForm = new ChildViewModel
            {
                Id = item.key_kinder,
                FullName = item.fio,
                BirthYear = item.date_r,
                PlaceOfWork = item.placeWork,
                Address = item.adres
            };
        }

        ViewData["Title"] = $"Члены семьи — личное дело № {id}";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePartner(int id, FamilyMembersViewModel model, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        if (!await _dbContext.alones.AnyAsync(x => x.key_alone == id, cancellationToken)) return NotFound();

        if (!ModelState.IsValid)
            return View("Index", await ReloadWithPartnerAsync(id, model, cancellationToken));

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var partners = await _dbContext.sojitels
                .Where(x => x.fk_alone == id)
                .ToListAsync(cancellationToken);

            if (partners.Count == 0)
            {
                partners.Add(new sojitel { fk_alone = id });
                _dbContext.sojitels.Add(partners[0]);
            }

            foreach (var partner in partners)
            {
                partner.family = Clean(model.Partner.Family);
                partner.name = Clean(model.Partner.Name);
                partner.surname = Clean(model.Partner.Surname);
                partner.pol = model.Partner.IsMale!.Value;
                partner.date_ro = model.Partner.BirthDate;
                partner.date_sm = model.Partner.DeathDate;
                partner.dop = Clean(model.Partner.AdditionalInfo);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Сведения о сожителе сохранены.";
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения сожителя для личного дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось сохранить сведения о сожителе.";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(model.ReturnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePartner(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        var items = await _dbContext.sojitels.Where(x => x.fk_alone == id).ToListAsync(cancellationToken);
        if (items.Count > 0)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                _dbContext.sojitels.RemoveRange(items);
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                TempData["SuccessMessage"] = "Сведения о сожителе удалены.";
            }
            catch (Exception exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogError(exception, "Ошибка удаления сожителя для личного дела {CaseNumber}.", id);
                TempData["ErrorMessage"] = "Не удалось удалить сведения о сожителе.";
            }
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRelative(int id, FamilyMembersViewModel model, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        model.RelativeForm.FullName = Clean(model.RelativeForm.FullName);
        if (model.RelativeForm.RelationshipId.HasValue &&
            !await _dbContext.every_sets.AnyAsync(x => x.key_every == model.RelativeForm.RelationshipId &&
                                                       x.tabl == "relatives", cancellationToken))
            ModelState.AddModelError("RelativeForm.RelationshipId", "Выберите степень родства из списка.");

        if (!ModelState.IsValid)
            return View("Index", await ReloadWithRelativeAsync(id, model, cancellationToken));

        var personExists = await _dbContext.alones.AnyAsync(x => x.key_alone == id, cancellationToken);
        if (!personExists) return NotFound();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            relative record;
            if (model.RelativeForm.Id.HasValue)
            {
                record = await _dbContext.relatives.FirstOrDefaultAsync(
                    x => x.key_relative == model.RelativeForm.Id && x.fk_family == id, cancellationToken) ?? null!;
                if (record is null) return NotFound();
            }
            else
            {
                record = new relative { fk_family = id };
                _dbContext.relatives.Add(record);
            }

            record.fio = model.RelativeForm.FullName;
            record.dop = Clean(model.RelativeForm.AdditionalInfo);
            record.relationships = model.RelativeForm.RelationshipId;
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = model.RelativeForm.Id.HasValue ? "Сведения о родственнике изменены." : "Родственник добавлен.";
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения родственника для личного дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось сохранить сведения о родственнике.";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(model.ReturnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRelative(int id, int relativeId, string? returnUrl, CancellationToken cancellationToken)
    {
        var record = await _dbContext.relatives.FirstOrDefaultAsync(
            x => x.key_relative == relativeId && x.fk_family == id, cancellationToken);
        if (record is null) return NotFound();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            _dbContext.relatives.Remove(record);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Родственник удалён.";
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка удаления родственника {RelativeId}.", relativeId);
            TempData["ErrorMessage"] = "Не удалось удалить родственника.";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveChild(int id, FamilyMembersViewModel model, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        model.ChildForm.FullName = Clean(model.ChildForm.FullName);

        if (!ModelState.IsValid)
            return View("Index", await ReloadWithChildAsync(id, model, cancellationToken));

        if (!await _dbContext.alones.AnyAsync(x => x.key_alone == id, cancellationToken)) return NotFound();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            kinder record;
            if (model.ChildForm.Id.HasValue)
            {
                record = await _dbContext.kinders.FirstOrDefaultAsync(
                    x => x.key_kinder == model.ChildForm.Id && x.fk_alone == id, cancellationToken) ?? null!;
                if (record is null) return NotFound();
            }
            else
            {
                record = new kinder { fk_alone = id };
                _dbContext.kinders.Add(record);
            }

            record.fio = model.ChildForm.FullName!;
            record.date_r = model.ChildForm.BirthYear;
            record.placeWork = Clean(model.ChildForm.PlaceOfWork);
            record.adres = Clean(model.ChildForm.Address);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = model.ChildForm.Id.HasValue ? "Сведения о ребёнке изменены." : "Ребёнок добавлен.";
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения ребёнка для личного дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось сохранить сведения о ребёнке.";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(model.ReturnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteChild(int id, int childId, string? returnUrl, CancellationToken cancellationToken)
    {
        var record = await _dbContext.kinders.FirstOrDefaultAsync(
            x => x.key_kinder == childId && x.fk_alone == id, cancellationToken);
        if (record is null) return NotFound();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            _dbContext.kinders.Remove(record);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Сведения о ребёнке удалены.";
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка удаления ребёнка {ChildId}.", childId);
            TempData["ErrorMessage"] = "Не удалось удалить сведения о ребёнке.";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveOther(int id, string? otherChildrenInfo, string? returnUrl, CancellationToken cancellationToken)
    {
        var person = await _dbContext.alones.FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);
        if (person is null) return NotFound();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            person.dopKinder = Clean(otherChildrenInfo);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Дополнительные сведения сохранены.";
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения дополнительных сведений о детях для личного дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось сохранить дополнительные сведения.";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    private async Task<FamilyMembersViewModel?> LoadPageAsync(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        var person = await _dbContext.alones.AsNoTracking()
            .Where(x => x.key_alone == id)
            .Select(x => new { x.key_alone, x.dopKinder, x.closes })
            .FirstOrDefaultAsync(cancellationToken);
        if (person is null) return null;

        var family = await _dbContext.families.AsNoTracking()
            .Where(x => x.fk_alone == id)
            .Select(x => new { x.family1, x.name, x.surname })
            .FirstOrDefaultAsync(cancellationToken);

        var partner = await _dbContext.sojitels.AsNoTracking()
            .Where(x => x.fk_alone == id)
            .OrderBy(x => x.key_sojitel)
            .FirstOrDefaultAsync(cancellationToken);

        return new FamilyMembersViewModel
        {
            CaseNumber = id,
            IsClosed = person.closes == true,
            PersonName = string.Join(" ", new[] { family?.family1, family?.name, family?.surname }.Where(x => !string.IsNullOrWhiteSpace(x))),
            ReturnUrl = SafeReturnUrl(returnUrl),
            OtherChildrenInfo = person.dopKinder,
            HasPartner = partner is not null,
            Partner = partner is null ? new PartnerViewModel() : new PartnerViewModel
            {
                Family = partner.family,
                Name = partner.name,
                Surname = partner.surname,
                IsMale = partner.pol,
                BirthDate = partner.date_ro,
                DeathDate = partner.date_sm,
                AdditionalInfo = partner.dop
            },
            RelationshipOptions = await _dbContext.every_sets.AsNoTracking()
                .Where(x => x.tabl == "relatives" && x.name != null)
                .OrderBy(x => x.name)
                .Select(x => new SelectListItem { Value = x.key_every.ToString(), Text = x.name! })
                .ToListAsync(cancellationToken),
            Relatives = await _dbContext.relatives.AsNoTracking()
                .Where(x => x.fk_family == id)
                .OrderBy(x => x.fio)
                .Select(x => new RelativeRowViewModel
                {
                    Id = x.key_relative,
                    FullName = x.fio ?? "",
                    AdditionalInfo = x.dop,
                    Relationship = x.relationshipsNavigation != null ? x.relationshipsNavigation.name : null
                }).ToListAsync(cancellationToken),
            Children = await _dbContext.kinders.AsNoTracking()
                .Where(x => x.fk_alone == id)
                .OrderBy(x => x.fio)
                .Select(x => new ChildRowViewModel
                {
                    Id = x.key_kinder,
                    FullName = x.fio,
                    BirthYear = x.date_r,
                    PlaceOfWork = x.placeWork,
                    Address = x.adres
                }).ToListAsync(cancellationToken)
        };
    }

    private async Task<FamilyMembersViewModel> ReloadWithPartnerAsync(int id, FamilyMembersViewModel posted, CancellationToken cancellationToken)
    {
        var page = await LoadPageAsync(id, posted.ReturnUrl, cancellationToken) ?? new FamilyMembersViewModel();
        page.Partner = posted.Partner;
        return page;
    }

    private async Task<FamilyMembersViewModel> ReloadWithRelativeAsync(int id, FamilyMembersViewModel posted, CancellationToken cancellationToken)
    {
        var page = await LoadPageAsync(id, posted.ReturnUrl, cancellationToken) ?? new FamilyMembersViewModel();
        page.RelativeForm = posted.RelativeForm;
        return page;
    }

    private async Task<FamilyMembersViewModel> ReloadWithChildAsync(int id, FamilyMembersViewModel posted, CancellationToken cancellationToken)
    {
        var page = await LoadPageAsync(id, posted.ReturnUrl, cancellationToken) ?? new FamilyMembersViewModel();
        page.ChildForm = posted.ChildForm;
        return page;
    }

    private string SafeReturnUrl(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action("Index", "Search", new { type = "ByName" })!;

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
