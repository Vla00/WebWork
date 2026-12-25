using Deduction.Web.Models;
using Deduction.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Deduction;
using MyPrograms.Data.Entities.Deduction;

namespace Deduction.Web.Controllers
{
    public class PaymentOrdersController(PaymentOrderParser parser, DeductionDbContext context, PaymentOrderMatchingService matchingService) : Controller
    {
        private readonly PaymentOrderParser _parser = parser;
        private readonly DeductionDbContext _context = context;
        private readonly PaymentOrderMatchingService _matchingService = matchingService;

        private static readonly string UploadDirectory =
            Path.Combine(Path.GetTempPath(), "DeductionPaymentOrders");

        private static readonly TimeSpan UploadLifetime =
            TimeSpan.FromHours(2);


        [HttpGet]
        public IActionResult Import()
        {
            return View(new PaymentOrderImportViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportAsync(IFormFile? file, DateOnly? transferDate, CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError(string.Empty, "Выберите файл F1128.dat.");
            }

            if (!transferDate.HasValue)
            {
                ModelState.AddModelError(
                    nameof(PaymentOrderImportViewModel.TransferDate),
                    "Укажите дату перечисления.");
            }

            if (!ModelState.IsValid)
            {
                return View("Import", new PaymentOrderImportViewModel
                {
                    TransferDate = transferDate
                });
            }

            Directory.CreateDirectory(UploadDirectory);
            CleanupExpiredUploads();

            var token = Guid.NewGuid().ToString("N");
            var filePath = GetUploadPath(token);

            try
            {
                await using (var fileStream = System.IO.File.Create(filePath))
                {
                    await file!.CopyToAsync(fileStream, cancellationToken);
                }

                var model = await ParseFileAsync(
                    filePath,
                    transferDate!.Value,
                    cancellationToken);

                model.UploadToken = token;

                return View("Import", model);
            }
            catch
            {
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                throw;
            }
        }

        private async Task<PaymentOrderImportViewModel> ParseFileAsync(
            string filePath,
            DateOnly transferDate,
            CancellationToken cancellationToken)
        {
            var documentTypes = await _context.DocumentTypes
                .AsNoTracking()
                .Select(x => x.Name)
                .ToListAsync(cancellationToken);

            await using var stream = System.IO.File.OpenRead(filePath);

            var model = new PaymentOrderImportViewModel
            {
                TransferDate = transferDate,
                Orders = _parser.Parse(stream, documentTypes)
            };

            foreach (var order in model.Orders)
            {
                if (order.ParsedPurpose == null)
                    continue;

                order.MatchResult = await _matchingService.MatchAsync(
                    order.ParsedPurpose,
                    cancellationToken);
            }

            return model;
        }

        private static string GetUploadPath(string token)
        {
            if (!Guid.TryParseExact(token, "N", out _))
                throw new ArgumentException("Некорректный идентификатор файла.");

            return Path.Combine(UploadDirectory, token + ".dat");
        }

        private static void CleanupExpiredUploads()
        {
            if (!Directory.Exists(UploadDirectory))
                return;

            foreach (var path in Directory.GetFiles(UploadDirectory, "*.dat"))
            {
                try
                {
                    if (DateTime.UtcNow - System.IO.File.GetLastWriteTimeUtc(path)
                        > UploadLifetime)
                    {
                        System.IO.File.Delete(path);
                    }
                }
                catch
                {
                    // Ошибка удаления временного файла не должна прерывать загрузку.
                }
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(
    string? uploadToken,
    DateOnly? transferDate,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(uploadToken) || !transferDate.HasValue)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Не удалось определить файл или дату перечисления.");

                return View("Import", new PaymentOrderImportViewModel
                {
                    TransferDate = transferDate
                });
            }

            var filePath = GetUploadPath(uploadToken);

            if (!System.IO.File.Exists(filePath))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Временный файл не найден или срок его хранения истёк. Загрузите файл повторно.");

                return View("Import", new PaymentOrderImportViewModel
                {
                    TransferDate = transferDate
                });
            }

            // Повторно разбираем исходный файл и выполняем сопоставление.
            var model = await ParseFileAsync(
                filePath,
                transferDate.Value,
                cancellationToken);

            var candidates = new List<ChildPayment>();

            var rejectedCount = 0;

            foreach (var order in model.Orders)
            {
                if (order.Amount == null ||
                    order.Amount <= 0 ||
                    string.IsNullOrWhiteSpace(order.PaymentOrderNumber) ||
                    order.MatchResult?.Status != "Совпадение" ||
                    !order.MatchResult.DocumentId.HasValue)
                {
                    rejectedCount++;
                    continue;
                }

                candidates.Add(new ChildPayment
                {
                    DocumentId = order.MatchResult.DocumentId.Value,
                    PaymentOrderNumber = order.PaymentOrderNumber.Trim(),
                    TransferDate = transferDate.Value,
                    Amount = order.Amount.Value
                });
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            // Получаем существующие платежи за эту дату.
            var documentIds = candidates
                .Select(x => x.DocumentId)
                .Distinct()
                .ToList();

            var orderNumbers = candidates
                .Select(x => x.PaymentOrderNumber)
                .Distinct()
                .ToList();

            var existingPayments = await _context.ChildPayments
                .AsNoTracking()
                .Where(x =>
                    documentIds.Contains(x.DocumentId) &&
                    x.TransferDate == transferDate.Value &&
                    orderNumbers.Contains(x.PaymentOrderNumber))
                .Select(x => new
                {
                    x.DocumentId,
                    x.PaymentOrderNumber,
                    x.TransferDate
                })
                .ToListAsync(cancellationToken);

            var existingKeys = existingPayments
                .Select(x => (
                    x.DocumentId,
                    x.PaymentOrderNumber,
                    x.TransferDate))
                .ToHashSet();

            // Проверяем также дубли внутри самого загруженного файла.
            var processedKeys = new HashSet<(
                int DocumentId,
                string PaymentOrderNumber,
                DateOnly TransferDate)>();

            var duplicateCount = 0;
            var paymentsToSave = new List<ChildPayment>();

            foreach (var payment in candidates)
            {
                var key = (
                    payment.DocumentId,
                    payment.PaymentOrderNumber,
                    payment.TransferDate);

                if (existingKeys.Contains(key) || !processedKeys.Add(key))
                {
                    duplicateCount++;
                    continue;
                }

                paymentsToSave.Add(payment);
            }

            if (paymentsToSave.Count > 0)
            {
                _context.ChildPayments.AddRange(paymentsToSave);

                await _context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            model.SavedCount = paymentsToSave.Count;
            model.DuplicateCount = duplicateCount;
            model.RejectedCount = rejectedCount;

            model.SaveMessage =
                $"Сохранение завершено. Добавлено: {model.SavedCount}. " +
                $"Пропущено как дубликаты: {model.DuplicateCount}. " +
                $"Не сохранено из-за ошибок сопоставления или данных: {model.RejectedCount}.";

            // После успешного сохранения удаляем временный файл.
            System.IO.File.Delete(filePath);

            return View("Import", model);
        }
    }
}
