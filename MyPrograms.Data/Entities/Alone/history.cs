using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class history
{
    public int key_history { get; set; }

    public DateTime? dates { get; set; }

    public string? operation { get; set; }

    public string? text_operation { get; set; }

    public int? fk_speziolist { get; set; }

    public int? fk_alone { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }

    public virtual speziolist? fk_speziolistNavigation { get; set; }
}
