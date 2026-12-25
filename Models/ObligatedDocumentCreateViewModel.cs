using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Deduction.Web.Models
{
    public class ObligatedDocumentCreateViewModel
    {
        [Required(ErrorMessage = "Выберите человека")]
        [Display(Name = "Человек")]
        public int PersonId { get; set; }

        [Required(ErrorMessage = "Выберите тип документа")]
        [Display(Name = "Тип документа")]
        public byte DocumentTypeId { get; set; }

        [Display(Name = "Номер исполнительного документа")]
        public string? ExecutiveDocumentNumber { get; set; }

        [Display(Name = "Дата исполнительного документа")]
        public DateOnly? ExecutiveDocumentDate { get; set; }

        [Display(Name = "Номер сопроводительного письма")]
        public string? CoverLetterNumber { get; set; }

        [Display(Name = "Дата сопроводительного письма")]
        public DateOnly? CoverLetterDate { get; set; }

        [Display(Name = "Организация-получатель")]
        public int? ClaimantId { get; set; }

        [Display(Name = "Физическое лицо-получатель")]
        public int? RecipientPersonId { get; set; }

        [Required(ErrorMessage = "Выберите тип получателя")]
        public string RecipientType { get; set; } = "Organization";

        [Display(Name = "Специалист")]
        public int? SpecialistId { get; set; }

        [Required(ErrorMessage = "Выберите статус")]
        [Display(Name = "Статус")]
        public int StatusId { get; set; }

        [Display(Name = "Дата регистрации")]
        public DateOnly? RegistrationDate { get; set; }

        [Display(Name = "Примечание")]
        public string? Notes { get; set; }

        [Display(Name = "Номер удержания")]
        public string? RetentionNumber { get; set; }

        [Range(typeof(decimal), "0", "100",
            ErrorMessage = "Процент должен быть от 0 до 100")]
        [Display(Name = "Процент удержания")]
        public decimal CurrentPercent { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999",
            ErrorMessage = "Сумма задолженности не может быть отрицательной")]
        [Display(Name = "Сумма задолженности")]
        public decimal? TotalDebtAmount { get; set; }

        [Required(ErrorMessage = "Укажите дату начала действия условий")]
        [Display(Name = "Дата начала действия условий")]
        public DateOnly ConditionStartDate { get; set; }

        [Display(Name = "Обязанным является с")]
        public DateOnly? ObligationStartDate { get; set; }

        [Display(Name = "Обязанным является по")]
        public DateOnly? ObligationEndDate { get; set; }

        public List<SelectListItem> People { get; set; } = [];
        public List<SelectListItem> DocumentTypes { get; set; } = [];
        public List<SelectListItem> Claimants { get; set; } = [];
        public List<SelectListItem> Specialists { get; set; } = [];
        public List<SelectListItem> Statuses { get; set; } = [];
    }

    public class ObligatedDocumentDetailsViewModel
    {
        public int DocumentId { get; set; }

        // Обязанное лицо
        public int PersonId { get; set; }
        public string PersonName { get; set; } = string.Empty;
        public DateOnly? DateBirth { get; set; }
        public string? Settlement { get; set; }
        public string? Address { get; set; }

        // Исполнительный документ
        public string? DocumentTypeName { get; set; }
        public string? ExecutiveDocumentNumber { get; set; }
        public DateOnly? ExecutiveDocumentDate { get; set; }

        // Сопроводительное письмо
        public string? CoverLetterNumber { get; set; }
        public DateOnly? CoverLetterDate { get; set; }

        // Регистрация и ответственные
        public DateOnly? RegistrationDate { get; set; }
        public string? SpecialistName { get; set; }
        public string? StatusName { get; set; }
        public DateOnly? CloseDate { get; set; }
        public string? Notes { get; set; }

        // Получатель
        public string? RecipientName { get; set; }
        public string? RecipientType { get; set; }

        // Текущие условия удержания
        public string? RetentionNumber { get; set; }
        public decimal? CurrentPercent { get; set; }
        public decimal? TotalDebtAmount { get; set; }

        // Период обязанности
        public DateOnly? ObligationStartDate { get; set; }
        public DateOnly? ObligationEndDate { get; set; }

        // История условий
        public List<ObligatedConditionHistoryItemViewModel> ConditionHistories { get; set; } = [];

        // История статусов
        public List<ObligatedStatusHistoryItemViewModel> StatusHistories { get; set; } = [];

        // История платежей
        public List<ObligatedPaymentHistoryItemViewModel> Payments { get; set; } = [];

        public decimal PaymentsTotal => Payments.Sum(x => x.Amount);
    }

    public class ObligatedPaymentHistoryItemViewModel
    {
        public string PaymentOrderNumber { get; set; } = string.Empty;

        public DateOnly TransferDate { get; set; }

        public decimal Amount { get; set; }
    }

    public class ObligatedConditionHistoryItemViewModel
    {
        public string? RecipientName { get; set; }
        public decimal PercentValue { get; set; }
        public decimal? TotalDebtAmount { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }

    public class ObligatedStatusHistoryItemViewModel
    {
        public string StatusName { get; set; } = string.Empty;
        public DateTime ChangeDate { get; set; }
        public string? Comment { get; set; }
    }

    public class ObligatedDocumentEditViewModel
    {
        public int DocumentId { get; set; }

        [Required(ErrorMessage = "Выберите тип документа")]
        [Display(Name = "Тип документа")]
        public byte DocumentTypeId { get; set; }

        [Display(Name = "Номер исполнительного документа")]
        public string? ExecutiveDocumentNumber { get; set; }

        [Display(Name = "Дата исполнительного документа")]
        public DateOnly? ExecutiveDocumentDate { get; set; }

        [Display(Name = "Номер сопроводительного письма")]
        public string? CoverLetterNumber { get; set; }

        [Display(Name = "Дата сопроводительного письма")]
        public DateOnly? CoverLetterDate { get; set; }

        [Display(Name = "Специалист")]
        public int? SpecialistId { get; set; }

        [Display(Name = "Дата регистрации")]
        public DateOnly? RegistrationDate { get; set; }

        [Display(Name = "Примечание")]
        public string? Notes { get; set; }

        [Display(Name = "Обязанным является с")]
        public DateOnly? ObligationStartDate { get; set; }

        [Display(Name = "Обязанным является по")]
        public DateOnly? ObligationEndDate { get; set; }

        // Для отображения
        public string PersonName { get; set; } = string.Empty;

        public List<SelectListItem> DocumentTypes { get; set; } = [];

        public List<SelectListItem> Specialists { get; set; } = [];
    }

    public class ObligatedConditionEditViewModel
    {
        public int DocumentId { get; set; }

        [Display(Name = "Номер удержания")]
        public string? RetentionNumber { get; set; }

        [Range(typeof(decimal), "0", "100",
            ErrorMessage = "Процент должен быть от 0 до 100")]
        [Display(Name = "Процент удержания")]
        public decimal PercentValue { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999",
            ErrorMessage = "Задолженность не может быть отрицательной")]
        [Display(Name = "Сумма задолженности")]
        public decimal? TotalDebtAmount { get; set; }

        [Required(ErrorMessage = "Укажите дату начала новых условий")]
        [Display(Name = "Дата начала новых условий")]
        public DateOnly StartDate { get; set; }

        [Required(ErrorMessage = "Выберите тип получателя")]
        public string RecipientType { get; set; } = "Organization";

        [Display(Name = "Организация-получатель")]
        public int? ClaimantId { get; set; }

        [Display(Name = "Физическое лицо-получатель")]
        public int? RecipientPersonId { get; set; }

        public string PersonName { get; set; } = string.Empty;

        public string? CurrentRecipientName { get; set; }

        public decimal? CurrentPercent { get; set; }

        public DateOnly? CurrentConditionStartDate { get; set; }

        public List<SelectListItem> Claimants { get; set; } = [];
    }

    public class ObligatedStatusEditViewModel
    {
        public int DocumentId { get; set; }

        public string PersonName { get; set; } = string.Empty;

        public string? CurrentStatusName { get; set; }

        public int CurrentStatusId { get; set; }

        [Required(ErrorMessage = "Выберите новый статус")]
        [Display(Name = "Новый статус")]
        public int StatusId { get; set; }

        [Required(ErrorMessage = "Укажите дату изменения")]
        [Display(Name = "Дата изменения")]
        public DateTime ChangeDate { get; set; }

        [Display(Name = "Комментарий")]
        public string? Comment { get; set; }

        [Display(Name = "Закрыть документ")]
        public bool CloseDocument { get; set; }

        [Display(Name = "Дата закрытия")]
        public DateOnly? CloseDate { get; set; }

        public List<SelectListItem> Statuses { get; set; } = [];
    }
}
