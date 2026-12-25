namespace MyPrograms.Data.Entities.Deduction;

public partial class Claimant
{
    /// <summary>
    /// это организация или учреждение, являющееся получателем удержанных денежных средств.
    /// </summary>
    public int ClaimantId { get; set; }

    public string Name { get; set; } = null!;

    public string? UNP { get; set; }

    public string? Address { get; set; }

    public virtual ICollection<Document> Documents { get; set; } = [];

    public virtual ICollection<DocumentConditionHistory> ConditionHistories { get; set; } = [];
}
