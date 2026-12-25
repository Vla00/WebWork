using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class alone_time
{
    public int key_alone_time { get; set; }

    public DateOnly? date_start { get; set; }

    public DateOnly? date_stop { get; set; }

    public int? fk_every_set_operation { get; set; }

    public int? fk_alone { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }

    public virtual every_set? fk_every_set_operationNavigation { get; set; }
}
