using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Deduction;

public partial class ProceedingDocument
{
    public int DocumentId { get; set; }

    public string? ProceedingNumber { get; set; }

    public DateOnly? ProceedingDate { get; set; }

    public decimal? RetentionAmount { get; set; }

    public DateOnly? SendDate { get; set; }

    public virtual Document Document { get; set; } = null!;

    public virtual ICollection<ProceedingFee> ProceedingFees { get; set; } = new List<ProceedingFee>();
}
