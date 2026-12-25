using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Deduction;

namespace Deduction.Web.Services
{
    public class PaymentOrderMatchingService(DeductionDbContext context)
    {
        private readonly DeductionDbContext _context = context;

        public async Task<PaymentOrderMatchResult> MatchAsync(
        ParsedPaymentOrderPurpose? parsed,
        CancellationToken cancellationToken = default)
        {
            var result = new PaymentOrderMatchResult();

            if (parsed == null)
            {
                result.Status = "Требует проверки";
                result.Message = "Данные назначения платежа отсутствуют.";
                return result;
            }

            // 1. Проверяем, распознано ли ФИО.
            if (string.IsNullOrWhiteSpace(parsed.PersonName))
            {
                result.Status = "Человек не найден";
                result.Message = "Не удалось распознать ФИО.";
                return result;
            }

            var nameParts = parsed.PersonName
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (nameParts.Length < 2)
            {
                result.Status = "Требует проверки";
                result.Message = "Недостаточно данных для поиска человека.";
                return result;
            }

            var lastName = Normalize(nameParts[0]);
            var firstName = Normalize(nameParts[1]);

            var middleName = nameParts.Length > 2
                ? Normalize(nameParts[2])
                : null;

            // 2. Ищем человека по фамилии и имени.
            var possiblePeople = await _context.People
                .AsNoTracking()
                .Where(p =>
                    p.LastName.ToUpper().Trim() == lastName &&
                    p.FirstName.ToUpper().Trim() == firstName)
                .Select(p => new
                {
                    p.PersonId,
                    p.LastName,
                    p.FirstName,
                    p.MiddleName
                })
                .ToListAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(middleName))
            {
                possiblePeople = possiblePeople
                    .Where(p => Normalize(p.MiddleName) == middleName)
                    .ToList();
            }

            if (possiblePeople.Count == 0)
            {
                result.Status = "Человек не найден";
                result.Message = "Человек с таким ФИО не найден в базе.";
                return result;
            }

            if (possiblePeople.Count > 1)
            {
                result.Status = "Требует проверки";
                result.Message =
                    "Найдено несколько людей с подходящими ФИО.";
                return result;
            }

            var person = possiblePeople[0];

            result.PersonId = person.PersonId;
            result.PersonName =
                $"{person.LastName} {person.FirstName} {person.MiddleName}".Trim();

            // 3. Получаем только действующие документы направления «Обязанные».
            // Действующий документ определяется по отсутствию даты закрытия.
            var activeDocuments = await _context.Documents
                .AsNoTracking()
                .Where(d =>
                    d.PersonId == person.PersonId &&
                    d.DirectionId == 1 &&
                    d.CloseDate == null)
                .Select(d => new
                {
                    d.DocumentId,
                    d.ExecutiveDocumentNumber,
                    d.ExecutiveDocumentDate,
                    DocumentTypeName = d.DocumentType.Name
                })
                .ToListAsync(cancellationToken);

            // 4. Проверяем, есть ли человек среди действующих обязанных.
            if (activeDocuments.Count == 0)
            {
                result.Status = "Не является действующим обязанным";
                result.Message =
                    "Человек найден, но действующих документов в разделе «Обязанные» нет.";
                return result;
            }

            // 5. Проверяем наличие всех трех реквизитов.
            if (string.IsNullOrWhiteSpace(parsed.DocumentNumber) ||
                !parsed.DocumentDate.HasValue ||
                string.IsNullOrWhiteSpace(parsed.DocumentTypeText))
            {
                result.Status = "Требует проверки";

                var missing = new List<string>();

                if (string.IsNullOrWhiteSpace(parsed.DocumentTypeText))
                    missing.Add("тип");

                if (string.IsNullOrWhiteSpace(parsed.DocumentNumber))
                    missing.Add("номер");

                if (!parsed.DocumentDate.HasValue)
                    missing.Add("дата");

                result.Message =
                    $"Человек является действующим обязанным, но не распознаны реквизиты документа: {string.Join(", ", missing)}.";

                return result;
            }

            // 6. Сравниваем номер, дату и тип документа.
            var normalizedNumber =
                NormalizeDocumentNumber(parsed.DocumentNumber);

            var normalizedType =
                NormalizeDocumentType(parsed.DocumentTypeText);

            var matchingDocuments = activeDocuments
                .Where(d =>
                    NormalizeDocumentNumber(d.ExecutiveDocumentNumber) ==
                        normalizedNumber &&
                    d.ExecutiveDocumentDate == parsed.DocumentDate &&
                    NormalizeDocumentType(d.DocumentTypeName) ==
                        normalizedType)
                .ToList();

            if (matchingDocuments.Count == 0)
            {
                // Проверяем отдельно номер, чтобы дать более понятное объяснение.
                var numberMatches = activeDocuments
                    .Where(d =>
                        NormalizeDocumentNumber(d.ExecutiveDocumentNumber) ==
                        normalizedNumber)
                    .ToList();

                if (numberMatches.Count == 0)
                {
                    result.Status = "Документ не найден";
                    result.Message =
                        "Действующий документ с таким номером не найден.";
                    return result;
                }

                var numberAndDateMatches = numberMatches
                    .Where(d => d.ExecutiveDocumentDate == parsed.DocumentDate)
                    .ToList();

                if (numberAndDateMatches.Count == 0)
                {
                    result.Status = "Требует проверки";
                    result.Message =
                        "Номер документа совпадает, но дата отличается.";
                    return result;
                }

                result.Status = "Требует проверки";
                result.Message =
                    "Номер и дата совпадают, но тип документа отличается.";
                return result;
            }

            if (matchingDocuments.Count > 1)
            {
                result.Status = "Требует проверки";
                result.Message =
                    "Найдено несколько действующих документов с одинаковыми реквизитами.";
                return result;
            }

            // 7. Все три реквизита совпали.
            var matchedDocument = matchingDocuments[0];

            result.DocumentId = matchedDocument.DocumentId;
            result.DocumentNumber = matchedDocument.ExecutiveDocumentNumber;
            result.DocumentDate = matchedDocument.ExecutiveDocumentDate;

            result.Status = "Совпадение";
            result.Message =
                "Человек является действующим обязанным. Тип, номер и дата документа совпадают.";

            return result;
        }

        private static string Normalize(string? value)
        {
            return (value ?? string.Empty)
                .Trim()
                .ToUpperInvariant();
        }

        private static string NormalizeDocumentNumber(string? value)
        {
            return Normalize(value)
                .Replace(" ", "")
                .Replace("\t", "");
        }

        private static string NormalizeDocumentType(string? value)
        {
            return Normalize(value)
                .Replace("Ё", "Е")
                .Replace(" ", "")
                .Replace("\t", "");
        }
    }

    public class PaymentOrderMatchResult
    {
        public int? PersonId { get; set; }
        public string? PersonName { get; set; }

        public int? DocumentId { get; set; }
        public string? DocumentNumber { get; set; }
        public DateOnly? DocumentDate { get; set; }

        public string Status { get; set; } = "Требует проверки";
        public string Message { get; set; } = string.Empty;
    }
}
