using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class dublicate_no
{
    public int key_dublicate_no { get; set; }

    public int? fk_alone_one { get; set; }

    public int? fk_alone_two { get; set; }

    public virtual alone? fk_alone_oneNavigation { get; set; }

    public virtual alone? fk_alone_twoNavigation { get; set; }
}
