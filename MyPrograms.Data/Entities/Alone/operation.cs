using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class operation
{
    public int key_operation { get; set; }

    public string? operation1 { get; set; }

    public virtual ICollection<nad_obsl> nad_obsls { get; set; } = new List<nad_obsl>();

    public virtual ICollection<single> singles { get; set; } = new List<single>();
}
