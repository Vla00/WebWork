using Deduction.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Database.Deduction;
using MyPrograms.Data.Entities.Deduction;

namespace Deduction.Web.Controllers
{
    public class ObligatedController(DeductionDbContext context) : Controller
    {
        private readonly DeductionDbContext _context = context;

        // Список лиц, имеющих документы направления "Обязанные"
        public async Task<IActionResult> Index(bool showClosed = false)
        {
            var query = _context.Documents
                .AsNoTracking()
                .Where(d => d.DirectionId == 1);

            // По умолчанию показываем только действующие документы.
            if (!showClosed)
            {
                query = query.Where(d => d.CloseDate == null);
            }

            var documents = await query
                .OrderBy(d => d.Person.LastName)
                .ThenBy(d => d.Person.FirstName)
                .ThenBy(d => d.Person.MiddleName)
                .ThenBy(d => d.DocumentId)
                .Select(d => new ObligatedDocumentListItemViewModel
                {
                    DocumentId = d.DocumentId,
                    PersonId = d.PersonId,

                    PersonName = d.Person.LastName + " " +
                                 d.Person.FirstName + " " +
                                 (d.Person.MiddleName ?? ""),

                    Settlement = d.Person.Address != null
                        ? d.Person.Address.Country.country
                        : null,

                    ExecutiveDocumentNumber = d.ExecutiveDocumentNumber,
                    ExecutiveDocumentDate = d.ExecutiveDocumentDate,

                    ClaimantName = d.Claimant != null
                        ? d.Claimant.Name
                        : d.RecipientPerson != null
                            ? d.RecipientPerson.LastName + " " +
                              d.RecipientPerson.FirstName + " " +
                              (d.RecipientPerson.MiddleName ?? "")
                            : null,

                    RetentionNumber = d.ChildDocument != null
                        ? d.ChildDocument.RetentionNumber
                        : null,

                    CurrentPercent = d.ChildDocument != null
                        ? d.ChildDocument.CurrentPercent
                        : null,

                    LastPaymentOrderNumber = d.ChildDocument != null
                        ? d.ChildDocument.ChildPayments
                            .OrderByDescending(p => p.TransferDate)
                            .ThenByDescending(p => p.PaymentId)
                            .Select(p => p.PaymentOrderNumber)
                            .FirstOrDefault()
                        : null,

                    LastPaymentTransferDate = d.ChildDocument != null
                        ? d.ChildDocument.ChildPayments
                            .OrderByDescending(p => p.TransferDate)
                            .ThenByDescending(p => p.PaymentId)
                            .Select(p => (DateOnly?)p.TransferDate)
                            .FirstOrDefault()
                        : null,

                    StatusName = d.Status.Name,
                    CloseDate = d.CloseDate
                })
                .ToListAsync();

            var model = new ObligatedListViewModel
            {
                ShowClosed = showClosed,
                Documents = documents
            };

            return View(model);
        }

        // GET: Obligated/Create
        public async Task<IActionResult> Create(int personId)
        {
            var person = await _context.People
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PersonId == personId);

            if (person == null)
                return NotFound();

            ViewBag.PersonName = GetPersonName(person);

            var model = new ObligatedDocumentCreateViewModel
            {
                PersonId = person.PersonId,
                RecipientType = "Organization",
                RegistrationDate = DateOnly.FromDateTime(DateTime.Today),
                ConditionStartDate = DateOnly.FromDateTime(DateTime.Today)
            };

            await FillSelectLists(model);

            return View(model);
        }

