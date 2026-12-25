using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class statusPlitum
{
    public int key_statusPlita { get; set; }

    public string statusPlita { get; set; } = null!;

    public virtual ICollection<jilUsl> jilUsls { get; set; } = new List<jilUsl>();
}
