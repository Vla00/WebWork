using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Deduction;

public partial class Status
{
    public int StatusId { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<DocumentStatusHistory> DocumentStatusHistories { get; set; } = new List<DocumentStatusHistory>();

    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
}
