using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Deduction.Web.Services
{
    public class PaymentOrderParser
    {
        private static readonly Regex PaymentOrderRegex = new(
        @"К\s+ПЛАТЕЖНОМУ\s+ПОРУЧЕНИЮ\s+(?:N|№)\s*[:.]?\s*(?<number>\S+)\s+ОТ\s+(?<date>\d{2}\.\d{2}\.\d{2,4})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex RecipientRegex = new(
            @"^\s*ПОЛУЧАТЕЛЬ:\s*(?<recipient>.*)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Строка с номером ПД, ФИО и видом удержания.
        private static readonly Regex RecordRegex = new(
            @"^\s*(?<row>\d+)\s+(?:(?<pd>\d{6,11})\s+)?(?<fio>[А-ЯЁ][А-ЯЁ-]+(?:\s+[А-ЯЁ][А-ЯЁ-]+){1,2})\s+(?<tail>.+?)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DetailWithDateRegex = new(
            @"^(?<number>.+?)\s+(?<date>\d{2}\.\d{2}\.\d{4})\s+(?<amount>\d+[.,]\d{1,2})\s*$",
            RegexOptions.Compiled);

        // Если дата отсутствует, сумму определяем по десятичной части.
        private static readonly Regex DetailWithoutDateRegex = new(
            @"^(?<number>.+?)\s+(?<amount>\d+[.,]\d{1,2})\s*$",
            RegexOptions.Compiled);

        public List<ParsedPaymentOrder> Parse(
            Stream stream,
            IReadOnlyCollection<string> documentTypes)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            using var reader = new StreamReader(
                stream,
                Encoding.GetEncoding(1251),
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);

            var content = reader.ReadToEnd();

            var pages = content.Split(
                '\f',
                StringSplitOptions.RemoveEmptyEntries);

            var result = new List<ParsedPaymentOrder>();

            var knownTypes = documentTypes
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(x => x.Length)
                .ToList();

            foreach (var page in pages)
            {
                var lines = page
                    .Split(new[] { "\r\n", "\n", "\r" },
                        StringSplitOptions.None);

                var paymentOrderMatch = PaymentOrderRegex.Match(page);

                var paymentOrderNumber = paymentOrderMatch.Success
                    ? paymentOrderMatch.Groups["number"].Value.Trim()
                    : string.Empty;

                DateOnly? paymentOrderDate = null;

                if (paymentOrderMatch.Success)
                {
                    paymentOrderDate = ParseDate(
                        paymentOrderMatch.Groups["date"].Value);
                }

                string? recipient = null;

                foreach (var line in lines)
                {
                    var recipientMatch = RecipientRegex.Match(line);

                    if (recipientMatch.Success)
                    {
                        recipient = recipientMatch.Groups["recipient"].Value.Trim();
                        break;
                    }
                }

                var recordIndexes = new List<int>();

                for (var i = 0; i < lines.Length; i++)
                {
                    if (RecordRegex.IsMatch(lines[i]))
                        recordIndexes.Add(i);
                }

                // Не теряем страницу, даже если строка записи не распознана.
                if (recordIndexes.Count == 0)
                {
                    result.Add(CreateErrorOrder(
                        paymentOrderNumber,
                        paymentOrderDate,
                        recipient,
                        "Не удалось найти строку с данными человека."));

                    continue;
                }

                foreach (var index in recordIndexes)
                {
                    var rowLine = lines[index];
                    var rowMatch = RecordRegex.Match(rowLine);

                    if (!rowMatch.Success)
                        continue;

                    var personName = NormalizeSpaces(
                        rowMatch.Groups["fio"].Value);

                    var pensionDeductionNumber =
                        rowMatch.Groups["pd"].Success
                            ? rowMatch.Groups["pd"].Value
                            : null;

                    var tail = rowMatch.Groups["tail"].Value.Trim();

                    // Ищем тип документа по справочнику БД.
                    var documentType = knownTypes.FirstOrDefault(type =>
                        tail.EndsWith(
                            type,
                            StringComparison.OrdinalIgnoreCase));

                    string? deductionType = null;

                    if (documentType != null)
                    {
                        deductionType = tail[
                            ..(tail.Length - documentType.Length)].Trim();
                    }

                    // Следующая непустая строка содержит номер, дату и сумму.
                    string? detailLine = null;

                    for (var i = index + 1; i < lines.Length; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(lines[i]))
                        {
                            detailLine = lines[i].Trim();
                            break;
                        }
                    }

                    string? documentNumber = null;
                    DateOnly? documentDate = null;
                    decimal? amount = null;

                    var warnings = new List<string>();

                    if (documentType == null)
                    {
                        warnings.Add(
                            "Тип исполнительного документа не найден в справочнике.");
                    }

                    if (detailLine == null)
                    {
                        warnings.Add(
                            "Не найдена строка с номером документа и суммой.");
                    }
                    else
                    {
                        ParseDocumentLine(
                            detailLine,
                            out documentNumber,
                            out documentDate,
                            out amount);

                        if (string.IsNullOrWhiteSpace(documentNumber))
                        {
                            warnings.Add(
                                "Не удалось распознать номер исполнительного документа.");
                        }

                        if (!documentDate.HasValue)
                        {
                            warnings.Add(
                                "Дата исполнительного документа отсутствует или не распознана.");
                        }

                        if (!amount.HasValue)
                        {
                            warnings.Add(
                                "Не удалось распознать сумму удержания.");
                        }
                    }

                    if (!paymentOrderMatch.Success)
                    {
                        warnings.Add(
                            "Не удалось распознать номер и дату платёжного поручения.");
                    }

                    if (string.IsNullOrWhiteSpace(recipient))
                    {
                        warnings.Add("Не удалось распознать получателя.");
                    }

                    var originalRecord = rowLine.Trim();

                    if (detailLine != null)
                        originalRecord += Environment.NewLine + detailLine;

                    var parsingStatus =
                        !string.IsNullOrWhiteSpace(personName) &&
                        !string.IsNullOrWhiteSpace(documentType) &&
                        !string.IsNullOrWhiteSpace(documentNumber) &&
                        documentDate.HasValue
                            ? "Распознано"
                            : "Требует проверки";

                    var parsedPurpose = new ParsedPaymentOrderPurpose
                    {
                        OriginalPurpose = originalRecord,
                        PersonName = personName,
                        DocumentNumber = documentNumber,
                        DocumentDate = documentDate,
                        DocumentTypeText = documentType,
                        ParsingStatus = parsingStatus,
                        ParsingWarnings = warnings
                    };

                    result.Add(new ParsedPaymentOrder
                    {
                        RawNumber = paymentOrderNumber,
                        PaymentOrderNumber = paymentOrderNumber,
                        PaymentOrderDate = paymentOrderDate,
                        Amount = amount,
                        Recipient = recipient,

                        PensionDeductionNumber = pensionDeductionNumber,
                        PersonName = personName,
                        DeductionType = deductionType,
                        DocumentNumber = documentNumber,
                        DocumentDate = documentDate,
                        DocumentTypeText = documentType,

                        Purpose = originalRecord,
                        ParsedPurpose = parsedPurpose
                    });
                }
            }

            return result;
        }

        private static void ParseDocumentLine(
            string line,
            out string? documentNumber,
            out DateOnly? documentDate,
            out decimal? amount)
        {
            documentNumber = null;
            documentDate = null;
            amount = null;

            var match = DetailWithDateRegex.Match(line);

            if (match.Success)
            {
                documentNumber = NormalizeSpaces(
                    match.Groups["number"].Value);

                documentDate = ParseDate(
                    match.Groups["date"].Value);

                amount = ParseAmount(
                    match.Groups["amount"].Value);

                return;
            }

            // Дата может отсутствовать в исходном отчёте.
            match = DetailWithoutDateRegex.Match(line);

            if (match.Success)
            {
                documentNumber = NormalizeSpaces(
                    match.Groups["number"].Value);

                amount = ParseAmount(
                    match.Groups["amount"].Value);
            }
        }

        private static decimal? ParseAmount(string value)
        {
            value = value.Replace(',', '.');

            if (decimal.TryParse(
                value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var amount))
            {
                return amount;
            }

            return null;
        }

        private static DateOnly? ParseDate(string value)
        {
            string[] formats =
            [
                "dd.MM.yyyy",
            "dd.MM.yy"
            ];

            if (DateOnly.TryParseExact(
                value,
                formats,
                CultureInfo.GetCultureInfo("ru-RU"),
                DateTimeStyles.None,
                out var date))
            {
                return date;
            }

            return null;
        }

        private static string NormalizeSpaces(string value)
        {
            return Regex.Replace(value.Trim(), @"\s+", " ");
        }

        private static ParsedPaymentOrder CreateErrorOrder(
            string paymentOrderNumber,
            DateOnly? paymentOrderDate,
            string? recipient,
            string warning)
        {
            var parsedPurpose = new ParsedPaymentOrderPurpose
            {
                OriginalPurpose = string.Empty,
                ParsingStatus = "Требует проверки",
                ParsingWarnings = [warning]
            };

            return new ParsedPaymentOrder
            {
                RawNumber = paymentOrderNumber,
                PaymentOrderNumber = paymentOrderNumber,
                PaymentOrderDate = paymentOrderDate,
                Recipient = recipient,
                ParsedPurpose = parsedPurpose
            };
        }
    }

    public class ParsedPaymentOrder
    {
        public string RawNumber { get; set; } = string.Empty;

        public string PaymentOrderNumber { get; set; } = string.Empty;

        public DateOnly? PaymentOrderDate { get; set; }

        public decimal? Amount { get; set; }

        public string? Recipient { get; set; }

        public string? Purpose { get; set; }

        public string? PensionDeductionNumber { get; set; }

        public string? PersonName { get; set; }

        public string? DeductionType { get; set; }

        public string? DocumentNumber { get; set; }

        public DateOnly? DocumentDate { get; set; }

        public string? DocumentTypeText { get; set; }

        public ParsedPaymentOrderPurpose? ParsedPurpose { get; set; }

        public PaymentOrderMatchResult? MatchResult { get; set; }
    }

    public class ParsedPaymentOrderPurpose
    {
        public string? OriginalPurpose { get; set; }

        public string? PersonName { get; set; }

        public string? DocumentNumber { get; set; }

        public DateOnly? DocumentDate { get; set; }

        public string? DocumentTypeText { get; set; }

        public string ParsingStatus { get; set; } = "Требует проверки";

        public List<string> ParsingWarnings { get; set; } = [];
    }

}
