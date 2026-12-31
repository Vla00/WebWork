using System.Text;
using Alone.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;

namespace Alone.Web.Controllers;

public sealed class GeneralListsController(AloneDbContext dbContext) : Controller
{
    private readonly AloneDbContext _dbContext = dbContext;

    [HttpGet]
    public async Task<IActionResult> Surveys(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken)
    {
        var filter = NormalizeDates(fromDate, toDate);
        var rows = await GetSurveyRowsAsync(filter.FromDate, filter.ToDate, cancellationToken);
        ViewData["Title"] = "Список обследований";
        ViewData["Count"] = rows.Count;
        return View("Surveys", (filter, rows));
    }

    [HttpGet]
    public async Task<IActionResult> Helps(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken)
    {
        var filter = NormalizeDates(fromDate, toDate);
        var rows = await GetHelpRowsAsync(filter.FromDate, filter.ToDate, cancellationToken);
        ViewData["Title"] = "Список помощи";
        ViewData["Count"] = rows.Count;
        return View("Helps", (filter, rows));
    }

    [HttpGet]
    public async Task<IActionResult> ExportSurveys(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken)
    {
        var filter = NormalizeDates(fromDate, toDate);
        var rows = await GetSurveyRowsAsync(filter.FromDate, filter.ToDate, cancellationToken);
        var csv = new StringBuilder();
        AppendCsvRow(csv, "№ дела", "ФИО", "С/С", "Нас. пункт", "Адрес", "Специалист", "Дата", "Результат");
        foreach (var row in rows)
            AppendCsvRow(csv, row.CaseId.ToString(), row.FullName, row.Selsovet, row.Country, row.Address,
                row.Specialist, row.Date.ToString("dd.MM.yyyy"), row.Result);
        return File(new UTF8Encoding(true).GetBytes(csv.ToString()), "text/csv; charset=utf-8", "Список обследований.csv");
    }

    [HttpGet]
    public async Task<IActionResult> ExportHelps(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken)
    {
        var filter = NormalizeDates(fromDate, toDate);
        var rows = await GetHelpRowsAsync(filter.FromDate, filter.ToDate, cancellationToken);
        var csv = new StringBuilder();
        AppendCsvRow(csv, "№ дела", "ФИО", "С/С", "Нас. пункт", "Адрес", "Дата", "Тип помощи", "Доп. инф.");
        foreach (var row in rows)
            AppendCsvRow(csv, row.CaseId.ToString(), row.FullName, row.Selsovet, row.Country, row.Address,
                row.Date.ToString("dd.MM.yyyy"), row.HelpType, row.AdditionalInfo);
        return File(new UTF8Encoding(true).GetBytes(csv.ToString()), "text/csv; charset=utf-8", "Список помощи.csv");
    }

    private GeneralListFilterViewModel NormalizeDates(DateOnly? fromDate, DateOnly? toDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var from = fromDate ?? today;
        var to = toDate ?? today;
        if (from > to) (from, to) = (to, from);
        return new GeneralListFilterViewModel { FromDate = from, ToDate = to };
    }

    private async Task<List<SurveyListRowViewModel>> GetSurveyRowsAsync(
        DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
    {
        var data = await (
            from survey in _dbContext.surveys.AsNoTracking()
            join person in _dbContext.alones.AsNoTracking() on survey.fk_alone equals person.key_alone
            join country in _dbContext.countries.AsNoTracking() on person.fk_country equals country.key_country
            join council in _dbContext.selsovets.AsNoTracking() on country.fk_selsovet equals council.key_selsovet
            join specialist in _dbContext.speziolists.AsNoTracking() on survey.fk_speziolist equals specialist.key_speziolist
            join family in _dbContext.families.AsNoTracking() on (int?)person.key_alone equals family.fk_alone
            join address in _dbContext.adres.AsNoTracking() on (int?)person.key_alone equals address.fk_alone
            join streetType in _dbContext.every_sets.AsNoTracking() on address.fk_every equals (int?)streetType.key_every
            where survey.date_obsl >= fromDate && survey.date_obsl <= toDate
            orderby survey.date_obsl descending
            select new
            {
                CaseId = person.key_alone,
                family.family1,
                family.name,
                family.surname,
                Selsovet = council.selsovet1,
                Country = country.country1,
                StreetType = streetType.name,
                address.street,
                address.house,
                address.housing,
                address.apartment,
                Specialist = specialist.fio,
                Date = survey.date_obsl,
                survey.result
            }).ToListAsync(cancellationToken);

        return data.Select(x => new SurveyListRowViewModel
        {
            CaseId = x.CaseId,
            FullName = x.surname is null ? null : $"{x.family1} {x.name} {x.surname}",
            Selsovet = x.Selsovet,
            Country = x.Country,
            Address = FormatAddress(x.StreetType, x.street, x.house, x.housing, x.apartment),
            Specialist = x.Specialist,
            Date = x.Date,
            Result = x.result
        }).ToList();
    }

    private async Task<List<HelpListRowViewModel>> GetHelpRowsAsync(
        DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
    {
        var data = await (
            from help in _dbContext.helps.AsNoTracking()
            join person in _dbContext.alones.AsNoTracking() on help.fk_alone equals person.key_alone
            join country in _dbContext.countries.AsNoTracking() on person.fk_country equals country.key_country
            join council in _dbContext.selsovets.AsNoTracking() on country.fk_selsovet equals council.key_selsovet
            join type in _dbContext.typeHelps.AsNoTracking() on help.fk_typeHelp equals type.key_typeHelp
            join family in _dbContext.families.AsNoTracking() on (int?)person.key_alone equals family.fk_alone
            join address in _dbContext.adres.AsNoTracking() on (int?)person.key_alone equals address.fk_alone
            join streetType in _dbContext.every_sets.AsNoTracking() on address.fk_every equals (int?)streetType.key_every
            where help.dateHelp >= fromDate && help.dateHelp <= toDate
            orderby help.dateHelp descending
            select new
            {
                CaseId = person.key_alone,
                family.family1,
                family.name,
                family.surname,
                Selsovet = council.selsovet1,
                Country = country.country1,
                StreetType = streetType.name,
                address.street,
                address.house,
                address.housing,
                address.apartment,
                Date = help.dateHelp,
                HelpType = type.typeHelp1,
                AdditionalInfo = help.dop
            }).ToListAsync(cancellationToken);

        return data.Select(x => new HelpListRowViewModel
        {
            CaseId = x.CaseId,
            FullName = x.surname is null ? null : $"{x.family1} {x.name} {x.surname}",
            Selsovet = x.Selsovet,
            Country = x.Country,
            Address = FormatAddress(x.StreetType, x.street, x.house, x.housing, x.apartment),
            Date = x.Date,
            HelpType = x.HelpType,
            AdditionalInfo = x.AdditionalInfo
        }).ToList();
    }

    private static string? FormatAddress(string? streetType, string? street, int? house, string? housing, int? apartment)
    {
        // В SQL исходная функция возвращает NULL, если отсутствует тип улицы или её название.
        if (streetType is null || street is null) return null;

        var result = $"{streetType} {street}";
        if (house.HasValue) result += $" д.{house.Value}";
        if (housing is not null) result += $" корп.{housing}";
        if (apartment.HasValue) result += $" кв.{apartment.Value}";
        return result;
    }

    private static void AppendCsvRow(StringBuilder builder, params string?[] values)
    {
        builder.AppendLine(string.Join(";", values.Select(value =>
        {
            var text = value ?? "";
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        })));
    }
}