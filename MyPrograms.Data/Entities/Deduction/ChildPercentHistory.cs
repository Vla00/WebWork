
namespace MyPrograms.Data.Entities.Deduction;

public partial class ChildPercentHistory
{
    public int HistoryId { get; set; }

    public int DocumentId { get; set; }

    public decimal PercentValue { get; set; }

    public string? ChangeDocumentNumber { get; set; }

    public DateOnly? ChangeDocumentDate { get; set; }

    public DateTime CreateDate { get; set; }

    public virtual ChildDocument Document { get; set; } = null!;
}
