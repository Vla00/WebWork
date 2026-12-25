using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class survey
{
    public int key_survey { get; set; }

    public DateOnly date_obsl { get; set; }

    public int fk_speziolist { get; set; }

    public string result { get; set; } = null!;

    public int fk_alone { get; set; }

    public virtual alone fk_aloneNavigation { get; set; } = null!;

    public virtual speziolist fk_speziolistNavigation { get; set; } = null!;
}
