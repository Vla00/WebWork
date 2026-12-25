using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class statusOtopl
{
    public int key_statusOtopl { get; set; }

    public string statusOtopl1 { get; set; } = null!;

    public virtual ICollection<jilUsl> jilUsls { get; set; } = new List<jilUsl>();
}
