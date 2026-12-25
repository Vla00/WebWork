using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Deduction;

public partial class Specialist
{
    public int SpecialistId { get; set; }

    public string FullName { get; set; } = null!;

    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
}
