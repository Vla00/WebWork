using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class every_set
{
    public int key_every { get; set; }

    public string? name { get; set; }

    public string? tabl { get; set; }

    public virtual ICollection<adre> adres { get; set; } = new List<adre>();

    public virtual ICollection<alone_time> alone_times { get; set; } = new List<alone_time>();

    public virtual ICollection<disability> disabilities { get; set; } = new List<disability>();

    public virtual ICollection<relative> relatives { get; set; } = new List<relative>();

    public virtual ICollection<speziolist> speziolists { get; set; } = new List<speziolist>();

    public virtual ICollection<zakritie> zakrities { get; set; } = new List<zakritie>();
}
