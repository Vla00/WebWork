namespace Deduction.Web.Models
{
    public class ObligatedPersonViewModel
    {
        public int PersonId { get; set; }

        public string FullName { get; set; } = string.Empty;

        public DateOnly DateBirth { get; set; }

        public string? LIK { get; set; }

        public string Address { get; set; } = string.Empty;

        public int DocumentsCount { get; set; }

        public DateOnly? DateDeath { get; set; }
    }

    public class ObligatedListViewModel
    {
        public bool ShowClosed { get; set; }

        public List<ObligatedDocumentListItemViewModel> Documents { get; set; } = [];
    }

    public class ObligatedDocumentListItemViewModel
    {
        public int DocumentId { get; set; }

        public int PersonId { get; set; }

        public string PersonName { get; set; } = string.Empty;

        public string? Settlement { get; set; }

        public string? ExecutiveDocumentNumber { get; set; }

        public DateOnly? ExecutiveDocumentDate { get; set; }

        public string? ClaimantName { get; set; }

        public string? RetentionNumber { get; set; }

        public decimal? CurrentPercent { get; set; }

        public string? StatusName { get; set; }

        public DateOnly? CloseDate { get; set; }

        public bool IsClosed => CloseDate.HasValue;

        public string? LastPaymentOrderNumber { get; set; }

        public DateOnly? LastPaymentTransferDate { get; set; }
    }
}
