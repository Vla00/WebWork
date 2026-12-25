using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class zemelnii
{
    public int key_zemelnii { get; set; }

    public bool? podsobn_hoz { get; set; }

    public bool? zemeln_uch { get; set; }

    public string? place_zem { get; set; }

    public string? prius_uch { get; set; }

    public int fk_alone { get; set; }

    public virtual alone fk_aloneNavigation { get; set; } = null!;
}
