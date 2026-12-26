using Alone.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;

namespace Alone.Web.Controllers;

public sealed class AloneController(AloneDbContext dbContext) : Controller
{
    private readonly AloneDbContext _dbContext = dbContext;

    [HttpGet]
    public async Task<IActionResult> Details(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        if (id <= 0)
            return NotFound();

        var person = await _dbContext.alones
            .AsNoTracking()
            .Include(x => x.fk_countryNavigation)
                .ThenInclude(x => x.fk_selsovetNavigation)
            .Include(x => x.adres)
                .ThenInclude(x => x.fk_everyNavigation)
            .FirstOrDefaultAsync(x => x.key_alone == id, cancellationToken);

        if (person is null)
            return NotFound();

        // Таблица family в существующей базе не имеет первичного ключа,
        // поэтому загружаем ФИО отдельным запросом, не используя Include.
        var family = await _dbContext.families
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.fk_alone == id, cancellationToken);

        var address = person.adres.FirstOrDefault();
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
            StreetType = address?.fk_everyNavigation?.name,
            Street = address?.street,
            House = address?.house,
            Housing = address?.housing,
            Apartment = address?.apartment,
            IsClosed = person.closes == true,
            ClosureDate = closure?.date_zak,
            ClosureReason = closure?.Reason,
            ClosureComment = closure?.dop
        };

        ViewData["Title"] = $"Личное дело № {id}";
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : Url.Action("Index", "Search", new { type = "ByName" });

        return View(model);
    }
}
