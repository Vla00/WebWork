using Deduction.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Deduction;
using MyPrograms.Data.Entities.Deduction;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using System.Text;
using System.Data;

namespace Deduction.Web.Controllers
{
    public class PeopleController(DeductionDbContext context, IMemoryCache cache) : Controller
    {
        private readonly DeductionDbContext _context = context;
        private readonly IMemoryCache _cache = cache;

        [HttpGet]
        public IActionResult Import()
        {
            return View(new PeopleImportViewModel());
        }

        private class ParsedAddress
        {
            public int? CountryId { get; set; }

            public string? Street { get; set; }
            public string? House { get; set; }
            public string? Building { get; set; }
            public string? Apartment { get; set; }

            public string? Error { get; set; }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Import(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("", "Выберите CSV-файл.");
                return View(new PeopleImportViewModel());
            }

            if (file.Length > 20 * 1024 * 1024)
            {
                ModelState.AddModelError("", "Размер файла не должен превышать 20 МБ.");
                return View(new PeopleImportViewModel());
            }

            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            var model = new PeopleImportViewModel
            {
                FileName = file.FileName
            };

            try
            {
                using var stream = file.OpenReadStream();
                using var reader = new StreamReader(
                    stream,
                    Encoding.GetEncoding(1251),
                    detectEncodingFromByteOrderMarks: true);

                var records = ReadCsv(reader).ToList();

                if (records.Count < 2)
                {
                    ModelState.AddModelError("", "Файл не содержит записей.");
                    return View(model);
                }

                var people = await _context.People
                    .AsNoTracking()
                    .ToListAsync();

                var countries = await _context.Countries
                    .AsNoTracking()
                    .Include(x => x.fk_selsovetNavigation)
                    .ToListAsync();

                var seenLik = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                var seenPeople = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                for (int i = 1; i < records.Count; i++)
                {
                    var fields = records[i];

                    // В файле 9 полезных колонок.
                    // Последнее пустое поле из-за завершающего ; игнорируем.
                    if (fields.Count < 9)
                    {
                        model.Rows.Add(new PeopleImportRowViewModel
                        {
                            RowNumber = i + 1,
                            Status = "Ошибка",
                            Message = "Недостаточно столбцов в строке."
                        });

                        continue;
                    }

                    var row = ParseRow(fields, i + 1);
                    model.Rows.Add(row);

                    if (!string.IsNullOrWhiteSpace(row.LIK))
                    {
                        if (!seenLik.Add(row.LIK))
                        {
                            row.Status = "Ошибка";
                            row.Message = "Повторный ЛИК в импортируемом файле.";
                            continue;
                        }
                    }
                    else
                    {
                        var key = MakePersonKey(row);

                        if (!seenPeople.Add(key))
                        {
                            row.Status = "Ошибка";
                            row.Message = "Повторная запись в импортируемом файле.";
                            continue;
                        }
                    }

                    if (string.IsNullOrWhiteSpace(row.LastName) ||
                        string.IsNullOrWhiteSpace(row.FirstName) ||
                        row.DateBirth == null)
                    {
                        row.Status = "Ошибка";
                        row.Message = "Не удалось определить ФИО или дату рождения.";
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(row.LIK))
                    {
                        var existing = people.FirstOrDefault(x =>
                            string.Equals(
                                x.LIK?.Trim(),
                                row.LIK,
                                StringComparison.OrdinalIgnoreCase));

                        if (existing != null)
                        {
                            row.Status = "Уже существует";
                            row.Message = "Найден человек с таким ЛИК. Изменений не будет.";
                            continue;
                        }
                    }

                    // Если ЛИК отсутствует, ищем по ФИО и дате рождения.
                    if (string.IsNullOrWhiteSpace(row.LIK))
                    {
                        var existing = people.FirstOrDefault(x =>
                            SameText(x.LastName, row.LastName) &&
                            SameText(x.FirstName, row.FirstName) &&
                            SameText(x.MiddleName, row.MiddleName) &&
                            x.DateBirth == row.DateBirth.Value);

                        if (existing != null)
                        {
                            row.Status = "Уже существует";
                            row.Message = "Найден человек с таким ФИО и датой рождения.";
                            continue;
                        }
                    }

                    var parsedAddress = ParseAddress(row.OriginalAddress, countries);

                    if (parsedAddress.Error != null)
                    {
                        row.AddressInfo = parsedAddress.Error;
                        row.Status = "Ошибка";
                        row.Message = parsedAddress.Error;
                        continue;
                    }

                    row.CountryId = parsedAddress.CountryId;
                    row.ParsedStreet = parsedAddress.Street;
                    row.ParsedHouse = parsedAddress.House;
                    row.ParsedBuilding = parsedAddress.Building;
                    row.ParsedApartment = parsedAddress.Apartment;

                    row.AddressInfo = "Адрес распознан.";

                    row.Status = "Новый";
                    row.Message = "Будет добавлен при подтверждении импорта.";
                }

                if (model.NewCount > 0)
                {
                    model.ImportToken = Guid.NewGuid().ToString("N");

                    _cache.Set(
                        $"people-import:{model.ImportToken}",
                        model.Rows.Where(x => x.Status == "Новый").ToList(),
                        TimeSpan.FromMinutes(30));
                }

            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Ошибка обработки файла: {ex.Message}");
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? settlement, string? status, string sort = "name", int page = 1)
        {
            const int pageSize = 50;

            page = Math.Max(1, page);

            var query = _context.People
                .AsNoTracking()
                .Include(x => x.Address)
                    .ThenInclude(x => x!.Country)
                .AsQueryable();

            // Поиск по ФИО и ЛИК.
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.LastName.Contains(search) ||
                    x.FirstName.Contains(search) ||
                    (x.MiddleName != null && x.MiddleName.Contains(search)) ||
                    (x.LIK != null && x.LIK.Contains(search)));
            }

