using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class dublicate
{
    public int key_dublicate { get; set; }

    public int? fk_alone { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }
}
