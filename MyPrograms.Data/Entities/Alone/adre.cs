using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class adre
{
    public int key_adres { get; set; }

    public string? street { get; set; }

    public int? house { get; set; }

    public string? housing { get; set; }

    public int? apartment { get; set; }

    public int? fk_alone { get; set; }

    public int? fk_every { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }

    public virtual every_set? fk_everyNavigation { get; set; }
}
