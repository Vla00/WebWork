using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class piple_GISSZ
{
    public int key_piple { get; set; }

    public string? ident { get; set; }

    public string? fio { get; set; }

    public DateOnly? date_ro { get; set; }

    public int? fk_country { get; set; }

    public string? street { get; set; }

    public int? house { get; set; }

    public int? housing { get; set; }

    public string? apartament { get; set; }

    public string? typeAdr { get; set; }

    public string? family { get; set; }

    public string? name { get; set; }

    public string? surname { get; set; }

    public DateOnly? date_add { get; set; }

    public DateOnly? date_pens { get; set; }

    public bool? pol { get; set; }

    public virtual country? fk_countryNavigation { get; set; }
}
