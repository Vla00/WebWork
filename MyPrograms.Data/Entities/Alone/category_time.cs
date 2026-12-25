using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class category_time
{
    public int key_category_time { get; set; }

    public string? category { get; set; }

    public DateOnly? date_start { get; set; }

    public DateOnly? date_stop { get; set; }

    public int? fk_alone { get; set; }

    public int? users { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }

    public virtual speziolist? usersNavigation { get; set; }
}