        private static string GetPersonName(Person person)
        {
            return string.Join(" ", new[]
            {
                person.LastName,
                person.FirstName,
                person.MiddleName
            }.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        // POST: Obligated/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ObligatedDocumentCreateViewModel model)
        {
            // 1. Проверяем человека, в отношении которого создаётся документ.
            var person = await _context.People
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PersonId == model.PersonId);

            if (person == null)
            {
                ModelState.AddModelError(nameof(model.PersonId), "Человек не найден.");
            }
            else
            {
                ViewBag.PersonName = GetPersonName(person);
            }

            // 2. Проверяем тип документа.
            if (!await _context.DocumentTypes
                .AnyAsync(d => d.DocumentTypeId == model.DocumentTypeId))
            {
                ModelState.AddModelError(
                    nameof(model.DocumentTypeId),
                    "Выбранный тип документа не найден.");
            }

            // 3. Проверяем получателя.
            int? claimantId = null;
            int? recipientPersonId = null;

            if (model.RecipientType == "Organization")
            {
                if (!model.ClaimantId.HasValue)
                {
                    ModelState.AddModelError(
                        nameof(model.ClaimantId),
                        "Выберите организацию-получателя.");
                }
                else if (!await _context.Claimants
                    .AnyAsync(c => c.ClaimantId == model.ClaimantId.Value))
                {
                    ModelState.AddModelError(
                        nameof(model.ClaimantId),
                        "Выбранная организация не найдена.");
                }
                else
                {
                    claimantId = model.ClaimantId.Value;
                }
            }
            else if (model.RecipientType == "Person")
            {
                if (!model.RecipientPersonId.HasValue)
                {
                    ModelState.AddModelError(
                        nameof(model.RecipientPersonId),
                        "Выберите физическое лицо-получателя.");
                }
                else
                {
                    var recipient = await _context.People
                        .AsNoTracking()
                        .Where(p => p.PersonId == model.RecipientPersonId.Value)
                        .Select(p => new
                        {
                            p.PersonId,
                            p.LastName,
                            p.FirstName,
                            p.MiddleName
                        })
                        .FirstOrDefaultAsync();

                    if (recipient == null)
                    {
                        ModelState.AddModelError(
                            nameof(model.RecipientPersonId),
                            "Выбранное физическое лицо не найдено.");
                    }
                    else
                    {
                        recipientPersonId = recipient.PersonId;

                        ViewBag.RecipientPersonName = string.Join(" ", new[]
                        {
                recipient.LastName,
                recipient.FirstName,
                recipient.MiddleName
            }.Where(x => !string.IsNullOrWhiteSpace(x)));
                    }
                }
            }
            else
            {
                ModelState.AddModelError(
                    nameof(model.RecipientType),
                    "Выбран неправильный тип получателя.");
            }

            // 4. Проверяем даты обязанности.
            if (model.ObligationStartDate.HasValue &&
                model.ObligationEndDate.HasValue &&
                model.ObligationEndDate.Value < model.ObligationStartDate.Value)
            {
                ModelState.AddModelError(
                    nameof(model.ObligationEndDate),
                    "Дата окончания обязанности не может быть раньше даты начала.");
            }

            // 5. Проверяем статус.
            if (!await _context.Statuses
                .AnyAsync(s => s.StatusId == model.StatusId))
            {
                ModelState.AddModelError(
                    nameof(model.StatusId),
                    "Выбранный статус не найден.");
            }

            // 6. Проверяем специалиста.
            if (model.SpecialistId.HasValue &&
                !await _context.Specialists
                    .AnyAsync(s => s.SpecialistId == model.SpecialistId.Value))
            {
                ModelState.AddModelError(
                    nameof(model.SpecialistId),
                    "Выбранный специалист не найден.");
            }

            if (!ModelState.IsValid)
            {
                await FillSelectLists(model);
                return View(model);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // 7. Основная запись документа.
                var document = new Document
                {
                    PersonId = model.PersonId,
                    DocumentTypeId = model.DocumentTypeId,
                    ExecutiveDocumentNumber = model.ExecutiveDocumentNumber,
                    ExecutiveDocumentDate = model.ExecutiveDocumentDate,
                    CoverLetterNumber = model.CoverLetterNumber,
                    CoverLetterDate = model.CoverLetterDate,

                    ClaimantId = claimantId,
                    RecipientPersonId = recipientPersonId,

                    SpecialistId = model.SpecialistId,
                    StatusId = model.StatusId,
                    RegistrationDate = model.RegistrationDate,
                    Notes = model.Notes,

                    ObligationStartDate = model.ObligationStartDate,
                    ObligationEndDate = model.ObligationEndDate,

                    // 1 — направление "Обязанные".
                    DirectionId = 1
                };

                _context.Documents.Add(document);

                await _context.SaveChangesAsync();

                // 8. Общая информация об удержании.
                var childDocument = new ChildDocument
                {
                    DocumentId = document.DocumentId,
                    RetentionNumber = model.RetentionNumber,
                    CurrentPercent = model.CurrentPercent,
                    TotalDebtAmount = model.TotalDebtAmount
                };

                _context.ChildDocuments.Add(childDocument);

                // 9. Первоначальная история условий документа.
                var conditionHistory = new DocumentConditionHistory
                {
                    DocumentId = document.DocumentId,

                    ClaimantId = claimantId,
                    RecipientPersonId = recipientPersonId,

                    PercentValue = model.CurrentPercent,
                    TotalDebtAmount = model.TotalDebtAmount,
                    StartDate = model.ConditionStartDate,
                    EndDate = null
                };

                _context.DocumentConditionHistories.Add(conditionHistory);

                // 10. Первоначальная история статуса.
                var statusHistory = new DocumentStatusHistory
                {
                    DocumentId = document.DocumentId,
                    StatusId = model.StatusId
                };

                _context.DocumentStatusHistories.Add(statusHistory);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Документ успешно зарегистрирован.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Не удалось сохранить документ. Проверьте данные и попробуйте ещё раз.");

                await FillSelectLists(model);

                return View(model);
            }
        }

        // Заполнение выпадающих списков.
        private async Task FillSelectLists(ObligatedDocumentCreateViewModel model)
        {
            model.DocumentTypes = await _context.DocumentTypes
                .AsNoTracking()
                .OrderBy(d => d.Name)
                .Select(d => new SelectListItem
                {
                    Value = d.DocumentTypeId.ToString(),
                    Text = d.Name
                })
                .ToListAsync();

            model.Claimants = await _context.Claimants
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.ClaimantId.ToString(),
                    Text = c.Name
                })
                .ToListAsync();

