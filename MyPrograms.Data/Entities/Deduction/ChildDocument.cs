namespace MyPrograms.Data.Entities.Deduction;

public partial class ChildDocument
{
    public int DocumentId { get; set; }

    public string? RetentionNumber { get; set; }

    public decimal CurrentPercent { get; set; }

    public virtual ICollection<ChildPayment> ChildPayments { get; set; } = [];

    public virtual ICollection<ChildPercentHistory> ChildPercentHistories { get; set; } = [];

    public virtual Document Document { get; set; } = null!;

    public decimal? TotalDebtAmount { get; set; }
}