            // Фильтр по населённому пункту.
            if (!string.IsNullOrWhiteSpace(settlement))
            {
                query = query.Where(x =>
                    x.Address != null &&
                    x.Address.Country.country == settlement);
            }

            // Фильтр по состоянию.
            switch (status)
            {
                case "deceased":
                    query = query.Where(x => x.DateDeath != null);
                    break;

                case "withPension":
                    query = query.Where(x =>
                        x.DatePension != null &&
                        x.DateDeath == null);
                    break;

                case "withoutPension":
                    query = query.Where(x =>
                        x.DatePension == null &&
                        x.DateDeath == null);
                    break;
            }

            // Сортировка.
            query = sort switch
            {
                "birth" => query
                    .OrderBy(x => x.DateBirth)
                    .ThenBy(x => x.LastName),

                "lik" => query
                    .OrderBy(x => x.LIK)
                    .ThenBy(x => x.LastName),

                "pension" => query
                    .OrderBy(x => x.DatePension)
                    .ThenBy(x => x.LastName),

                _ => query
                    .OrderBy(x => x.LastName)
                    .ThenBy(x => x.FirstName)
                    .ThenBy(x => x.MiddleName)
            };

            var model = new PeopleListViewModel
            {
                Search = search,
                Settlement = settlement,
                Status = status,
                Sort = sort,
                Page = page,
                PageSize = pageSize
            };

            model.TotalCount = await query.CountAsync();

            model.People = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new PeopleListItemViewModel
                {
                    PersonId = x.PersonId,
                    LastName = x.LastName,
                    FirstName = x.FirstName,
                    MiddleName = x.MiddleName,
                    DateBirth = x.DateBirth,
                    LIK = x.LIK,
                    DatePension = x.DatePension,
                    DateDeath = x.DateDeath,
                    Settlement = x.Address != null
                        ? x.Address.Country.country
                        : null,
                    Street = x.Address != null
                        ? x.Address.Street
                        : null,
                    House = x.Address != null
                        ? x.Address.House
                        : null,
                    Apartment = x.Address != null
                        ? x.Address.Apartment
                        : null
                })
                .ToListAsync();

            model.Settlements = await _context.Countries
                .AsNoTracking()
                .Select(x => x.country)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var person = await _context.People
                .AsNoTracking()
                .Include(x => x.Address)
                    .ThenInclude(x => x!.Country)
                .FirstOrDefaultAsync(x => x.PersonId == id);

            if (person == null)
                return NotFound();

