using Alone.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;

namespace Alone.Web.Controllers;

public sealed class SearchController : Controller
{
    private readonly AloneDbContext _dbContext;

    public SearchController(AloneDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> ByName(PersonSearchViewModel model, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Поиск по ФИО";

        if (!model.SearchSubmitted)
            return View(model);

        var familyTerm = model.Family?.Trim();
        var nameTerm = model.Name?.Trim();
        var surnameTerm = model.Surname?.Trim();

        if (!model.CaseNumber.HasValue &&
            string.IsNullOrWhiteSpace(familyTerm) &&
            string.IsNullOrWhiteSpace(nameTerm) &&
            string.IsNullOrWhiteSpace(surnameTerm) &&
            !model.BirthDate.HasValue)
        {
            model.Message = "Введите хотя бы одно значение для поиска.";
            return View(model);
        }

        var query =
            from family in _dbContext.families.AsNoTracking()
            join person in _dbContext.alones.AsNoTracking()
                on family.fk_alone equals (int?)person.key_alone
            join country in _dbContext.countries.AsNoTracking()
                on person.fk_country equals country.key_country
            select new
            {
                Family = family,
                Person = person,
                Country = country.country1
            };

        // Номер дела в старой форме имел приоритет над полями ФИО.
        if (model.CaseNumber.HasValue)
        {
            query = query.Where(x => x.Person.key_alone == model.CaseNumber.Value);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(familyTerm))
                query = query.Where(x => x.Family.family1.Contains(familyTerm));

            if (!string.IsNullOrWhiteSpace(nameTerm))
                query = query.Where(x => x.Family.name.Contains(nameTerm));

            if (!string.IsNullOrWhiteSpace(surnameTerm))
                query = query.Where(x => x.Family.surname != null &&
                                         x.Family.surname.Contains(surnameTerm));

            if (model.BirthDate.HasValue)
            {
                var birthDate = DateOnly.FromDateTime(model.BirthDate.Value);
                query = query.Where(x => x.Person.date_ro == birthDate);
            }
        }

        model.Results = await query
            .OrderBy(x => x.Family.family1)
            .ThenBy(x => x.Family.name)
            .ThenBy(x => x.Family.surname)
            .Select(x => new PersonSearchResult
            {
                CaseNumber = x.Person.key_alone,
                FullName = ((x.Family.family1 ?? "") + " " +
                            (x.Family.name ?? "") + " " +
                            (x.Family.surname ?? "")).Trim(),
                BirthDate = x.Person.date_ro,
                Country = x.Country
            })
            .ToListAsync(cancellationToken);

        if (model.Results.Count == 0)
            model.Message = "По заданным условиям ничего не найдено.";

        return View(model);
    }

    [HttpGet]
    public IActionResult Advanced()
    {
        ViewData["Title"] = "Детальный поиск";
        return View();
    }
}
