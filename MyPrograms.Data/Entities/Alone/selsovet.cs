using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class selsovet
{
    public int key_selsovet { get; set; }

    public string selsovet1 { get; set; } = null!;

    public virtual ICollection<country> countries { get; set; } = new List<country>();
}