            return View(person);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmImport(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) ||
                !_cache.TryGetValue(
                    $"people-import:{token}",
                    out List<PeopleImportRowViewModel>? rows) ||
                rows == null)
            {
                TempData["ImportResult"] = "Предварительная проверка устарела. Загрузите файл повторно.";

                return RedirectToAction(nameof(Import));
            }

            if (rows.Count == 0)
            {
                TempData["ImportResult"] = "Нет новых записей для импорта.";
                return RedirectToAction(nameof(Import));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                // Загружаем людей повторно непосредственно перед сохранением.
                var people = await _context.People.ToListAsync();

                // Загружаем существующие адреса.
                var addresses = await _context.Addresses
                    .AsNoTracking()
                    .ToListAsync();

                // Справочник населённых пунктов уже заполнен.
                var countries = await _context.Countries.ToListAsync();

                int added = 0;
                int skipped = 0;
                int errors = 0;

                foreach (var row in rows)
                {
                    // Дополнительная проверка обязательных данных.
                    if (row.DateBirth == null ||
                        string.IsNullOrWhiteSpace(row.LastName) ||
                        string.IsNullOrWhiteSpace(row.FirstName) ||
                        row.CountryId == null)
                    {
                        errors++;
                        continue;
                    }

                    // Повторно проверяем человека в базе.
                    bool exists;

                    if (!string.IsNullOrWhiteSpace(row.LIK))
                    {
                        exists = people.Any(x =>
                            SameText(x.LIK, row.LIK));
                    }
                    else
                    {
                        exists = people.Any(x =>
                            SameText(x.LastName, row.LastName) &&
                            SameText(x.FirstName, row.FirstName) &&
                            SameText(x.MiddleName, row.MiddleName) &&
                            x.DateBirth == row.DateBirth.Value);
                    }

                    if (exists)
                    {
                        skipped++;
                        continue;
                    }

                    // Проверяем, что населённый пункт существует.
                    var country = countries.FirstOrDefault(
                        x => x.key_country == row.CountryId.Value);

                    if (country == null)
                    {
                        errors++;
                        continue;
                    }

                    // Проверяем длину полей согласно ограничениям БД.
                    if ((row.ParsedStreet?.Length ?? 0) > 150 ||
                        (row.ParsedHouse?.Length ?? 0) > 20 ||
                        (row.ParsedBuilding?.Length ?? 0) > 20 ||
                        (row.ParsedApartment?.Length ?? 0) > 20)
                    {
                        errors++;
                        continue;
                    }

                    // Ищем уже существующий такой адрес.
                    var address = addresses.FirstOrDefault(x =>
                        x.CountryId == row.CountryId.Value &&
                        SameText(x.Street, row.ParsedStreet) &&
                        SameText(x.House, row.ParsedHouse) &&
                        SameText(x.Building, row.ParsedBuilding) &&
                        SameText(x.Apartment, row.ParsedApartment));

                    Address? newAddress = null;

                    if (address == null)
                    {
                        // Создаём адрес, если такого ещё нет.
                        newAddress = new Address
                        {
                            CountryId = country.key_country,
                            Country = country,
                            Street = Clean(row.ParsedStreet),
                            House = Clean(row.ParsedHouse),
                            Building = Clean(row.ParsedBuilding),
                            Apartment = Clean(row.ParsedApartment)
                        };

                        _context.Addresses.Add(newAddress);

                        // Добавляем его в локальный список,
                        // чтобы не создавать дубликаты в рамках импорта.
                        addresses.Add(newAddress);
                    }

                    var person = new Person
                    {
                        LastName = row.LastName.Trim(),
                        FirstName = row.FirstName.Trim(),
                        MiddleName = Clean(row.MiddleName),
                        DateBirth = row.DateBirth.Value,
                        LIK = Clean(row.LIK),
                        DatePension = row.DatePension
                    };

                    if (address != null)
                    {
                        if (address.AddressId > 0)
                        {
                            // Используем уже существующий адрес.
                            person.AddressId = address.AddressId;
                        }
                        else
                        {
                            // Используем адрес, который создаётся
                            // в рамках текущего импорта.
                            var pendingAddress = addresses.First(x =>
                                x.AddressId == 0 &&
                                x.CountryId == row.CountryId.Value &&
                                SameText(x.Street, row.ParsedStreet) &&
                                SameText(x.House, row.ParsedHouse) &&
                                SameText(x.Building, row.ParsedBuilding) &&
                                SameText(x.Apartment, row.ParsedApartment));

                            person.Address = pendingAddress;
                        }
                    }
                    else
                    {
                        person.Address = newAddress;
                    }

                    _context.People.Add(person);

                    // Добавляем в локальный список для проверки
                    // следующих строк этого же импорта.
                    people.Add(person);

                    added++;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _cache.Remove($"people-import:{token}");

                TempData["ImportResult"] =
                    $"Импорт завершён. Добавлено лиц: {added}. " +
                    $"Пропущено как существующие: {skipped}. " +
                    $"Ошибок: {errors}.";
            }
            catch (Exception)
            {
                TempData["ImportResult"] = "Не удалось выполнить импорт. Транзакция отменена, " +
                    "изменения не сохранены. Проверьте данные и журнал ошибок.";

                return RedirectToAction(nameof(Import));
            }

            return RedirectToAction(nameof(Import));
        }

        private static PeopleImportRowViewModel ParseRow(List<string> fields, int rowNumber)
        {
            var row = new PeopleImportRowViewModel
            {
                RowNumber = rowNumber,
                LIK = Clean(fields[3]),
                OriginalAddress = Clean(fields[6]) ?? ""
            };

            var fio = (Clean(fields[1]) ?? "")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (fio.Length >= 2)
            {
                row.LastName = fio[0];
                row.FirstName = fio[1];

                if (fio.Length > 2)
                    row.MiddleName = string.Join(" ", fio.Skip(2));
            }

            if (DateOnly.TryParseExact(
                Clean(fields[2]),
                "dd.MM.yyyy",
                CultureInfo.GetCultureInfo("ru-RU"),
                DateTimeStyles.None,
                out var birth))
            {
                row.DateBirth = birth;
            }

            if (DateOnly.TryParseExact(
                Clean(fields[5]),
                "dd.MM.yyyy",
                CultureInfo.GetCultureInfo("ru-RU"),
                DateTimeStyles.None,
                out var pension))
            {
                row.DatePension = pension;
            }

            return row;
        }

        private static ParsedAddress ParseAddress(string address, List<Country> countries)
        {
            var result = new ParsedAddress();

            if (string.IsNullOrWhiteSpace(address))
            {
                result.Error = "Не указан адрес регистрации.";
                return result;
            }

            // Убираем лишние кавычки, пробелы и переносы.
            address = address
                .Replace("\"", "")
                .Replace("\r", " ")
                .Replace("\n", " ")
                .Trim();

            var parts = address.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
                .Select(CleanAddressPart)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();

            var settlementPart = parts.FirstOrDefault(IsSettlement);
            var selsovetPart = parts.FirstOrDefault(IsSelsovet);

            if (settlementPart == null)
            {
                result.Error = "Не удалось определить населённый пункт.";
                return result;
            }

            var settlement = NormalizePlace(settlementPart);

            var matches = countries
                .Where(x => MatchesPlace(x, settlement))
                .ToList();

            if (selsovetPart != null)
            {
                var selsovet = NormalizeSelsovet(selsovetPart);

                matches = matches
                    .Where(x =>
                        NormalizeSelsovet(x.fk_selsovetNavigation.selsovet) == selsovet)
                    .ToList();
            }

            if (matches.Count == 0)
            {
                result.Error = $"Населённый пункт не найден в справочнике: {settlementPart}.";
                return result;
            }

            if (matches.Count > 1)
            {
                result.Error = $"Найдено несколько населённых пунктов: {settlementPart}. Уточните сельсовет.";
                return result;
            }

            result.CountryId = matches[0].key_country;

            // Разбираем остальные части адреса.
            // Разбираем остальные части адреса.
            foreach (var part in parts)
            {
                if (part == settlementPart || part == selsovetPart)
                    continue;

                var value = part.Trim();

                if (string.IsNullOrWhiteSpace(value))
                    continue;

                if (TryGetAddressValue(value,
                    ["кв.", "кв ", "квартира", "кварт."], out var apartment))
                {
                    result.Apartment = apartment;
                    continue;
                }

                if (TryGetAddressValue(value,
                    ["корп.", "корп ", "корпус"], out var building))
                {
                    result.Building = building;
                    continue;
                }

                if (TryGetAddressValue(value,
                    ["стр.", "стр ", "строение"], out var structure))
                {
                    result.Building = structure;
                    continue;
                }

                if (TryGetAddressValue(value,
                    ["дом ", "дом", "д. ", "д."], out var house))
                {
                    result.House = house;
                    continue;
                }

                if (TryGetStreet(value, out var street))
                {
                    result.Street = street;
                    continue;
                }
            }

            return result;
        }

        private static string CleanAddressPart(string value)
        {
            return value
                .Replace("\"", "")
                .Trim();
        }

        private static bool TryGetAddressValue(string value, string[] prefixes, out string result)
        {
            result = "";

            var text = value.Trim();

            foreach (var prefix in prefixes)
            {
                if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    result = text[prefix.Length..].Trim();
                    result = result.Trim('"', '.', ',', ';');

                    if (result.Length > 0)
                        return true;
                }
            }

            return false;
        }

        private static bool TryGetStreet(string value, out string street)
        {
            street = "";

            string[] prefixes =
            {
                "улица ",
                "ул.",
                "ул ",

                "переулок ",
                "переул.",
                "пер.",
                "пер ",

                "площадь ",
                "пл.",

                "микрорайон ",
                "микрорай.",
                "мкр.",

                "проспект ",
                "пр-т ",
                "пр-т.",
                "пр.",

                "бульвар ",
                "бул.",

                "набережная ",
                "наб.",

                "шоссе ",
                "ш.",

                "проезд ",
                "пр-д.",

                "тупик ",
                "туп."
            };

            var text = value.Trim();

            foreach (var prefix in prefixes)
            {
                if (text.StartsWith(
                    prefix,
                    StringComparison.OrdinalIgnoreCase))
                {
                    street = text[prefix.Length..].Trim();
                    street = street.Trim('"', '.', ',', ';');

                    return street.Length > 0;
                }
            }

            return false;
        }

        private static bool MatchesPlace(Country country, string searchName)
        {
            // Проверяем основное название.
            if (NormalizePlace(country.country) == searchName)
                return true;

            // Проверяем альтернативные названия из zam.
            if (!string.IsNullOrWhiteSpace(country.zam))
            {
                var alternatives = country.zam.Split(
                    '|',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

                foreach (var alternative in alternatives)
                {
                    if (NormalizePlace(alternative) == searchName)
                        return true;
                }
            }

            return false;
        }

        private static bool IsSettlement(string value)
        {
            var s = value.Trim().ToLowerInvariant();

            return s.StartsWith("р.п.") ||
                   s.StartsWith("р.п ") ||
                   s.StartsWith("рп.") ||
                   s.StartsWith("р.") ||
                   s.StartsWith("р ") ||
                   s.StartsWith("агр.") ||
                   s.StartsWith("аг.") ||
                   s.StartsWith("г.") ||
                   s.StartsWith("г ") ||
                   s.StartsWith("д.") ||
                   s.StartsWith("дер.") ||
                   s.StartsWith("п.") ||
                   s.StartsWith("пос.");
        }

        private static bool IsSelsovet(string value)
        {
            var s = value.Trim().ToLowerInvariant();

            return s.Contains("с/с") ||
                   s.Contains("сельсовет");
        }

        private static string NormalizePlace(string value)
        {
            var result = value.Trim().ToLowerInvariant();
            string[] prefixes =
            {
                "р.п.", "р.п ", "р.", "р ", "рп.",
                "агр.", "аг.",
                "г.", "г ",
                "д.", "дер.",
                "п.", "пос."
            };

            foreach (var prefix in prefixes)
            {
                if (result.StartsWith(prefix))
                {
                    result = result[prefix.Length..].Trim();
                    break;
                }
            }

            return NormalizeText(result);
        }

        private static string NormalizeSelsovet(string value)
        {
            var result = value.Trim().ToLowerInvariant()
                .Replace("сельсовет", "")
                .Replace("с/с", "")
                .Trim();

            return NormalizeText(result);
        }

        private static string NormalizeText(string value)
        {
            return string.Join(
                " ",
                value.ToLowerInvariant()
                    .Replace('ё', 'е')
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private static bool SameText(string? first, string? second)
        {
            return NormalizeText(first ?? "") ==
                   NormalizeText(second ?? "");
        }

        private static string MakePersonKey(PeopleImportRowViewModel row)
        {
            return $"{NormalizeText(row.LastName)}|" +
                   $"{NormalizeText(row.FirstName)}|" +
                   $"{NormalizeText(row.MiddleName ?? "")}|" +
                   $"{row.DateBirth}";
        }

        private static string? Clean(string? value)
        {
            var result = value?.Trim();
            return string.IsNullOrWhiteSpace(result) ? null : result;
        }

        private static IEnumerable<List<string>> ReadCsv(TextReader reader)
        {
            var fields = new List<string>();
            var field = new StringBuilder();

            bool quoted = false;
            int current;

            while ((current = reader.Read()) != -1)
            {
                char c = (char)current;

                if (quoted)
                {
                    if (c == '"')
                    {
                        if (reader.Peek() == '"')
                        {
                            reader.Read();
                            field.Append('"');
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        field.Append(c);
                    }

                    continue;
                }

                if (c == '"')
                {
                    quoted = true;
                }
                else if (c == ';')
                {
                    fields.Add(field.ToString());
                    field.Clear();
                }
                else if (c == '\n')
                {
                    fields.Add(field.ToString());
                    field.Clear();

                    if (fields.Any(x => !string.IsNullOrWhiteSpace(x)))
                        yield return fields;

                    fields = [];
                }
                else if (c != '\r')
                {
                    field.Append(c);
                }
            }

            if (field.Length > 0 || fields.Count > 0)
            {
                fields.Add(field.ToString());

                if (fields.Any(x => !string.IsNullOrWhiteSpace(x)))
                    yield return fields;
            }
        }
    }
}
