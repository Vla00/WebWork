using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class zakritie
{
    public int key_zakritie { get; set; }

    public int? fk_alone { get; set; }

    public int? fk_every_set { get; set; }

    public DateTime? dates { get; set; }

    public DateOnly? date_zak { get; set; }

    public string? dop { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }

    public virtual every_set? fk_every_setNavigation { get; set; }
}
