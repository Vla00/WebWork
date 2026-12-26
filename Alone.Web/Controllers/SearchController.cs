using Alone.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;

namespace Alone.Web.Controllers;

public sealed class SearchController(AloneDbContext dbContext) : Controller
{
    private readonly AloneDbContext _dbContext = dbContext;

    [HttpGet]
    public async Task<IActionResult> Index(string type, PersonSearchViewModel model, CancellationToken cancellationToken)
    {
        type = string.IsNullOrWhiteSpace(type) ? "ByName" : type;
        ViewData["SearchType"] = type;
        ViewData["Title"] = type == "Advanced" ? "Детальный поиск" : "Поиск по ФИО";

        if (type != "ByName")
        {
            model.Results.Clear();
            model.Message = "Детальный поиск будет подключен следующим этапом.";
            return View("Index", model);
        }

        if (!model.SearchSubmitted)
            return View("Index", model);

        var familyTerm = Normalize(model.Family);
        var nameTerm = Normalize(model.Name);
        var surnameTerm = Normalize(model.Surname);

        if (!model.CaseNumber.HasValue &&
            familyTerm is null &&
            nameTerm is null &&
            surnameTerm is null &&
            !model.BirthDate.HasValue)
        {
            model.Message = "Введите хотя бы одно значение для поиска.";
            return View("Index", model);
        }

        // Повторяет условия SearchFamily: если поле поиска не задано,
        // соответствующее поле в таблице family всё равно должно быть заполнено.
        var query =
            from family in _dbContext.families.AsNoTracking()
            join person in _dbContext.alones.AsNoTracking()
                on family.fk_alone equals (int?)person.key_alone
            join country in _dbContext.countries.AsNoTracking()
                on person.fk_country equals country.key_country
            join selsovet in _dbContext.selsovets.AsNoTracking()
                on country.fk_selsovet equals selsovet.key_selsovet
            join address in _dbContext.adres.AsNoTracking()
                on (int?)person.key_alone equals address.fk_alone
            join addressType in _dbContext.every_sets.AsNoTracking()
                on address.fk_every equals (int?)addressType.key_every
            join fire in _dbContext.protivopojars.AsNoTracking()
                on person.key_alone equals fire.fk_alone into fireGroup
            from fire in fireGroup.DefaultIfEmpty()
            join closure in _dbContext.zakrities.AsNoTracking()
                on (int?)person.key_alone equals closure.fk_alone into closureGroup
            from closure in closureGroup.DefaultIfEmpty()
            select new
            {
                Family = family,
                Person = person,
                Country = country.country1,
                Selsovet = selsovet.selsovet1,
                Address = address,
                AddressType = addressType.name,
                ApiDate = fire == null ? (int?)null : fire.ApiDate,
                SzuDate = fire == null ? (int?)null : fire.SzuDate,
                ClosureDate = closure == null ? (DateOnly?)null : closure.date_zak
            };

        // В старой форме номер дела имел приоритет над остальными параметрами.
        if (model.CaseNumber.HasValue)
        {
            query = query.Where(x => x.Person.key_alone == model.CaseNumber.Value);
        }
        else
        {
            query = query.Where(x =>
                (familyTerm != null
                    ? EF.Functions.Like(
                        EF.Functions.Collate(x.Family.family1!, "Cyrillic_General_CI_AI"),
                        familyTerm + "%")
                    : x.Family.family1 != null) &&
                (nameTerm != null
                    ? EF.Functions.Like(
                        EF.Functions.Collate(x.Family.name!, "Cyrillic_General_CI_AI"),
                        nameTerm + "%")
                    : x.Family.name != null) &&
                (surnameTerm != null
                    ? EF.Functions.Like(
                        EF.Functions.Collate(x.Family.surname!, "Cyrillic_General_CI_AI"),
                        surnameTerm + "%")
                    : x.Family.surname != null));

            if (model.BirthDate.HasValue)
            {
                var birthDate = DateOnly.FromDateTime(model.BirthDate.Value);
                query = query.Where(x => x.Person.date_ro == birthDate);
            }
        }

        model.Results = await query
            .GroupBy(x => new
            {
                x.Person.key_alone,
                x.Family.family1,
                x.Family.name,
                x.Family.surname,
                x.Person.date_ro,
                x.Selsovet,
                x.Country,
                x.Address.street,
                x.Address.house,
                x.Address.housing,
                x.Address.apartment,
                x.AddressType,
                x.ApiDate,
                x.SzuDate,
                x.Person.closes
            })
            .Select(group => new PersonSearchResult
            {
                CaseNumber = group.Key.key_alone,
                FullName = ((group.Key.family1 ?? "") + " " +
                            (group.Key.name ?? "") + " " +
                            (group.Key.surname ?? "")).Trim(),
                BirthDate = group.Key.date_ro,
                Selsovet = group.Key.Selsovet,
                Country = group.Key.Country,
                Address = group.Key.AddressType == null || group.Key.street == null
                    ? null
                    : group.Key.AddressType + " " + group.Key.street +
                      (group.Key.house.HasValue ? " д." + group.Key.house.Value : "") +
                      (group.Key.housing != null ? " корп." + group.Key.housing : "") +
                      (group.Key.apartment.HasValue ? " кв." + group.Key.apartment.Value : ""),
                ApiDate = group.Key.ApiDate,
                SzuDate = group.Key.SzuDate,
                ClosureDate = group.Key.closes == true
                    ? group.Max(x => x.ClosureDate)
                    : null
            })
            .OrderBy(x => x.FullName)
            .ThenBy(x => x.CaseNumber)
            .ToListAsync(cancellationToken);

        if (model.Results.Count == 0)
            model.Message = "По заданным условиям ничего не найдено.";

        return View("Index", model);
    }

    [HttpGet]
    public IActionResult ByName(PersonSearchViewModel model)
    {
        return RedirectToAction(nameof(Index), new
        {
            type = "ByName",
            model.Family,
            model.Name,
            model.Surname,
            model.BirthDate,
            model.CaseNumber,
            model.SearchSubmitted
        });
    }

    [HttpGet]
    public IActionResult Advanced()
    {
        return RedirectToAction(nameof(Index), new { type = "Advanced" });
    }

    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
