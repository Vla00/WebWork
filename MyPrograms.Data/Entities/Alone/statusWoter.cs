using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class statusWoter
{
    public int key_statusWoter { get; set; }

    public string statusWoter1 { get; set; } = null!;

    public virtual ICollection<jilUsl> jilUsls { get; set; } = new List<jilUsl>();
}
