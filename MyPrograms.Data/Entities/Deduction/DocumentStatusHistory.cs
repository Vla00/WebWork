namespace MyPrograms.Data.Entities.Deduction;

public partial class DocumentStatusHistory
{
    public int HistoryId { get; set; }

    public int DocumentId { get; set; }

    public int StatusId { get; set; }

    public DateTime ChangeDate { get; set; }

    public string? Comment { get; set; }

    public virtual Document Document { get; set; } = null!;

    public virtual Status Status { get; set; } = null!;
}