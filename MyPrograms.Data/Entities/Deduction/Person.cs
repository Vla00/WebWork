using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Deduction;

public partial class Person
{
    public int PersonId { get; set; }

    public string LastName { get; set; } = null!;

    public string FirstName { get; set; } = null!;

    public string? MiddleName { get; set; }

    public DateOnly DateBirth { get; set; }

    public string? LIK { get; set; }

    public DateOnly? DatePension { get; set; }

    public DateOnly? DateDeath { get; set; }

    public int? AddressId { get; set; }

    public virtual Address? Address { get; set; }

    public virtual ICollection<Document> Documents { get; set; } = [];

    public virtual ICollection<Document> RecipientDocuments { get; set; } = [];

    public virtual ICollection<DocumentConditionHistory> RecipientConditionHistories { get; set; } = [];
}
