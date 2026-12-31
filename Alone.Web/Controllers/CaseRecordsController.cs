using System.Globalization;
using System.Security.Claims;
using Alone.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;
using MyPrograms.Data.Entities.Alone;

namespace Alone.Web.Controllers;

public sealed class CaseRecordsController(
    AloneDbContext dbContext,
    ILogger<CaseRecordsController> logger) : Controller
{
    private readonly AloneDbContext _dbContext = dbContext;
    private readonly ILogger<CaseRecordsController> _logger = logger;

    [HttpGet]
    public async Task<IActionResult> Survey(int id, string? returnUrl, int? editId, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();

        var model = await LoadSurveyPageAsync(id, returnUrl, cancellationToken);
        if (model is null) return NotFound();

        if (editId.HasValue)
        {
            var record = await _dbContext.surveys.AsNoTracking()
                .FirstOrDefaultAsync(x => x.key_survey == editId.Value && x.fk_alone == id, cancellationToken);
            if (record is null) return NotFound();

            model.SurveyId = record.key_survey;
            model.SpecialistId = record.fk_speziolist;
            model.SpecialistSearch = model.SpecialistOptions.FirstOrDefault(x => x.Value == record.fk_speziolist.ToString())?.Text;
            model.SurveyDate = record.date_obsl;
            model.Result = record.result;
        }

        ViewData["Title"] = $"Обследование — личное дело № {id}";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSurvey(int id, SurveyPageViewModel model, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        model.CaseNumber = id;

        if (model.SurveyDate.HasValue && model.SurveyDate.Value > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(model.SurveyDate), "Дата обследования не может быть позднее сегодняшнего дня.");

        var specialist = model.SpecialistId.HasValue
            ? await _dbContext.speziolists.AsNoTracking()
                .FirstOrDefaultAsync(x => x.key_speziolist == model.SpecialistId.Value &&
                                          x.del == false && x.typ >= 0 && x.typ <= 2, cancellationToken)
            : null;
        if (model.SpecialistId.HasValue && specialist is null)
            ModelState.AddModelError(nameof(model.SpecialistId), "Выберите действующего специалиста из списка.");

        if (!await _dbContext.alones.AnyAsync(x => x.key_alone == id, cancellationToken)) return NotFound();

        if (!ModelState.IsValid)
        {
            var page = await LoadSurveyPageAsync(id, model.ReturnUrl, cancellationToken);
            if (page is null) return NotFound();
            page.SurveyId = model.SurveyId;
            page.SpecialistId = model.SpecialistId;
            page.SpecialistSearch = model.SpecialistSearch;
            page.SurveyDate = model.SurveyDate;
            page.Result = model.Result;
            ViewData["Title"] = $"Обследование — личное дело № {id}";
            return View("Survey", page);
        }

        var userId = GetCurrentUserId();
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var date = model.SurveyDate!.Value;
            var resultText = model.Result!.Trim();
            string operation;
            string historyText;

            if (model.SurveyId.HasValue)
            {
                var record = await _dbContext.surveys
                    .FirstOrDefaultAsync(x => x.key_survey == model.SurveyId.Value && x.fk_alone == id, cancellationToken);
                if (record is null) return NotFound();

                var oldSpecialist = await _dbContext.speziolists.AsNoTracking()
                    .Where(x => x.key_speziolist == record.fk_speziolist)
                    .Select(x => x.fio).FirstOrDefaultAsync(cancellationToken) ?? "";
                var oldText = $"{record.date_obsl.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture)} {oldSpecialist}: {record.result}";
                var newText = $"{date.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture)} {specialist!.fio}: {resultText}";

                record.date_obsl = date;
                record.result = resultText;
                record.fk_speziolist = specialist.key_speziolist;
                operation = "Изменение обследования";
                historyText = $"Было: {oldText}\nСтало: {newText}";
            }
            else
            {
                _dbContext.surveys.Add(new survey
                {
                    fk_alone = id,
                    fk_speziolist = specialist!.key_speziolist,
                    date_obsl = date,
                    result = resultText
                });
                operation = "Добавление обследования";
                historyText = resultText;
            }

            AddHistory(userId, id, operation, historyText);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            TempData["SuccessMessage"] = model.SurveyId.HasValue
                ? "Запись обследования изменена."
                : "Обследование добавлено.";
            return RedirectToAction(nameof(Survey), new { id, returnUrl = SafeReturnUrl(model.ReturnUrl) });
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения обследования для личного дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось сохранить обследование. Изменения не были применены.";
            return RedirectToAction(nameof(Survey), new { id, returnUrl = SafeReturnUrl(model.ReturnUrl) });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSurvey(int id, int surveyId, string? returnUrl, CancellationToken cancellationToken)
    {
        var record = await _dbContext.surveys
            .Include(x => x.fk_speziolistNavigation)
            .FirstOrDefaultAsync(x => x.key_survey == surveyId && x.fk_alone == id, cancellationToken);
        if (record is null) return NotFound();

        var userId = GetCurrentUserId();
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var historyText = $"{record.date_obsl.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture)} {record.fk_speziolistNavigation.fio}: {record.result}";
            AddHistory(userId, id, "Удаление обследования", historyText);
            _dbContext.surveys.Remove(record);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Запись обследования удалена.";
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка удаления обследования {SurveyId}.", surveyId);
            TempData["ErrorMessage"] = "Не удалось удалить запись обследования.";
        }

        return RedirectToAction(nameof(Survey), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    [HttpGet]
    public async Task<IActionResult> Help(int id, string? returnUrl, int? editId, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();

        var model = await LoadHelpPageAsync(id, returnUrl, cancellationToken);
        if (model is null) return NotFound();

        if (editId.HasValue)
        {
            var record = await _dbContext.helps.AsNoTracking()
                .FirstOrDefaultAsync(x => x.key_help == editId.Value && x.fk_alone == id, cancellationToken);
            if (record is null) return NotFound();

            model.HelpId = record.key_help;
            model.TypeHelpId = record.fk_typeHelp;
            model.HelpDate = record.dateHelp;
            model.AdditionalInfo = record.dop;
        }

        ViewData["Title"] = $"Помощь — личное дело № {id}";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveHelp(int id, HelpPageViewModel model, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        model.CaseNumber = id;

        var type = model.TypeHelpId.HasValue
            ? await _dbContext.typeHelps.AsNoTracking()
                .FirstOrDefaultAsync(x => x.key_typeHelp == model.TypeHelpId.Value, cancellationToken)
            : null;
        if (model.TypeHelpId.HasValue && type is null)
            ModelState.AddModelError(nameof(model.TypeHelpId), "Выберите тип помощи из справочника.");

        if (!await _dbContext.alones.AnyAsync(x => x.key_alone == id, cancellationToken)) return NotFound();

        if (!ModelState.IsValid)
        {
            var page = await LoadHelpPageAsync(id, model.ReturnUrl, cancellationToken);
            if (page is null) return NotFound();
            page.HelpId = model.HelpId;
            page.TypeHelpId = model.TypeHelpId;
            page.HelpDate = model.HelpDate;
            page.AdditionalInfo = model.AdditionalInfo;
            ViewData["Title"] = $"Помощь — личное дело № {id}";
            return View("Help", page);
        }

        var userId = GetCurrentUserId();
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var date = model.HelpDate!.Value;
            var info = model.AdditionalInfo?.Trim();
            var infoForHistory = info ?? "";
            string operation;
            string historyText;

            if (model.HelpId.HasValue)
            {
                var record = await _dbContext.helps
                    .FirstOrDefaultAsync(x => x.key_help == model.HelpId.Value && x.fk_alone == id, cancellationToken);
                if (record is null) return NotFound();

                var oldType = await _dbContext.typeHelps.AsNoTracking()
                    .Where(x => x.key_typeHelp == record.fk_typeHelp)
                    .Select(x => x.typeHelp1).FirstOrDefaultAsync(cancellationToken) ?? "";
                var oldText = $"{record.dateHelp.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture)} {oldType}: {record.dop}";
                var newText = $"{date.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture)} {type!.typeHelp1}: {infoForHistory}";

                record.dateHelp = date;
                record.dop = info;
                record.fk_typeHelp = type.key_typeHelp;
                operation = "Изменена помощь";
                historyText = $"Было: {oldText} Стало: {newText}";
            }
            else
            {
                _dbContext.helps.Add(new help
                {
                    fk_alone = id,
                    fk_typeHelp = type!.key_typeHelp,
                    dateHelp = date,
                    dop = info
                });
                operation = "Добавлена помощь";
                historyText = $"{date.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture)} {type.typeHelp1}: {infoForHistory}";
            }

            AddHistory(userId, id, operation, historyText);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            TempData["SuccessMessage"] = model.HelpId.HasValue ? "Запись о помощи изменена." : "Помощь добавлена.";
            return RedirectToAction(nameof(Help), new { id, returnUrl = SafeReturnUrl(model.ReturnUrl) });
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения помощи для личного дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось сохранить запись о помощи. Изменения не были применены.";
            return RedirectToAction(nameof(Help), new { id, returnUrl = SafeReturnUrl(model.ReturnUrl) });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHelp(int id, int helpId, string? returnUrl, CancellationToken cancellationToken)
    {
        var record = await _dbContext.helps
            .Include(x => x.fk_typeHelpNavigation)
            .FirstOrDefaultAsync(x => x.key_help == helpId && x.fk_alone == id, cancellationToken);
        if (record is null) return NotFound();

        var userId = GetCurrentUserId();
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var historyText = $"{record.dateHelp.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture)} {record.fk_typeHelpNavigation.typeHelp1}: {record.dop}";
            AddHistory(userId, id, "Удалена помощь", historyText);
            _dbContext.helps.Remove(record);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Запись о помощи удалена.";
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка удаления помощи {HelpId}.", helpId);
            TempData["ErrorMessage"] = "Не удалось удалить запись о помощи.";
        }

        return RedirectToAction(nameof(Help), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    private async Task<SurveyPageViewModel?> LoadSurveyPageAsync(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        var person = await _dbContext.alones.AsNoTracking()
            .Where(x => x.key_alone == id)
            .Select(x => new { x.key_alone, x.closes })
            .FirstOrDefaultAsync(cancellationToken);
        if (person is null) return null;

        var family = await _dbContext.families.AsNoTracking()
            .Where(x => x.fk_alone == id)
            .Select(x => new { x.family1, x.name, x.surname })
            .FirstOrDefaultAsync(cancellationToken);

        var model = new SurveyPageViewModel
        {
            CaseNumber = id,
            IsClosed = person.closes == true,
            PersonName = string.Join(" ", new[] { family?.family1, family?.name, family?.surname }.Where(x => !string.IsNullOrWhiteSpace(x))),
            ReturnUrl = SafeReturnUrl(returnUrl),
            Records = await _dbContext.surveys.AsNoTracking()
                .Where(x => x.fk_alone == id)
                .OrderByDescending(x => x.date_obsl).ThenByDescending(x => x.key_survey)
                .Select(x => new SurveyRecordViewModel
                {
                    Id = x.key_survey,
                    SpecialistName = x.fk_speziolistNavigation.fio,
                    Date = x.date_obsl,
                    Result = x.result
                }).ToListAsync(cancellationToken)
        };

        var specialists = await _dbContext.speziolists.AsNoTracking()
            .Where(x => x.del == false && x.typ >= 0 && x.typ <= 2)
            .OrderBy(x => x.typ).ThenBy(x => x.fio)
            .Select(x => new { x.key_speziolist, x.fio, x.typ })
            .ToListAsync(cancellationToken);

        var specialistGroups = new Dictionary<int, SelectListGroup>
        {
            [0] = new SelectListGroup { Name = "Специалисты" },
            [1] = new SelectListGroup { Name = "Инспекторы" },
            [2] = new SelectListGroup { Name = "Соц. работники" }
        };

        model.SpecialistOptions = specialists.Select(x => new SelectListItem
        {
            Value = x.key_speziolist.ToString(),
            Text = $"{x.fio} — {specialistGroups[x.typ].Name}",
            Group = specialistGroups[x.typ]
        }).ToList();

        // Для новой записи по умолчанию выбираем текущего авторизованного пользователя,
        // если он входит в список действующих специалистов/инспекторов/соцработников.
        model.SpecialistId = int.TryParse(User.FindFirstValue("AloneUserKey"), out var currentUserId)
            ? currentUserId
            : null;
        model.SpecialistSearch = model.SpecialistOptions
            .FirstOrDefault(x => x.Value == model.SpecialistId?.ToString())?.Text;

        return model;
    }

    private async Task<HelpPageViewModel?> LoadHelpPageAsync(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        var person = await _dbContext.alones.AsNoTracking()
            .Where(x => x.key_alone == id)
            .Select(x => new { x.closes })
            .FirstOrDefaultAsync(cancellationToken);
        if (person is null) return null;

        var family = await _dbContext.families.AsNoTracking()
            .Where(x => x.fk_alone == id)
            .Select(x => new { x.family1, x.name, x.surname })
            .FirstOrDefaultAsync(cancellationToken);

        return new HelpPageViewModel
        {
            CaseNumber = id,
            IsClosed = person.closes == true,
            PersonName = string.Join(" ", new[] { family?.family1, family?.name, family?.surname }.Where(x => !string.IsNullOrWhiteSpace(x))),
            ReturnUrl = SafeReturnUrl(returnUrl),
            TypeOptions = await _dbContext.typeHelps.AsNoTracking().OrderBy(x => x.typeHelp1)
                .Select(x => new SelectListItem { Value = x.key_typeHelp.ToString(), Text = x.typeHelp1 })
                .ToListAsync(cancellationToken),
            Records = await _dbContext.helps.AsNoTracking()
                .Where(x => x.fk_alone == id)
                .OrderByDescending(x => x.dateHelp).ThenByDescending(x => x.key_help)
                .Select(x => new HelpRecordViewModel
                {
                    Id = x.key_help,
                    Type = x.fk_typeHelpNavigation.typeHelp1,
                    Date = x.dateHelp,
                    AdditionalInfo = x.dop
                }).ToListAsync(cancellationToken)
        };
    }

    private int GetCurrentUserId()
    {
        var value = User.FindFirstValue("AloneUserKey");
        if (!int.TryParse(value, out var userId) || userId <= 0)
            throw new InvalidOperationException("Не удалось определить ID текущего пользователя для записи истории.");
        return userId;
    }

    private void AddHistory(int userId, int aloneId, string operation, string textOperation)
    {
        _dbContext.histories.Add(new history
        {
            dates = DateTime.Now,
            operation = operation,
            text_operation = textOperation,
            fk_speziolist = userId,
            fk_alone = aloneId
        });
    }

    private string SafeReturnUrl(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl)
            ? returnUrl!
            : Url.Action("Index", "Search", new { type = "ByName" })!;
}