            model.Specialists = await _context.Specialists
                .AsNoTracking()
                .OrderBy(s => s.FullName)
                .Select(s => new SelectListItem
                {
                    Value = s.SpecialistId.ToString(),
                    Text = s.FullName
                })
                .ToListAsync();

            model.Specialists.Insert(0, new SelectListItem
            {
                Value = "",
                Text = "Не выбран"
            });

            model.Statuses = await _context.Statuses
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.StatusId.ToString(),
                    Text = s.Name
                })
                .ToListAsync();
        }

        // Поиск физического лица — получателя средств.
        [HttpGet]
        public async Task<IActionResult> SearchRecipientPeople(string term)
        {
            if (string.IsNullOrWhiteSpace(term) || term.Trim().Length < 2)
                return Json(Array.Empty<object>());

            term = term.Trim();

            var people = await _context.People
                .AsNoTracking()
                .Where(p =>
                    p.LastName.Contains(term) ||
                    p.FirstName.Contains(term) ||
                    (p.MiddleName != null && p.MiddleName.Contains(term)) ||
                    (p.LIK != null && p.LIK.Contains(term)))
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .Take(15)
                .Select(p => new
                {
                    id = p.PersonId,
                    name = p.LastName + " " + p.FirstName +
                           (p.MiddleName == null ? "" : " " + p.MiddleName)
                })
                .ToListAsync();

            return Json(people);
        }

        // GET: Obligated/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var document = await _context.Documents
                .AsNoTracking()
                .Where(d => d.DocumentId == id && d.DirectionId == 1)

                .Include(d => d.Person)
                    .ThenInclude(p => p.Address)
                        .ThenInclude(a => a!.Country)
                            .ThenInclude(c => c.fk_selsovetNavigation)

                .Include(d => d.DocumentType)
                .Include(d => d.Claimant)
                .Include(d => d.RecipientPerson)
                .Include(d => d.Specialist)
                .Include(d => d.Status)
                .Include(d => d.ChildDocument)
                    .ThenInclude(cd => cd.ChildPayments)

                .Include(d => d.ConditionHistories)
                    .ThenInclude(h => h.Claimant)

                .Include(d => d.ConditionHistories)
                    .ThenInclude(h => h.RecipientPerson)

                .Include(d => d.DocumentStatusHistories)
                    .ThenInclude(h => h.Status)

                .FirstOrDefaultAsync();

            if (document == null)
                return NotFound();

            var address = document.Person.Address;

            var model = new ObligatedDocumentDetailsViewModel
            {
                DocumentId = document.DocumentId,

                // Обязанное лицо
                PersonId = document.Person.PersonId,
                PersonName = GetPersonName(document.Person),
                DateBirth = document.Person.DateBirth,

                Settlement = address?.Country.country,

                Address = address == null
                    ? null
                    : string.Join(", ", new[]
                    {
                address.Street,
                address.House,
                address.Building,
                address.Apartment
                    }.Where(x => !string.IsNullOrWhiteSpace(x))),

                // Исполнительный документ
                DocumentTypeName = document.DocumentType.Name,
                ExecutiveDocumentNumber = document.ExecutiveDocumentNumber,
                ExecutiveDocumentDate = document.ExecutiveDocumentDate,

                // Сопроводительное письмо
                CoverLetterNumber = document.CoverLetterNumber,
                CoverLetterDate = document.CoverLetterDate,

                // Регистрация и ответственные
                RegistrationDate = document.RegistrationDate,
                SpecialistName = document.Specialist?.FullName,
                StatusName = document.Status.Name,
                CloseDate = document.CloseDate,
                Notes = document.Notes,

                // Получатель
                RecipientName = document.Claimant != null
                    ? document.Claimant.Name
                    : document.RecipientPerson != null
                        ? GetPersonName(document.RecipientPerson)
                        : null,

                RecipientType = document.Claimant != null
                    ? "Организация"
                    : document.RecipientPerson != null
                        ? "Физическое лицо"
                        : null,

                // Текущие условия удержания
                RetentionNumber = document.ChildDocument?.RetentionNumber,
                CurrentPercent = document.ChildDocument?.CurrentPercent,
                TotalDebtAmount = document.ChildDocument?.TotalDebtAmount,

                // История платежей
                Payments = document.ChildDocument?.ChildPayments
                    .OrderByDescending(p => p.TransferDate)
                    .ThenByDescending(p => p.PaymentId)
                    .Select(p => new ObligatedPaymentHistoryItemViewModel
                    {
                        PaymentOrderNumber = p.PaymentOrderNumber,
                        TransferDate = p.TransferDate,
                        Amount = p.Amount
                    })
                    .ToList() ?? [],

                // Период обязанности
                ObligationStartDate = document.ObligationStartDate,
                ObligationEndDate = document.ObligationEndDate,

                // История условий
                ConditionHistories = document.ConditionHistories
                    .OrderByDescending(h => h.StartDate)
                    .Select(h => new ObligatedConditionHistoryItemViewModel
                    {
                        RecipientName = h.Claimant != null
                            ? h.Claimant.Name
                            : h.RecipientPerson != null
                                ? GetPersonName(h.RecipientPerson)
                                : null,

                        PercentValue = h.PercentValue,
                        TotalDebtAmount = h.TotalDebtAmount,
                        StartDate = h.StartDate,
                        EndDate = h.EndDate
                    })
                    .ToList(),

                // История статусов
                StatusHistories = document.DocumentStatusHistories
                    .OrderByDescending(h => h.ChangeDate)
                    .Select(h => new ObligatedStatusHistoryItemViewModel
                    {
                        StatusName = h.Status.Name,
                        ChangeDate = h.ChangeDate,
                        Comment = h.Comment
                    })
                    .ToList()
            };

            return View(model);
        }

        // GET: Obligated/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var document = await _context.Documents
                .AsNoTracking()
                .Include(d => d.Person)
                .FirstOrDefaultAsync(d => d.DocumentId == id && d.DirectionId == 1);

            if (document == null)
                return NotFound();

            var model = new ObligatedDocumentEditViewModel
            {
                DocumentId = document.DocumentId,
                DocumentTypeId = document.DocumentTypeId,
                ExecutiveDocumentNumber = document.ExecutiveDocumentNumber,
                ExecutiveDocumentDate = document.ExecutiveDocumentDate,
                CoverLetterNumber = document.CoverLetterNumber,
                CoverLetterDate = document.CoverLetterDate,
                SpecialistId = document.SpecialistId,
                RegistrationDate = document.RegistrationDate,
                Notes = document.Notes,
                ObligationStartDate = document.ObligationStartDate,
                ObligationEndDate = document.ObligationEndDate,
                PersonName = GetPersonName(document.Person)
            };

            await FillEditSelectLists(model);

            return View(model);
        }

        // POST: Obligated/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ObligatedDocumentEditViewModel model)
        {
            var document = await _context.Documents
                .FirstOrDefaultAsync(d => d.DocumentId == model.DocumentId && d.DirectionId == 1);

            if (document == null)
                return NotFound();

            // Проверка периода обязанности
            if (model.ObligationStartDate.HasValue &&
                model.ObligationEndDate.HasValue &&
                model.ObligationEndDate.Value < model.ObligationStartDate.Value)
            {
                ModelState.AddModelError(
                    nameof(model.ObligationEndDate),
                    "Дата окончания не может быть раньше даты начала.");
            }

            // Проверяем тип документа
            if (!await _context.DocumentTypes.AnyAsync(
                d => d.DocumentTypeId == model.DocumentTypeId))
            {
                ModelState.AddModelError(
                    nameof(model.DocumentTypeId),
                    "Выбранный тип документа не найден.");
            }

            // Проверяем специалиста
            if (model.SpecialistId.HasValue &&
                !await _context.Specialists.AnyAsync(
                    s => s.SpecialistId == model.SpecialistId.Value))
            {
                ModelState.AddModelError(
                    nameof(model.SpecialistId),
                    "Выбранный специалист не найден.");
            }

            if (!ModelState.IsValid)
            {
                var person = await _context.People
                    .AsNoTracking()
                    .FirstAsync(p => p.PersonId == document.PersonId);

                model.PersonName = GetPersonName(person);

                await FillEditSelectLists(model);

                return View(model);
            }

            // Меняем только разрешённые поля
            document.DocumentTypeId = model.DocumentTypeId;
            document.ExecutiveDocumentNumber = model.ExecutiveDocumentNumber;
            document.ExecutiveDocumentDate = model.ExecutiveDocumentDate;
            document.CoverLetterNumber = model.CoverLetterNumber;
            document.CoverLetterDate = model.CoverLetterDate;
            document.SpecialistId = model.SpecialistId;
            document.RegistrationDate = model.RegistrationDate;
            document.Notes = model.Notes;
            document.ObligationStartDate = model.ObligationStartDate;
            document.ObligationEndDate = model.ObligationEndDate;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = document.DocumentId });
        }

        private async Task FillEditSelectLists(ObligatedDocumentEditViewModel model)
        {
            model.DocumentTypes = await _context.DocumentTypes
                .AsNoTracking()
                .OrderBy(d => d.Name)
                .Select(d => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = d.DocumentTypeId.ToString(),
                    Text = d.Name
                })
                .ToListAsync();

            model.Specialists = await _context.Specialists
                .AsNoTracking()
                .OrderBy(s => s.FullName)
                .Select(s => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = s.SpecialistId.ToString(),
                    Text = s.FullName
                })
                .ToListAsync();
        }

        // GET: Obligated/EditConditions/5
        public async Task<IActionResult> EditConditions(int id)
        {
            var document = await _context.Documents
                .AsNoTracking()
                .Include(d => d.Person)
                .Include(d => d.Claimant)
                .Include(d => d.RecipientPerson)
                .Include(d => d.ChildDocument)
                .Include(d => d.ConditionHistories)
                .FirstOrDefaultAsync(d => d.DocumentId == id && d.DirectionId == 1);

            if (document == null)
                return NotFound();

            var currentHistory = document.ConditionHistories
                .Where(h => h.EndDate == null)
                .OrderByDescending(h => h.StartDate)
                .FirstOrDefault();

            var model = new ObligatedConditionEditViewModel
            {
                DocumentId = document.DocumentId,

                RetentionNumber = document.ChildDocument?.RetentionNumber,

                PercentValue = document.ChildDocument?.CurrentPercent ?? 0,

                TotalDebtAmount = document.ChildDocument?.TotalDebtAmount,

                RecipientType = document.ClaimantId.HasValue
                    ? "Organization"
                    : "Person",

                ClaimantId = document.ClaimantId,

                RecipientPersonId = document.RecipientPersonId,

                PersonName = GetPersonName(document.Person),

                CurrentRecipientName = document.Claimant?.Name
                    ?? (document.RecipientPerson != null
                        ? GetPersonName(document.RecipientPerson)
                        : null),

                CurrentPercent = currentHistory?.PercentValue,

                CurrentConditionStartDate = currentHistory?.StartDate,

                StartDate = DateOnly.FromDateTime(DateTime.Today)
            };

            await FillConditionEditSelectLists(model);

            return View(model);
        }

        private async Task FillConditionEditSelectLists(ObligatedConditionEditViewModel model)
        {
            model.Claimants = await _context.Claimants
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = c.ClaimantId.ToString(),
                    Text = c.Name
                })
                .ToListAsync();
        }

        // POST: Obligated/EditConditions
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditConditions(ObligatedConditionEditViewModel model)
        {
            var document = await _context.Documents
                .Include(d => d.ChildDocument)
                .Include(d => d.ConditionHistories)
                .FirstOrDefaultAsync(d =>
                    d.DocumentId == model.DocumentId &&
                    d.DirectionId == 1);

            if (document == null)
                return NotFound();

            int? claimantId = null;
            int? recipientPersonId = null;

            // Проверка получателя
            if (model.RecipientType == "Organization")
            {
                if (!model.ClaimantId.HasValue)
                {
                    ModelState.AddModelError(
                        nameof(model.ClaimantId),
                        "Выберите организацию-получателя.");
                }
                else if (!await _context.Claimants.AnyAsync(
                    c => c.ClaimantId == model.ClaimantId.Value))
                {
                    ModelState.AddModelError(
                        nameof(model.ClaimantId),
                        "Организация не найдена.");
                }
                else
                {
                    claimantId = model.ClaimantId.Value;
                }
            }
            else if (model.RecipientType == "Person")
            {
                if (!model.RecipientPersonId.HasValue)
                {
                    ModelState.AddModelError(
                        nameof(model.RecipientPersonId),
                        "Выберите физическое лицо-получателя.");
                }
                else if (!await _context.People.AnyAsync(
                    p => p.PersonId == model.RecipientPersonId.Value))
                {
                    ModelState.AddModelError(
                        nameof(model.RecipientPersonId),
                        "Физическое лицо не найдено.");
                }
                else
                {
                    recipientPersonId = model.RecipientPersonId.Value;
                }
            }
            else
            {
                ModelState.AddModelError(
                    nameof(model.RecipientType),
                    "Выбран неправильный тип получателя.");
            }

            // Проверяем дату относительно последней записи истории
            var lastHistory = document.ConditionHistories
                .OrderByDescending(h => h.StartDate)
                .FirstOrDefault();

            if (lastHistory != null && model.StartDate <= lastHistory.StartDate)
            {
                ModelState.AddModelError(
                    nameof(model.StartDate),
                    $"Дата новых условий должна быть позже {lastHistory.StartDate:dd.MM.yyyy}.");
            }

            if (!ModelState.IsValid)
            {
                var person = await _context.People
                    .AsNoTracking()
                    .FirstAsync(p => p.PersonId == document.PersonId);

                model.PersonName = GetPersonName(person);

                model.CurrentRecipientName = document.ClaimantId.HasValue
                    ? await _context.Claimants
                        .Where(c => c.ClaimantId == document.ClaimantId.Value)
                        .Select(c => c.Name)
                        .FirstOrDefaultAsync()
                    : document.RecipientPersonId.HasValue
                        ? await _context.People
                            .Where(p => p.PersonId == document.RecipientPersonId.Value)
                            .Select(p => p.LastName + " " + p.FirstName +
                                (p.MiddleName == null ? "" : " " + p.MiddleName))
                            .FirstOrDefaultAsync()
                        : null;

                model.CurrentPercent = document.ChildDocument?.CurrentPercent;
                model.CurrentConditionStartDate = lastHistory?.StartDate;

                await FillConditionEditSelectLists(model);

                return View(model);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Закрываем предыдущие действующие условия
                var activeHistories = document.ConditionHistories
                    .Where(h => h.EndDate == null)
                    .ToList();

                foreach (var history in activeHistories)
                {
                    history.EndDate = model.StartDate.AddDays(-1);
                }

                // Создаём новую запись истории
                var newHistory = new DocumentConditionHistory
                {
                    DocumentId = document.DocumentId,
                    ClaimantId = claimantId,
                    RecipientPersonId = recipientPersonId,
                    PercentValue = model.PercentValue,
                    TotalDebtAmount = model.TotalDebtAmount,
                    StartDate = model.StartDate,
                    EndDate = null
                };

                _context.DocumentConditionHistories.Add(newHistory);

                // Обновляем текущего получателя документа
                document.ClaimantId = claimantId;
                document.RecipientPersonId = recipientPersonId;

                // Обновляем ChildDocument
                if (document.ChildDocument == null)
                {
                    document.ChildDocument = new ChildDocument
                    {
                        DocumentId = document.DocumentId
                    };
                }

                document.ChildDocument.RetentionNumber = model.RetentionNumber;
                document.ChildDocument.CurrentPercent = model.PercentValue;
                document.ChildDocument.TotalDebtAmount = model.TotalDebtAmount;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return RedirectToAction(nameof(Details),
                    new { id = document.DocumentId });
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Не удалось сохранить новые условия удержания.");

                var person = await _context.People
                    .AsNoTracking()
                    .FirstAsync(p => p.PersonId == document.PersonId);

                model.PersonName = GetPersonName(person);

                await FillConditionEditSelectLists(model);

                return View(model);
            }
        }

        // GET: Obligated/ChangeStatus/5
        public async Task<IActionResult> ChangeStatus(int id)
        {
            var document = await _context.Documents
                .AsNoTracking()
                .Include(d => d.Person)
                .Include(d => d.Status)
                .FirstOrDefaultAsync(d =>
                    d.DocumentId == id &&
                    d.DirectionId == 1);

            if (document == null)
                return NotFound();

            var model = new ObligatedStatusEditViewModel
            {
                DocumentId = document.DocumentId,
                PersonName = GetPersonName(document.Person),
                CurrentStatusId = document.StatusId,
                CurrentStatusName = document.Status.Name,
                StatusId = document.StatusId,
                ChangeDate = DateTime.Now,
                CloseDocument = document.CloseDate.HasValue,
                CloseDate = document.CloseDate
            };

            await FillStatusEditSelectLists(model);

            return View(model);
        }

        private async Task FillStatusEditSelectLists(ObligatedStatusEditViewModel model)
        {
            model.Statuses = await _context.Statuses
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = s.StatusId.ToString(),
                    Text = s.Name
                })
                .ToListAsync();
        }

        // POST: Obligated/ChangeStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(ObligatedStatusEditViewModel model)
        {
            var document = await _context.Documents
                .Include(d => d.Person)
                .FirstOrDefaultAsync(d =>
                    d.DocumentId == model.DocumentId &&
                    d.DirectionId == 1);

            if (document == null)
                return NotFound();

            // Проверяем выбранный статус
            if (!await _context.Statuses.AnyAsync(
                s => s.StatusId == model.StatusId))
            {
                ModelState.AddModelError(
                    nameof(model.StatusId),
                    "Выбранный статус не найден.");
            }

            // Проверка даты закрытия
            if (model.CloseDocument && !model.CloseDate.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.CloseDate),
                    "Укажите дату закрытия документа.");
            }

            if (model.CloseDocument &&
                model.CloseDate.HasValue &&
                model.CloseDate.Value > DateOnly.FromDateTime(model.ChangeDate))
            {
                ModelState.AddModelError(
                    nameof(model.CloseDate),
                    "Дата закрытия не может быть позже даты изменения статуса.");
            }

            if (!ModelState.IsValid)
            {
                model.PersonName = GetPersonName(document.Person);

                model.CurrentStatusId = document.StatusId;

                model.CurrentStatusName = await _context.Statuses
                    .Where(s => s.StatusId == document.StatusId)
                    .Select(s => s.Name)
                    .FirstOrDefaultAsync();

                await FillStatusEditSelectLists(model);

                return View(model);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Изменяем текущий статус
                document.StatusId = model.StatusId;

                // Закрытие / повторное открытие
                document.CloseDate = model.CloseDocument
                    ? model.CloseDate
                    : null;

                // Добавляем запись в историю
                var history = new DocumentStatusHistory
                {
                    DocumentId = document.DocumentId,
                    StatusId = model.StatusId,
                    ChangeDate = model.ChangeDate,
                    Comment = model.Comment
                };

                _context.DocumentStatusHistories.Add(history);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return RedirectToAction(nameof(Details),
                    new { id = document.DocumentId });
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Не удалось сохранить изменение статуса.");

                model.PersonName = GetPersonName(document.Person);

                model.CurrentStatusName = await _context.Statuses
                    .Where(s => s.StatusId == document.StatusId)
                    .Select(s => s.Name)
                    .FirstOrDefaultAsync();

                await FillStatusEditSelectLists(model);

                return View(model);
            }
        }
    }
}
