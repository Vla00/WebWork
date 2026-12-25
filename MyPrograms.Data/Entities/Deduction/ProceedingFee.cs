using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Deduction;

public partial class ProceedingFee
{
    public int FeeId { get; set; }

    public int DocumentId { get; set; }

    public decimal Amount { get; set; }

    public DateOnly? FeeDate { get; set; }

    public string? Comment { get; set; }

    public virtual ProceedingDocument Document { get; set; } = null!;
}
