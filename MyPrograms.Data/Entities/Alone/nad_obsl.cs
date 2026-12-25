using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class nad_obsl
{
    public int key_nadObsl { get; set; }

    public DateOnly? date_operation { get; set; }

    public int? fk_operation { get; set; }

    public int? fk_alone { get; set; }

    public int? fk_soc_rab { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }

    public virtual operation? fk_operationNavigation { get; set; }

    public virtual speziolist? fk_soc_rabNavigation { get; set; }
}
