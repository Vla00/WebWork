using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class typeHelp
{
    public int key_typeHelp { get; set; }

    public string typeHelp1 { get; set; } = null!;

    public virtual ICollection<help> helps { get; set; } = new List<help>();
}
