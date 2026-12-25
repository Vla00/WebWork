using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Deduction;

public partial class ImportedPayment
{
    public int ImportId { get; set; }

    public DateTime ImportDate { get; set; }

    public int? PersonId { get; set; }

    public string? FullName { get; set; }

    public string? DocumentNumber { get; set; }

    public string? Claimant { get; set; }

    public decimal? Amount { get; set; }

    public DateOnly? PaymentDate { get; set; }

    public bool IsProcessed { get; set; }
}
