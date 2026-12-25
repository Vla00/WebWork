
namespace MyPrograms.Data.Entities.Deduction
{
    public partial class DocumentConditionHistory
    {
        public int HistoryId { get; set; }

        public int DocumentId { get; set; }

        public int? ClaimantId { get; set; }

        public decimal PercentValue { get; set; }

        public decimal? TotalDebtAmount { get; set; }

        public DateOnly StartDate { get; set; }

        public DateOnly? EndDate { get; set; }

        public virtual Document Document { get; set; } = null!;

        public virtual Claimant? Claimant { get; set; } = null!;

        public int? RecipientPersonId { get; set; }

        public virtual Person? RecipientPerson { get; set; }
    }
}
