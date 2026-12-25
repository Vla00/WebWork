using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class single
{
    public int key_single { get; set; }

    public int? fk_alone { get; set; }

    public int? nad_obsl { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }

    public virtual operation? nad_obslNavigation { get; set; }
}
