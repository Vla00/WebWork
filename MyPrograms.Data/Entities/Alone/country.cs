using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class country
{
    public int key_country { get; set; }

    public string country1 { get; set; } = null!;

    public int fk_selsovet { get; set; }

    public string? zam { get; set; }

    public virtual ICollection<alone> alones { get; set; } = new List<alone>();

    public virtual selsovet fk_selsovetNavigation { get; set; } = null!;

    public virtual ICollection<piple_GISSZ> piple_GISSZs { get; set; } = new List<piple_GISSZ>();
}
