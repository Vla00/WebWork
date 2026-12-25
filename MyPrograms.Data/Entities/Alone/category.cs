using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class category
{
    public string category1 { get; set; } = null!;

    public int fk_alone { get; set; }

    public int? fk_user { get; set; }

    public virtual alone fk_aloneNavigation { get; set; } = null!;

    public virtual speziolist? fk_userNavigation { get; set; }
}
