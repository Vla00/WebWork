using System.Security.Claims;
using Alone.Web.Models;
using Alone.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;
using MyPrograms.Data.Entities.Alone;

namespace Alone.Web.Controllers;

public sealed class CategoriesController(
    AloneDbContext dbContext,
    ILogger<CategoriesController> logger) : Controller
{
    private readonly AloneDbContext _dbContext = dbContext;
    private readonly ILogger<CategoriesController> _logger = logger;

    private static readonly string[] DisabilityGroups =
    [
        "Инвалид I группы",
        "Инвалид II группы",
        "Инвалид III группы"
    ];

    private static readonly string[] AgeCategories =
    [
        "Пенсионер ...-69 лет",
        "Пенсионер 70-79 лет",
        "Пенсионер 80-89 лет",
        "Пенсионер 90-99 лет",
        "Пенсионер 100-... лет"
    ];

    private static readonly string[][] CategoryGroups =
    [
        [
            "Одинокий", "Одиноко проживающий", "Не учитывать",
            "Пенсионер", "Не пенсионер",
            "Пенсионер ...-69 лет", "Пенсионер 70-79 лет",
            "Пенсионер 80-89 лет", "Пенсионер 90-99 лет",
            "Пенсионер 100-... лет",
            "Дети за пределами сельисполкома",
            "Дети за пределами нас. пункта",
            "Дети за пределами РБ"
        ],
        [
            "Инвалид ВОВ", "Участник ВОВ", "Узник", "СПВ", "Тыловик"
        ],
        [
            "Инвалид I группы", "Инвалид II группы", "Инвалид III группы",
            "Инвалид с детства", "Колясочник", "Инвалид по слуху",
            "Инвалид по зрению", "Средства реабилитации",
            "Нарушение опорно-двигательного аппарата",
            "Отклонения в психофизическом развитии"
        ],
        [
            "СОП",
            "Граждане пожилого возраста, злоупотребляющие спиртными напитками",
            "Граждане пожилого возраста проживающие с лицами асоциального поведения"
        ],
        [
            "Получает услуги ОСРАИ", "Получает услуги ОДПГПВ"
        ],
        [
            "Проживает в семье", "Уход по линии управления",
            "Находится на надомном обслуживании"
        ],
        [
            "Семьи, воспитывающие детей-инвалидов в возрасте до 18 лет",
            "Лица из числа детей-сирот и детей от 18 до 23 лет",
            "Лица, освободившиеся из мест лишения свободы"
        ]
    ];

    private static readonly string[] GroupTitles =
    [
        "Основное", "Ветераны", "Инвалидность", "СОП", "Услуги",
        "Прочее", "Дополнительные категории"
    ];

    [HttpGet]
    public async Task<IActionResult> Index(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();

        var model = await LoadPageAsync(id, returnUrl, cancellationToken);
        if (model is null) return NotFound();

        ViewData["Title"] = $"Категории — личное дело № {id}";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(
        int id, string categoryName, bool selected, string? returnUrl,
        CancellationToken cancellationToken)
    {
        if (id <= 0 || string.IsNullOrWhiteSpace(categoryName))
            return BadRequest();

        var record = await _dbContext.alones.FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);
        if (record is null) return NotFound();

        if (AgeCategories.Contains(categoryName, StringComparer.Ordinal))
            return BadRequest();

        var isKnown = CategoryGroups.SelectMany(x => x).Contains(categoryName, StringComparer.Ordinal);
        var exists = await _dbContext.categories.AnyAsync(
            x => x.fk_alone == id && x.category1 == categoryName, cancellationToken);

        if (!isKnown && !exists) return BadRequest();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await SetCategoryTriggerBypassAsync(true, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        try
        {
            if (selected)
            {
                if (!exists)
                    await AddCategoryAsync(record, categoryName, cancellationToken);
            }
            else if (exists)
            {
                await DeleteCategoryAsync(record, categoryName, cancellationToken);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await SetCategoryTriggerBypassAsync(false, CancellationToken.None);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = selected
                ? "Категория добавлена."
                : "Категория удалена.";
        }
        catch (Exception exception)
        {
            try
            {
                await SetCategoryTriggerBypassAsync(false, CancellationToken.None);
            }
            catch (Exception resetException)
            {
                _logger.LogError(resetException, "Не удалось сбросить контекст обхода триггеров категорий.");
            }
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка изменения категории {Category} для дела {CaseNumber}.", categoryName, id);
            TempData["ErrorMessage"] = "Не удалось изменить категорию.";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDisabilityGroup(
        int id, string? categoryName, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        if (categoryName is not null && !DisabilityGroups.Contains(categoryName, StringComparer.Ordinal))
            return BadRequest();

        var record = await _dbContext.alones.FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);
        if (record is null) return NotFound();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await SetCategoryTriggerBypassAsync(true, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        try
        {
            var current = await _dbContext.categories
                .Where(x => x.fk_alone == id && DisabilityGroups.Contains(x.category1))
                .ToListAsync(cancellationToken);

            foreach (var old in current.Where(x => x.category1 != categoryName))
            {
                await DeleteCategoryAsync(record, old.category1, cancellationToken);
            }

            if (!string.IsNullOrWhiteSpace(categoryName) &&
                !current.Any(x => x.category1 == categoryName))
            {
                await AddCategoryAsync(record, categoryName, cancellationToken);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await SetCategoryTriggerBypassAsync(false, CancellationToken.None);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = string.IsNullOrWhiteSpace(categoryName)
                ? "Группа инвалидности снята."
                : "Группа инвалидности сохранена.";
        }
        catch (Exception exception)
        {
            try
            {
                await SetCategoryTriggerBypassAsync(false, CancellationToken.None);
            }
            catch (Exception resetException)
            {
                _logger.LogError(resetException, "Не удалось сбросить контекст обхода триггеров категорий.");
            }
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка изменения группы инвалидности для дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось изменить группу инвалидности.";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetVi(
        int id, string? country, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0 || string.IsNullOrWhiteSpace(country)) return BadRequest();

        var optionExists = await _dbContext.every_sets.AnyAsync(
            x => x.tabl == "v_international" && x.name == country, cancellationToken);
        if (!optionExists) return BadRequest();

        var record = await _dbContext.alones.FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);
        if (record is null) return NotFound();

        var newValue = $"ВИ {country}";
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await SetCategoryTriggerBypassAsync(true, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        try
        {
            var oldValues = await _dbContext.categories
                .Where(x => x.fk_alone == id && x.category1.StartsWith("ВИ "))
                .ToListAsync(cancellationToken);

            foreach (var old in oldValues.Where(x => x.category1 != newValue))
                await DeleteCategoryAsync(record, old.category1, cancellationToken);

            if (!oldValues.Any(x => x.category1 == newValue))
                await AddCategoryAsync(record, newValue, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await SetCategoryTriggerBypassAsync(false, CancellationToken.None);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Категория «ВИ» сохранена.";
        }
        catch (Exception exception)
        {
            try
            {
                await SetCategoryTriggerBypassAsync(false, CancellationToken.None);
            }
            catch (Exception resetException)
            {
                _logger.LogError(resetException, "Не удалось сбросить контекст обхода триггеров категорий.");
            }
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения категории ВИ для дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось сохранить категорию «ВИ».";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVi(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        var record = await _dbContext.alones.FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);
        if (record is null) return NotFound();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await SetCategoryTriggerBypassAsync(true, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        try
        {
            var values = await _dbContext.categories
                .Where(x => x.fk_alone == id && x.category1.StartsWith("ВИ "))
                .Select(x => x.category1)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var value in values)
                await DeleteCategoryAsync(record, value, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await SetCategoryTriggerBypassAsync(false, CancellationToken.None);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Категория «ВИ» удалена.";
        }
        catch (Exception exception)
        {
            try
            {
                await SetCategoryTriggerBypassAsync(false, CancellationToken.None);
            }
            catch (Exception resetException)
            {
                _logger.LogError(resetException, "Не удалось сбросить контекст обхода триггеров категорий.");
            }
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка удаления категории ВИ для дела {CaseNumber}.", id);
            TempData["ErrorMessage"] = "Не удалось удалить категорию «ВИ».";
        }

        return RedirectToAction(nameof(Index), new { id, returnUrl = SafeReturnUrl(returnUrl) });
    }

    private async Task<CategoriesPageViewModel?> LoadPageAsync(
        int id, string? returnUrl, CancellationToken cancellationToken)
    {
        var record = await _dbContext.alones.AsNoTracking()
            .FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);
        if (record is null) return null;

        var saved = await _dbContext.categories.AsNoTracking()
            .Where(x => x.fk_alone == id)
            .Select(x => x.category1)
            .ToListAsync(cancellationToken);

        var selected = saved.ToHashSet(StringComparer.Ordinal);
        var viCategory = saved.FirstOrDefault(x => x.StartsWith("ВИ ", StringComparison.Ordinal));
        var viOptions = await _dbContext.every_sets.AsNoTracking()
            .Where(x => x.tabl == "v_international" && x.name != null)
            .OrderBy(x => x.name)
            .Select(x => x.name!)
            .ToListAsync(cancellationToken);

        var groups = new List<CategoryGroupViewModel>();
        for (var i = 0; i < CategoryGroups.Length; i++)
        {
            var items = CategoryGroups[i]
                .Where(x => !DisabilityGroups.Contains(x, StringComparer.Ordinal))
                .Select(x => new CategoryOptionViewModel
                {
                    Name = x,
                    IsSelected = selected.Contains(x),
                    IsReadOnly = AgeCategories.Contains(x, StringComparer.Ordinal)
                })
                .ToList();

            if (i == 1)
            {
                items.Add(new CategoryOptionViewModel
                {
                    Name = "ВИ",
                    IsSelected = viCategory is not null
                });
            }

            if (i == 2)
            {
                items.InsertRange(0, DisabilityGroups.Select(x => new CategoryOptionViewModel
                {
                    Name = x,
                    IsSelected = selected.Contains(x),
                    IsDisabilityGroup = true
                }));
            }

            groups.Add(new CategoryGroupViewModel { Title = GroupTitles[i], Items = items });
        }

        var known = CategoryGroups.SelectMany(x => x).ToHashSet(StringComparer.Ordinal);
        known.UnionWith(saved.Where(x => x.StartsWith("ВИ ", StringComparison.Ordinal)));
        var unknown = saved
            .Where(x => !known.Contains(x))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x)
            .Select(x => new CategoryOptionViewModel { Name = x, IsSelected = true })
            .ToList();

        if (unknown.Count > 0)
            groups.Add(new CategoryGroupViewModel { Title = "Другие сохранённые категории", Items = unknown });

        return new CategoriesPageViewModel
        {
            CaseNumber = id,
            BirthDate = record.date_ro,
            PensionDate = record.date_pens,
            CloseDate = record.date_sm,
            Age = record.date_ro.HasValue ? CategoryRules.CalculateAge(record.date_ro.Value) : null,
            ReturnUrl = SafeReturnUrl(returnUrl),
            ViCategory = viCategory,
            ViOptions = viOptions,
            Groups = groups
        };
    }

    private async Task AddCategoryAsync(alone record, string categoryName, CancellationToken cancellationToken)
    {
        _dbContext.categories.Add(new category
        {
            fk_alone = record.key_alone,
            category1 = categoryName,
            fk_user = GetCurrentUserId()
        });

        if (!record.date_sm.HasValue)
        {
            _dbContext.category_times.Add(new category_time
            {
                category = categoryName,
                date_start = DateOnly.FromDateTime(DateTime.Today),
                fk_alone = record.key_alone
            });
        }
        else
        {
            var closedPeriods = await _dbContext.category_times
                .Where(x => x.fk_alone == record.key_alone && x.date_stop == record.date_sm)
                .ToListAsync(cancellationToken);
            foreach (var period in closedPeriods)
                period.date_stop = null;
        }

        AddHistory(record.key_alone, "Добавление категории", categoryName);
    }

    private async Task DeleteCategoryAsync(alone record, string categoryName, CancellationToken cancellationToken)
    {
        var rows = await _dbContext.categories
            .Where(x => x.fk_alone == record.key_alone && x.category1 == categoryName)
            .ToListAsync(cancellationToken);
        if (rows.Count == 0) return;

        _dbContext.categories.RemoveRange(rows);

        var activePeriods = await _dbContext.category_times
            .Where(x => x.fk_alone == record.key_alone &&
                        x.category == categoryName &&
                        x.date_stop == null)
            .ToListAsync(cancellationToken);

        var startDate = activePeriods.FirstOrDefault()?.date_start;
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (startDate == today)
        {
            _dbContext.category_times.RemoveRange(activePeriods);
        }
        else if (!record.date_sm.HasValue)
        {
            foreach (var period in activePeriods)
                period.date_stop = today;
        }
        else
        {
            var allActivePeriods = await _dbContext.category_times
                .Where(x => x.fk_alone == record.key_alone && x.date_stop == null)
                .ToListAsync(cancellationToken);

            foreach (var period in allActivePeriods)
                period.date_stop = record.date_sm;
        }

        AddHistory(record.key_alone, "Удаление категории", categoryName);
    }

    private async Task SetCategoryTriggerBypassAsync(bool enabled, CancellationToken cancellationToken)
    {
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC sys.sp_set_session_context @key=N'AloneWebCategoryHandled', @value={(enabled ? 1 : 0)}",
            cancellationToken);
    }

    private int GetCurrentUserId()
    {
        var value = User.FindFirstValue("AloneUserKey");
        if (!int.TryParse(value, out var userId) || userId <= 0)
            throw new InvalidOperationException("Не удалось определить ID текущего пользователя для записи истории.");
        return userId;
    }

    private void AddHistory(int aloneId, string operation, string textOperation)
    {
        _dbContext.histories.Add(new history
        {
            dates = DateTime.Now,
            operation = operation,
            text_operation = textOperation,
            fk_speziolist = GetCurrentUserId(),
            fk_alone = aloneId
        });
    }

    private string SafeReturnUrl(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl)
            ? returnUrl!
            : Url.Action("Index", "Search", new { type = "ByName" })!;
}
