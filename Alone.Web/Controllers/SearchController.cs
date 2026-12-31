using System.Text;
using Alone.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Alone;

namespace Alone.Web.Controllers;

public sealed class SearchController(AloneDbContext dbContext) : Controller
{
    private const int PageSize = 50;
    private readonly AloneDbContext _dbContext = dbContext;

    [HttpGet]
    public async Task<IActionResult> Index(string? type, PersonSearchViewModel model, CancellationToken cancellationToken)
    {
        type = string.IsNullOrWhiteSpace(type) ? "ByName" : type;
        ViewData["SearchType"] = type;
        ViewData["Title"] = type switch
        {
            "SurveyList" => "Список обследований",
            "HelpList" => "Список помощи",
            "Advanced" => "Детальный поиск",
            "NoIdentAll" => "Неподтвержденные граждане",
            "NoIdentPens" => "Неподтвержденные данные с категорией «Пенсионер»",
            "GetUznik" => "Узники",
            "GetGissz" => "Отсутствуют в программе",
            _ => "Поиск по ФИО"
        };


        if (type is "NoIdentAll" or "NoIdentPens" or "GetUznik" or "GetGissz")
        {
            model.SearchSubmitted = true;
            model.Page = Math.Max(1, model.Page);
            model.PageSize = PageSize;
            model.SortDirection = string.Equals(model.SortDirection, "asc", StringComparison.OrdinalIgnoreCase) ? "asc" : "desc";
            model.SortColumn ??= 1;

            IQueryable<PreparedSelectionRowViewModel> preparedQuery;
            if (type == "GetGissz")
            {
                preparedQuery =
                    from person in _dbContext.piple_GISSZs.AsNoTracking()
                    join country in _dbContext.countries.AsNoTracking() on person.fk_country equals (int?)country.key_country
                    join streetType in _dbContext.every_sets.AsNoTracking() on person.typeAdr equals streetType.key_every.ToString()
                    select new PreparedSelectionRowViewModel
                    {
                        CaseId = null,
                        FullName = person.fio,
                        BirthDate = person.date_ro,
                        Country = country.country1,
                        Address = streetType.name == null || person.street == null ? null :
                            streetType.name + " " + person.street +
                            (person.house.HasValue ? " д." + person.house.Value : "") +
                            (person.housing.HasValue && person.housing.Value > 0 ? " корп." + person.housing.Value : "") +
                            (person.apartament != null ? " кв." + person.apartament : ""),
                        PensionDate = person.date_pens
                    };
            }
            else
            {
                var requiredCategory = type == "NoIdentPens" ? "Пенсионер" : "Узник";
                var people =
                    from person in _dbContext.alones.AsNoTracking()
                    join family in _dbContext.families.AsNoTracking() on person.key_alone equals (int?)family.fk_alone
                    join country in _dbContext.countries.AsNoTracking() on person.fk_country equals country.key_country
                    join council in _dbContext.selsovets.AsNoTracking() on country.fk_selsovet equals council.key_selsovet
                    join address in _dbContext.adres.AsNoTracking() on (int?)person.key_alone equals address.fk_alone
                    join streetType in _dbContext.every_sets.AsNoTracking() on address.fk_every equals (int?)streetType.key_every
                    where person.closes == false
                    select new
                    {
                        Person = person,
                        Family = family,
                        Country = country.country1,
                        Council = council.selsovet1,
                        Address = address,
                        StreetType = streetType.name
                    };

                if (type == "NoIdentAll" || type == "NoIdentPens")
                    people = people.Where(x => x.Person.identitys == null);
                if (type is "NoIdentPens" or "GetUznik")
                    people = people.Where(x => _dbContext.categories.Any(category =>
                        category.fk_alone == x.Person.key_alone && category.category1 == requiredCategory));

                preparedQuery = people.Select(x => new PreparedSelectionRowViewModel
                {
                    CaseId = x.Person.key_alone,
                    FullName = x.Family.family1 == null || x.Family.name == null || x.Family.surname == null
                        ? null : x.Family.family1 + " " + x.Family.name + " " + x.Family.surname,
                    BirthDate = x.Person.date_ro,
                    Selsovet = x.Council,
                    Country = x.Country,
                    Address = x.StreetType == null || x.Address.street == null ? null :
                        x.StreetType + " " + x.Address.street +
                        (x.Address.house.HasValue ? " д." + x.Address.house.Value : "") +
                        (x.Address.housing != null ? " корп." + x.Address.housing : "") +
                        (x.Address.apartment.HasValue ? " кв." + x.Address.apartment.Value : "")
                });
            }

            if (!string.IsNullOrWhiteSpace(model.PreparedFilterCouncil))
                preparedQuery = preparedQuery.Where(x => x.Selsovet == model.PreparedFilterCouncil);
            if (!string.IsNullOrWhiteSpace(model.PreparedFilterCountry))
                preparedQuery = preparedQuery.Where(x => x.Country == model.PreparedFilterCountry);

            model.PreparedCouncilOptions = await preparedQuery.Where(x => x.Selsovet != null)
                .Select(x => x.Selsovet!).Distinct().OrderBy(x => x).ToListAsync(cancellationToken);
            model.PreparedCountryOptions = await preparedQuery.Where(x => x.Country != null)
                .Select(x => x.Country!).Distinct().OrderBy(x => x).ToListAsync(cancellationToken);

            model.TotalCount = await preparedQuery.CountAsync(cancellationToken);
            model.Page = Math.Min(model.Page, Math.Max(1, (int)Math.Ceiling(model.TotalCount / (double)PageSize)));
            var orderedPrepared = (model.SortColumn ?? 1) switch
            {
                0 => model.SortDirection == "asc" ? preparedQuery.OrderBy(x => x.CaseId) : preparedQuery.OrderByDescending(x => x.CaseId),
                2 => model.SortDirection == "asc" ? preparedQuery.OrderBy(x => x.BirthDate) : preparedQuery.OrderByDescending(x => x.BirthDate),
                3 => model.SortDirection == "asc" ? preparedQuery.OrderBy(x => x.Selsovet) : preparedQuery.OrderByDescending(x => x.Selsovet),
                4 => model.SortDirection == "asc" ? preparedQuery.OrderBy(x => x.Country) : preparedQuery.OrderByDescending(x => x.Country),
                5 => model.SortDirection == "asc" ? preparedQuery.OrderBy(x => x.Address) : preparedQuery.OrderByDescending(x => x.Address),
                6 => model.SortDirection == "asc" ? preparedQuery.OrderBy(x => x.PensionDate) : preparedQuery.OrderByDescending(x => x.PensionDate),
                _ => model.SortDirection == "asc" ? preparedQuery.OrderBy(x => x.FullName) : preparedQuery.OrderByDescending(x => x.FullName)
            };
            model.PreparedSelectionResults = await orderedPrepared.ThenBy(x => x.FullName)
                .Skip((model.Page - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
            if (model.TotalCount == 0) model.Message = "По выбранной готовой выборке записи не найдены.";
            return View("Index", model);
        }

        if (type is "SurveyList" or "HelpList")
        {
            model.SearchSubmitted = true;
            model.Page = Math.Max(1, model.Page);
            model.PageSize = PageSize;
            var today = DateOnly.FromDateTime(DateTime.Today);
            var startDate = model.FromDate ?? today;
            var endDate = model.ToDate ?? today;
            if (startDate > endDate) (startDate, endDate) = (endDate, startDate);
            model.FromDate = startDate;
            model.ToDate = endDate;

            model.SortDirection = string.Equals(model.SortDirection, "asc", StringComparison.OrdinalIgnoreCase) ? "asc" : "desc";
            model.SortColumn ??= type == "SurveyList" ? 6 : 5;

            if (type == "SurveyList")
            {
                // Получаем все варианты фильтров одним компактным запросом.
                // Не используем BuildSurveyQuery: для списка вариантов не нужны адрес,
                // дата закрытия и остальные вычисляемые поля строки обследования.
                var optionRows = await (
                    from survey in _dbContext.surveys.AsNoTracking()
                    join person in _dbContext.alones.AsNoTracking() on survey.fk_alone equals person.key_alone
                    join country in _dbContext.countries.AsNoTracking() on person.fk_country equals country.key_country
                    join council in _dbContext.selsovets.AsNoTracking() on country.fk_selsovet equals council.key_selsovet
                    join specialist in _dbContext.speziolists.AsNoTracking() on survey.fk_speziolist equals specialist.key_speziolist
                    join family in _dbContext.families.AsNoTracking() on (int?)person.key_alone equals family.fk_alone
                    join address in _dbContext.adres.AsNoTracking() on (int?)person.key_alone equals address.fk_alone
                    join streetType in _dbContext.every_sets.AsNoTracking() on address.fk_every equals (int?)streetType.key_every
                    where survey.date_obsl >= startDate && survey.date_obsl <= endDate
                    select new
                    {
                        Selsovet = council.selsovet1,
                        Country = country.country1,
                        Specialist = specialist.fio,
                        Result = survey.result
                    })
                    .Distinct()
                    .ToListAsync(cancellationToken);

                model.CouncilOptions = optionRows.Where(x => x.Selsovet != null).Select(x => x.Selsovet!).Distinct().OrderBy(x => x).ToList();
                model.CountryOptions = optionRows.Where(x => x.Country != null).Select(x => x.Country!).Distinct().OrderBy(x => x).ToList();
                model.SpecialistOptions = optionRows.Where(x => x.Specialist != null).Select(x => x.Specialist!).Distinct().OrderBy(x => x).ToList();
                model.ResultOptions = optionRows.Where(x => x.Result != null).Select(x => x.Result!).Distinct().OrderBy(x => x).ToList();

                var query = BuildSurveyQuery(startDate, endDate);

                if (model.FilterCouncil.Count > 0) query = query.Where(x => x.Selsovet != null && model.FilterCouncil.Contains(x.Selsovet));
                if (model.FilterCountry.Count > 0) query = query.Where(x => x.Country != null && model.FilterCountry.Contains(x.Country));
                if (model.FilterSpecialist.Count > 0) query = query.Where(x => x.Specialist != null && model.FilterSpecialist.Contains(x.Specialist));
                if (model.FilterResult.Count > 0) query = query.Where(x => x.Result != null && model.FilterResult.Contains(x.Result));

                model.TotalCount = await query.CountAsync(cancellationToken);
                model.Page = Math.Min(model.Page, Math.Max(1, (int)Math.Ceiling(model.TotalCount / (double)PageSize)));
                IOrderedQueryable<SurveyListRowViewModel> ordered = (model.SortColumn ?? 6) switch
                {
                    0 => model.SortDirection == "asc" ? query.OrderBy(x => x.CaseId) : query.OrderByDescending(x => x.CaseId),
                    1 => model.SortDirection == "asc" ? query.OrderBy(x => x.FullName) : query.OrderByDescending(x => x.FullName),
                    2 => model.SortDirection == "asc" ? query.OrderBy(x => x.Selsovet) : query.OrderByDescending(x => x.Selsovet),
                    3 => model.SortDirection == "asc" ? query.OrderBy(x => x.Country) : query.OrderByDescending(x => x.Country),
                    4 => model.SortDirection == "asc" ? query.OrderBy(x => x.Address) : query.OrderByDescending(x => x.Address),
                    5 => model.SortDirection == "asc" ? query.OrderBy(x => x.Specialist) : query.OrderByDescending(x => x.Specialist),
                    7 => model.SortDirection == "asc" ? query.OrderBy(x => x.Result) : query.OrderByDescending(x => x.Result),
                    _ => model.SortDirection == "asc" ? query.OrderBy(x => x.Date) : query.OrderByDescending(x => x.Date)
                };
                model.SurveyResults = await ordered.ThenBy(x => x.CaseId)
                    .Skip((model.Page - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
            }
            else
            {
                // Варианты фильтров загружаем одним запросом без вычисления адреса
                // и даты закрытия, которые не нужны для построения выпадающих списков.
                var optionRows = await (
                    from help in _dbContext.helps.AsNoTracking()
                    join person in _dbContext.alones.AsNoTracking() on help.fk_alone equals person.key_alone
                    join country in _dbContext.countries.AsNoTracking() on person.fk_country equals country.key_country
                    join council in _dbContext.selsovets.AsNoTracking() on country.fk_selsovet equals council.key_selsovet
                    join helpType in _dbContext.typeHelps.AsNoTracking() on help.fk_typeHelp equals helpType.key_typeHelp
                    join family in _dbContext.families.AsNoTracking() on (int?)person.key_alone equals family.fk_alone
                    join address in _dbContext.adres.AsNoTracking() on (int?)person.key_alone equals address.fk_alone
                    join streetType in _dbContext.every_sets.AsNoTracking() on address.fk_every equals (int?)streetType.key_every
                    where help.dateHelp >= startDate && help.dateHelp <= endDate
                    select new
                    {
                        Selsovet = council.selsovet1,
                        Country = country.country1,
                        HelpType = helpType.typeHelp1
                    })
                    .Distinct()
                    .ToListAsync(cancellationToken);

                model.CouncilOptions = optionRows.Where(x => x.Selsovet != null).Select(x => x.Selsovet!).Distinct().OrderBy(x => x).ToList();
                model.CountryOptions = optionRows.Where(x => x.Country != null).Select(x => x.Country!).Distinct().OrderBy(x => x).ToList();
                model.HelpTypeOptions = optionRows.Where(x => x.HelpType != null).Select(x => x.HelpType!).Distinct().OrderBy(x => x).ToList();

                var query = BuildHelpQuery(startDate, endDate);

                if (model.FilterCouncil.Count > 0) query = query.Where(x => x.Selsovet != null && model.FilterCouncil.Contains(x.Selsovet));
                if (model.FilterCountry.Count > 0) query = query.Where(x => x.Country != null && model.FilterCountry.Contains(x.Country));
                if (model.FilterHelpType.Count > 0) query = query.Where(x => x.HelpType != null && model.FilterHelpType.Contains(x.HelpType));

                model.TotalCount = await query.CountAsync(cancellationToken);
                model.Page = Math.Min(model.Page, Math.Max(1, (int)Math.Ceiling(model.TotalCount / (double)PageSize)));
                IOrderedQueryable<HelpListRowViewModel> ordered = (model.SortColumn ?? 5) switch
                {
                    0 => model.SortDirection == "asc" ? query.OrderBy(x => x.CaseId) : query.OrderByDescending(x => x.CaseId),
                    1 => model.SortDirection == "asc" ? query.OrderBy(x => x.FullName) : query.OrderByDescending(x => x.FullName),
                    2 => model.SortDirection == "asc" ? query.OrderBy(x => x.Selsovet) : query.OrderByDescending(x => x.Selsovet),
                    3 => model.SortDirection == "asc" ? query.OrderBy(x => x.Country) : query.OrderByDescending(x => x.Country),
                    4 => model.SortDirection == "asc" ? query.OrderBy(x => x.Address) : query.OrderByDescending(x => x.Address),
                    6 => model.SortDirection == "asc" ? query.OrderBy(x => x.HelpType) : query.OrderByDescending(x => x.HelpType),
                    7 => model.SortDirection == "asc" ? query.OrderBy(x => x.AdditionalInfo) : query.OrderByDescending(x => x.AdditionalInfo),
                    _ => model.SortDirection == "asc" ? query.OrderBy(x => x.Date) : query.OrderByDescending(x => x.Date)
                };
                model.HelpResults = await ordered.ThenBy(x => x.CaseId)
                    .Skip((model.Page - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
            }

            return View("Index", model);
        }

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

        if (!model.CaseNumber.HasValue && familyTerm is null && nameTerm is null &&
            surnameTerm is null && !model.BirthDate.HasValue)
        {
            model.Message = "Введите хотя бы одно значение для поиска.";
            return View("Index", model);
        }

        var personQuery =
            from family in _dbContext.families.AsNoTracking()
            join person in _dbContext.alones.AsNoTracking() on family.fk_alone equals (int?)person.key_alone
            join country in _dbContext.countries.AsNoTracking() on person.fk_country equals country.key_country
            join selsovet in _dbContext.selsovets.AsNoTracking() on country.fk_selsovet equals selsovet.key_selsovet
            join address in _dbContext.adres.AsNoTracking() on (int?)person.key_alone equals address.fk_alone
            join addressType in _dbContext.every_sets.AsNoTracking() on address.fk_every equals (int?)addressType.key_every
            join fireRow in _dbContext.protivopojars.AsNoTracking() on person.key_alone equals fireRow.fk_alone into fireGroup
            from fire in fireGroup.DefaultIfEmpty()
            join closureRow in _dbContext.zakrities.AsNoTracking() on (int?)person.key_alone equals closureRow.fk_alone into closureGroup
            from closure in closureGroup.DefaultIfEmpty()
            select new
            {
                Family = family, Person = person, Country = country.country1,
                Selsovet = selsovet.selsovet1, Address = address, AddressType = addressType.name,
                ApiDate = fire == null ? (int?)null : fire.ApiDate,
                SzuDate = fire == null ? (int?)null : fire.SzuDate,
                ClosureDate = closure == null ? (DateOnly?)null : closure.date_zak
            };

        if (model.CaseNumber.HasValue)
            personQuery = personQuery.Where(x => x.Person.key_alone == model.CaseNumber.Value);
        else
        {
            personQuery = personQuery.Where(x =>
                (familyTerm != null ? EF.Functions.Like(EF.Functions.Collate(x.Family.family1!, "Cyrillic_General_CI_AI"), familyTerm + "%") : x.Family.family1 != null) &&
                (nameTerm != null ? EF.Functions.Like(EF.Functions.Collate(x.Family.name!, "Cyrillic_General_CI_AI"), nameTerm + "%") : x.Family.name != null) &&
                (surnameTerm != null ? EF.Functions.Like(EF.Functions.Collate(x.Family.surname!, "Cyrillic_General_CI_AI"), surnameTerm + "%") : x.Family.surname != null));
            if (model.BirthDate.HasValue)
            {
                var birthDate = DateOnly.FromDateTime(model.BirthDate.Value);
                personQuery = personQuery.Where(x => x.Person.date_ro == birthDate);
            }
        }

        model.Results = await personQuery
            .GroupBy(x => new
            {
                x.Person.key_alone, x.Family.family1, x.Family.name, x.Family.surname,
                x.Person.date_ro, x.Selsovet, x.Country, x.Address.street, x.Address.house,
                x.Address.housing, x.Address.apartment, x.AddressType, x.ApiDate, x.SzuDate, x.Person.closes
            })
            .Select(g => new PersonSearchResult
            {
                CaseNumber = g.Key.key_alone,
                FullName = ((g.Key.family1 ?? "") + " " + (g.Key.name ?? "") + " " + (g.Key.surname ?? "")).Trim(),
                BirthDate = g.Key.date_ro,
                Selsovet = g.Key.Selsovet,
                Country = g.Key.Country,
                Address = g.Key.AddressType == null || g.Key.street == null ? null :
                    g.Key.AddressType + " " + g.Key.street +
                    (g.Key.house.HasValue ? " д." + g.Key.house.Value : "") +
                    (g.Key.housing != null ? " корп." + g.Key.housing : "") +
                    (g.Key.apartment.HasValue ? " кв." + g.Key.apartment.Value : ""),
                ApiDate = g.Key.ApiDate,
                SzuDate = g.Key.SzuDate,
                ClosureDate = g.Key.closes == true ? g.Max(x => x.ClosureDate) : null
            })
            .OrderBy(x => x.FullName).ThenBy(x => x.CaseNumber)
            .ToListAsync(cancellationToken);

        if (model.Results.Count == 0) model.Message = "По заданным условиям ничего не найдено.";
        return View("Index", model);
    }

    private IQueryable<SurveyListRowViewModel> BuildSurveyQuery(DateOnly fromDate, DateOnly toDate) =>
        from survey in _dbContext.surveys.AsNoTracking()
        join person in _dbContext.alones.AsNoTracking() on survey.fk_alone equals person.key_alone
        join country in _dbContext.countries.AsNoTracking() on person.fk_country equals country.key_country
        join council in _dbContext.selsovets.AsNoTracking() on country.fk_selsovet equals council.key_selsovet
        join specialist in _dbContext.speziolists.AsNoTracking() on survey.fk_speziolist equals specialist.key_speziolist
        join family in _dbContext.families.AsNoTracking() on (int?)person.key_alone equals family.fk_alone
        join address in _dbContext.adres.AsNoTracking() on (int?)person.key_alone equals address.fk_alone
        join streetType in _dbContext.every_sets.AsNoTracking() on address.fk_every equals (int?)streetType.key_every
        where survey.date_obsl >= fromDate && survey.date_obsl <= toDate
        select new SurveyListRowViewModel
        {
            CaseId = person.key_alone,
            FullName = family.family1 == null || family.name == null || family.surname == null
                ? null
                : family.family1 + " " + family.name + " " + family.surname,
            Selsovet = council.selsovet1,
            Country = country.country1,
            Address = streetType.name == null || address.street == null
                ? null
                : streetType.name + " " + address.street +
                (address.house.HasValue ? " д." + address.house.Value : "") +
                (address.housing != null ? " корп." + address.housing : "") +
                (address.apartment.HasValue ? " кв." + address.apartment.Value : ""),
            BirthDate = person.date_ro,
            ClosureDate = person.closes == true
                ? _dbContext.zakrities.Where(z => z.fk_alone == (int?)person.key_alone)
                    .Select(z => (DateOnly?)z.date_zak).Max()
                : null,
            IsClosed = person.closes == true,
            Specialist = specialist.fio,
            Date = survey.date_obsl,
            Result = survey.result
        };

    private IQueryable<HelpListRowViewModel> BuildHelpQuery(DateOnly fromDate, DateOnly toDate) =>
        from help in _dbContext.helps.AsNoTracking()
        join person in _dbContext.alones.AsNoTracking() on help.fk_alone equals person.key_alone
        join country in _dbContext.countries.AsNoTracking() on person.fk_country equals country.key_country
        join council in _dbContext.selsovets.AsNoTracking() on country.fk_selsovet equals council.key_selsovet
        join helpType in _dbContext.typeHelps.AsNoTracking() on help.fk_typeHelp equals helpType.key_typeHelp
        join family in _dbContext.families.AsNoTracking() on (int?)person.key_alone equals family.fk_alone
        join address in _dbContext.adres.AsNoTracking() on (int?)person.key_alone equals address.fk_alone
        join streetType in _dbContext.every_sets.AsNoTracking() on address.fk_every equals (int?)streetType.key_every
        where help.dateHelp >= fromDate && help.dateHelp <= toDate
        select new HelpListRowViewModel
        {
            CaseId = person.key_alone,
            FullName = family.family1 == null || family.name == null || family.surname == null
                ? null
                : family.family1 + " " + family.name + " " + family.surname,
            Selsovet = council.selsovet1,
            Country = country.country1,
            Address = streetType.name == null || address.street == null
                ? null
                : streetType.name + " " + address.street +
                (address.house.HasValue ? " д." + address.house.Value : "") +
                (address.housing != null ? " корп." + address.housing : "") +
                (address.apartment.HasValue ? " кв." + address.apartment.Value : ""),
            BirthDate = person.date_ro,
            ClosureDate = person.closes == true
                ? _dbContext.zakrities.Where(z => z.fk_alone == (int?)person.key_alone)
                    .Select(z => (DateOnly?)z.date_zak).Max()
                : null,
            IsClosed = person.closes == true,
            Date = help.dateHelp,
            HelpType = helpType.typeHelp1,
            AdditionalInfo = help.dop
        };

    [HttpGet]
    public async Task<IActionResult> Export(string type, DateOnly? startDate, DateOnly? endDate, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var from = startDate ?? today;
        var to = endDate ?? today;
        if (startDate > endDate) (startDate, endDate) = (endDate, startDate);
        var csv = new StringBuilder();
        if (type == "SurveyList")
        {
            var rows = await BuildSurveyQuery(startDate.Value, endDate.Value).OrderByDescending(x => x.Date).ThenBy(x => x.CaseId).ToListAsync(cancellationToken);
            AppendCsvRow(csv, "№ дела", "ФИО", "С/С", "Нас. пункт", "Адрес", "Специалист", "Дата", "Результат");
            foreach (var x in rows) AppendCsvRow(csv, x.CaseId.ToString(), x.FullName, x.Selsovet, x.Country, x.Address, x.Specialist, x.Date.ToString("dd.MM.yyyy"), x.Result);
            return File(new UTF8Encoding(true).GetBytes(csv.ToString()), "text/csv; charset=utf-8", "Список обследований.csv");
        }
        if (type == "HelpList")
        {
            var rows = await BuildHelpQuery(startDate.Value, endDate.Value).OrderByDescending(x => x.Date).ThenBy(x => x.CaseId).ToListAsync(cancellationToken);
            AppendCsvRow(csv, "№ дела", "ФИО", "С/С", "Нас. пункт", "Адрес", "Дата", "Тип помощи", "Доп. инф.");
            foreach (var x in rows) AppendCsvRow(csv, x.CaseId.ToString(), x.FullName, x.Selsovet, x.Country, x.Address, x.Date.ToString("dd.MM.yyyy"), x.HelpType, x.AdditionalInfo);
            return File(new UTF8Encoding(true).GetBytes(csv.ToString()), "text/csv; charset=utf-8", "Список помощи.csv");
        }
        return BadRequest();
    }

    [HttpGet]
    public IActionResult ByName(PersonSearchViewModel model) =>
        RedirectToAction(nameof(Index), new { type = "ByName", model.Family, model.Name, model.Surname, model.BirthDate, model.CaseNumber, model.SearchSubmitted });

    [HttpGet]
    public IActionResult Advanced() => RedirectToAction(nameof(Index), new { type = "Advanced" });

    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static void AppendCsvRow(StringBuilder builder, params string?[] values) =>
        builder.AppendLine(string.Join(";", values.Select(value => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"")));
}
