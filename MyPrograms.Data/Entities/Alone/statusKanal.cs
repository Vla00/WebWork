using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class statusKanal
{
    public int key_statusKanal { get; set; }

    public string statusKanal1 { get; set; } = null!;

    public virtual ICollection<jilUsl> jilUsls { get; set; } = new List<jilUsl>();
}
