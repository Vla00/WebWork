using Alone.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;

namespace Alone.Web.Controllers;

public sealed class AloneController(
    AloneDbContext dbContext,
    ILogger<AloneController> logger) : Controller
{
    private readonly AloneDbContext _dbContext = dbContext;
    private readonly ILogger<AloneController> _logger = logger;

    [HttpGet]
    public async Task<IActionResult> Details(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0)
            return NotFound();

        var model = await LoadDetailsAsync(id, cancellationToken);
        if (model is null)
            return NotFound();

        ViewData["Title"] = $"Личное дело № {id}";
        ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0)
            return NotFound();

        var model = await LoadDetailsAsync(id, cancellationToken);
        if (model is null)
            return NotFound();

        model.IsEditing = true;
        ViewData["Title"] = $"Личное дело № {id}";
        ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);

        return View("Details", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        AloneDetailsViewModel model,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
            return NotFound();

        model.CaseNumber = id;
        model.IsEditing = true;
        model.IsClosed = await _dbContext.alones.AsNoTracking()
            .Where(x => x.key_alone == id)
            .Select(x => x.closes == true)
            .FirstOrDefaultAsync(cancellationToken);

        // Проверяем, что населённый пункт действительно относится к выбранному сельсовету.
        var country = await _dbContext.countries
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.key_country == model.CountryId &&
                     x.fk_selsovet == model.SelsovetId,
                cancellationToken);

        if (country is null)
            ModelState.AddModelError(nameof(model.CountryId), "Выберите населённый пункт из указанного сельсовета.");

        var streetType = model.StreetTypeId.HasValue
            ? await _dbContext.every_sets
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.key_every == model.StreetTypeId.Value &&
                         x.tabl == "v_international",
                    cancellationToken)
            : null;

        if (model.StreetTypeId.HasValue && streetType is null)
            ModelState.AddModelError(nameof(model.StreetTypeId), "Выберите корректный тип улицы.");

        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model, cancellationToken);
            ViewData["Title"] = $"Личное дело № {id}";
            ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);
            return View("Details", model);
        }

        var person = await _dbContext.alones
            .Include(x => x.adres)
            .FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);

        if (person is null)
            return NotFound();

        var address = person.adres.SingleOrDefault();
        if (address is null)
        {
            ModelState.AddModelError(string.Empty, "У личного дела не найдена запись адреса.");
            await PopulateLookupsAsync(model, cancellationToken);
            ViewData["Title"] = $"Личное дело № {id}";
            ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);
            return View("Details", model);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Основная запись alone.
            person.pol = model.IsMale!.Value;
            person.date_ro = model.BirthDate;
            person.fk_country = country!.key_country;
            person.phone = NullIfWhiteSpace(model.Phone);
            person.placeWork = NullIfWhiteSpace(model.PlaceWork);
            person.dop = NullIfWhiteSpace(model.AdditionalInfo);

            // Единственная запись адреса.
            address.fk_every = streetType?.key_every;
            address.street = NullIfWhiteSpace(model.Street);
            address.house = model.House;
            address.housing = NullIfWhiteSpace(model.Housing);
            address.apartment = model.Apartment;

            await _dbContext.SaveChangesAsync(cancellationToken);

            // family настроена в EF как keyless entity, поэтому обновляем её
            // параметризованным SQL через EF Core в той же транзакции.
            var affectedFamilyRows = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE [family] SET [family] = {model.Family!.Trim()}, [name] = {NullIfWhiteSpace(model.Name)}, [surname] = {NullIfWhiteSpace(model.Surname)} WHERE [fk_alone] = {id}",
                cancellationToken);

            if (affectedFamilyRows != 1)
                throw new InvalidOperationException(
                    $"Для личного дела № {id} ожидалась одна запись family, обновлено: {affectedFamilyRows}.");

            await transaction.CommitAsync(cancellationToken);

            TempData["SuccessMessage"] = "Сведения успешно сохранены.";
            return RedirectToAction(nameof(Details), new { id, returnUrl = GetReturnUrl(returnUrl) });
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения сведений личного дела {CaseNumber}.", id);

            ModelState.AddModelError(string.Empty, "Не удалось сохранить сведения. Изменения не были применены.");
            await PopulateLookupsAsync(model, cancellationToken);
            ViewData["Title"] = $"Личное дело № {id}";
            ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);
            return View("Details", model);
        }
    }


    [HttpGet]
    public async Task<IActionResult> Housing(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        var model = await LoadHousingAsync(id, cancellationToken);
        if (model is null) return NotFound();
        ViewData["Title"] = $"Жил. условия — личное дело № {id}";
        ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditHousing(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        var model = await LoadHousingAsync(id, cancellationToken);
        if (model is null) return NotFound();
        model.IsEditing = true;
        ViewData["Title"] = $"Жил. условия — личное дело № {id}";
        ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);
        return View("Housing", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditHousing(int id, HousingViewModel model, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        model.CaseNumber = id;
        model.IsEditing = true;

        if (model.WaterId.HasValue && !await _dbContext.statusWoters.AnyAsync(x => x.key_statusWoter == model.WaterId, cancellationToken))
            ModelState.AddModelError(nameof(model.WaterId), "Выберите корректный вариант водоснабжения.");
        if (model.StoveId.HasValue && !await _dbContext.statusPlita.AnyAsync(x => x.key_statusPlita == model.StoveId, cancellationToken))
            ModelState.AddModelError(nameof(model.StoveId), "Выберите корректный вариант газовой плиты.");
        if (model.SewerageId.HasValue && !await _dbContext.statusKanals.AnyAsync(x => x.key_statusKanal == model.SewerageId, cancellationToken))
            ModelState.AddModelError(nameof(model.SewerageId), "Выберите корректный вариант канализации.");
        if (model.HeatingId.HasValue && !await _dbContext.statusOtopls.AnyAsync(x => x.key_statusOtopl == model.HeatingId, cancellationToken))
            ModelState.AddModelError(nameof(model.HeatingId), "Выберите корректный вариант отопления.");

        if (!ModelState.IsValid)
        {
            await PopulateHousingLookupsAsync(model, cancellationToken);
            ViewData["Title"] = $"Жил. условия — личное дело № {id}";
            ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);
            return View("Housing", model);
        }

        if (!await _dbContext.alones.AnyAsync(x => x.key_alone == id, cancellationToken)) return NotFound();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var housingRows = await _dbContext.jilUsls.Where(x => x.fk_alone == id).ToListAsync(cancellationToken);
            if (housingRows.Count == 0)
            {
                _dbContext.jilUsls.Add(new MyPrograms.Data.Entities.Alone.jilUsl
                {
                    fk_alone = id, countRoom = model.CountRoom, place = NullIfWhiteSpace(model.Place),
                    fk_woter = model.WaterId, fk_plita = model.StoveId, fk_kanal = model.SewerageId, fk_otopl = model.HeatingId
                });
            }
            else foreach (var row in housingRows)
            {
                row.countRoom = model.CountRoom;
                row.place = NullIfWhiteSpace(model.Place);
                row.fk_woter = model.WaterId;
                row.fk_plita = model.StoveId;
                row.fk_kanal = model.SewerageId;
                row.fk_otopl = model.HeatingId;
            }

            var landRows = await _dbContext.zemelniis.Where(x => x.fk_alone == id).ToListAsync(cancellationToken);
            if (landRows.Count == 0)
            {
                _dbContext.zemelniis.Add(new MyPrograms.Data.Entities.Alone.zemelnii
                {
                    fk_alone = id, podsobn_hoz = model.HasSubsidiaryFarm, zemeln_uch = model.HasLandPlot,
                    place_zem = NullIfWhiteSpace(model.LandLocation), prius_uch = NullIfWhiteSpace(model.LandUse)
                });
            }
            else foreach (var row in landRows)
            {
                row.podsobn_hoz = model.HasSubsidiaryFarm;
                row.zemeln_uch = model.HasLandPlot;
                row.place_zem = NullIfWhiteSpace(model.LandLocation);
                row.prius_uch = NullIfWhiteSpace(model.LandUse);
            }

            var fireRows = await _dbContext.protivopojars.Where(x => x.fk_alone == id).ToListAsync(cancellationToken);
            if (fireRows.Count == 0)
            {
                _dbContext.protivopojars.Add(new MyPrograms.Data.Entities.Alone.protivopojar
                {
                    fk_alone = id, API = model.ApiStatus, ApiDate = model.ApiStatus ? model.ApiDate : null,
                    SZU = model.SzuStatus, SzuDate = model.SzuStatus ? model.SzuDate : null
                });
            }
            else foreach (var row in fireRows)
            {
                row.API = model.ApiStatus;
                row.ApiDate = model.ApiStatus ? model.ApiDate : null;
                row.SZU = model.SzuStatus;
                row.SzuDate = model.SzuStatus ? model.SzuDate : null;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = "Жилищные условия успешно сохранены.";
            return RedirectToAction(nameof(Housing), new { id, returnUrl = GetReturnUrl(returnUrl) });
        }
        catch (Exception exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Ошибка сохранения жилищных условий личного дела {CaseNumber}.", id);
            ModelState.AddModelError(string.Empty, "Не удалось сохранить жилищные условия. Изменения не были применены.");
            await PopulateHousingLookupsAsync(model, cancellationToken);
            ViewData["Title"] = $"Жил. условия — личное дело № {id}";
            ViewData["ReturnUrl"] = GetReturnUrl(returnUrl);
            return View("Housing", model);
        }
    }

    private async Task<HousingViewModel?> LoadHousingAsync(int id, CancellationToken cancellationToken)
    {
        var person = await _dbContext.alones.AsNoTracking()
            .Where(x => x.key_alone == id)
            .Select(x => new { x.closes })
            .FirstOrDefaultAsync(cancellationToken);
        if (person is null) return null;

        var family = await _dbContext.families.AsNoTracking().FirstOrDefaultAsync(x => x.fk_alone == id, cancellationToken);
        var housing = await _dbContext.jilUsls.AsNoTracking().Where(x => x.fk_alone == id)
            .Select(x => new { x.countRoom, x.place, x.fk_woter, x.fk_plita, x.fk_kanal, x.fk_otopl })
            .FirstOrDefaultAsync(cancellationToken);
        var land = await _dbContext.zemelniis.AsNoTracking().Where(x => x.fk_alone == id)
            .Select(x => new { x.podsobn_hoz, x.zemeln_uch, x.place_zem, x.prius_uch })
            .FirstOrDefaultAsync(cancellationToken);
        var fire = await _dbContext.protivopojars.AsNoTracking().Where(x => x.fk_alone == id)
            .Select(x => new { x.API, x.ApiDate, x.SZU, x.SzuDate })
            .FirstOrDefaultAsync(cancellationToken);

        var model = new HousingViewModel
        {
            CaseNumber = id,
            IsClosed = person.closes == true,
            PersonName = string.Join(" ", new[] { family?.family1, family?.name, family?.surname }.Where(x => !string.IsNullOrWhiteSpace(x))),
            CountRoom = housing?.countRoom,
            Place = housing?.place,
            WaterId = housing?.fk_woter,
            StoveId = housing?.fk_plita,
            SewerageId = housing?.fk_kanal,
            HeatingId = housing?.fk_otopl,
            HasSubsidiaryFarm = land?.podsobn_hoz == true,
            HasLandPlot = land?.zemeln_uch == true,
            LandLocation = land?.place_zem,
            LandUse = land?.prius_uch,
            ApiStatus = fire?.API == true,
            ApiDate = fire?.ApiDate,
            SzuStatus = fire?.SZU == true,
            SzuDate = fire?.SzuDate
        };
        await PopulateHousingLookupsAsync(model, cancellationToken);
        return model;
    }

    private async Task PopulateHousingLookupsAsync(HousingViewModel model, CancellationToken cancellationToken)
    {
        model.WaterOptions = await _dbContext.statusWoters.AsNoTracking().OrderBy(x => x.statusWoter1)
            .Select(x => new SelectListItem { Value = x.key_statusWoter.ToString(), Text = x.statusWoter1 }).ToListAsync(cancellationToken);
        model.StoveOptions = await _dbContext.statusPlita.AsNoTracking().OrderBy(x => x.statusPlita)
            .Select(x => new SelectListItem { Value = x.key_statusPlita.ToString(), Text = x.statusPlita }).ToListAsync(cancellationToken);
        model.SewerageOptions = await _dbContext.statusKanals.AsNoTracking().OrderBy(x => x.statusKanal1)
            .Select(x => new SelectListItem { Value = x.key_statusKanal.ToString(), Text = x.statusKanal1 }).ToListAsync(cancellationToken);
        model.HeatingOptions = await _dbContext.statusOtopls.AsNoTracking().OrderBy(x => x.statusOtopl1)
            .Select(x => new SelectListItem { Value = x.key_statusOtopl.ToString(), Text = x.statusOtopl1 }).ToListAsync(cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> Countries(int selsovetId, CancellationToken cancellationToken)
    {
        var countries = await _dbContext.countries
            .AsNoTracking()
            .Where(x => x.fk_selsovet == selsovetId)
            .OrderBy(x => x.country1)
            .Select(x => new { id = x.key_country, name = x.country1 })
            .ToListAsync(cancellationToken);

        return Json(countries);
    }

    private async Task<AloneDetailsViewModel?> LoadDetailsAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var person = await _dbContext.alones
            .AsNoTracking()
            .Include(x => x.fk_countryNavigation)
                .ThenInclude(x => x.fk_selsovetNavigation)
            .Include(x => x.adres)
                .ThenInclude(x => x.fk_everyNavigation)
            .FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);

        if (person is null)
            return null;

        // Таблица family не имеет первичного ключа в существующей базе,
        // поэтому загружаем ФИО отдельным запросом.
        var family = await _dbContext.families
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.fk_alone == id, cancellationToken);

        var address = person.adres.SingleOrDefault();

        var closure = person.closes == true
            ? await _dbContext.zakrities
                .AsNoTracking()
                .Where(x => x.fk_alone == id)
                .OrderByDescending(x => x.date_zak)
                .ThenByDescending(x => x.dates)
                .Select(x => new
                {
                    x.date_zak,
                    Reason = x.fk_every_setNavigation != null
                        ? x.fk_every_setNavigation.name
                        : null,
                    x.dop
                })
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var model = new AloneDetailsViewModel
        {
            CaseNumber = person.key_alone,
            Family = family?.family1,
            Name = family?.name,
            Surname = family?.surname,
            IsMale = person.pol,
            BirthDate = person.date_ro,
            PensionDate = person.date_pens,
            Phone = person.phone,
            PlaceWork = person.placeWork,
            AdditionalInfo = person.dop,
            Selsovet = person.fk_countryNavigation?.fk_selsovetNavigation?.selsovet1,
            Country = person.fk_countryNavigation?.country1,
            SelsovetId = person.fk_countryNavigation?.fk_selsovet,
            CountryId = person.fk_country,
            StreetType = address?.fk_everyNavigation?.name,
            StreetTypeId = address?.fk_every,
            Street = address?.street,
            House = address?.house,
            Housing = address?.housing,
            Apartment = address?.apartment,
            IsClosed = person.closes == true,
            ClosureDate = closure?.date_zak,
            ClosureReason = closure?.Reason,
            ClosureComment = closure?.dop
        };

        await PopulateLookupsAsync(model, cancellationToken);
        return model;
    }

    private async Task PopulateLookupsAsync(
        AloneDetailsViewModel model,
        CancellationToken cancellationToken)
    {
        model.SelsovetOptions = await _dbContext.selsovets
            .AsNoTracking()
            .OrderBy(x => x.selsovet1)
            .Select(x => new SelectListItem
            {
                Value = x.key_selsovet.ToString(),
                Text = x.selsovet1
            })
            .ToListAsync(cancellationToken);

        model.CountryOptions = await _dbContext.countries
            .AsNoTracking()
            .Where(x => x.fk_selsovet == (model.SelsovetId ?? 0))
            .OrderBy(x => x.country1)
            .Select(x => new SelectListItem
            {
                Value = x.key_country.ToString(),
                Text = x.country1
            })
            .ToListAsync(cancellationToken);

        model.StreetTypeOptions = await _dbContext.every_sets
            .AsNoTracking()
            .Where(x => x.tabl == "v_international" && x.name != null)
            .OrderBy(x => x.name)
            .Select(x => new SelectListItem
            {
                Value = x.key_every.ToString(),
                Text = x.name!
            })
            .ToListAsync(cancellationToken);
    }

    private string GetReturnUrl(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl)
            ? returnUrl!
            : Url.Action("Index", "Search", new { type = "ByName" })!;

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
