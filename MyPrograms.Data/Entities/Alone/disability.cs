using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class disability
{
    public int key_disability { get; set; }

    public int? powered { get; set; }

    public int? fk_ever { get; set; }

    public DateOnly? date_disability { get; set; }

    public DateOnly? date_examination { get; set; }

    public int? fk_alone { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }

    public virtual every_set? fk_everNavigation { get; set; }
}
