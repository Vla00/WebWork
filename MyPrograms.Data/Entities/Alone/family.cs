using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class family
{
    public int? fk_alone { get; set; }

    public string family1 { get; set; } = null!;

    public string name { get; set; } = null!;

    public string? surname { get; set; }

    public virtual alone? fk_aloneNavigation { get; set; }
}
