using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class sojitel
{
    public int key_sojitel { get; set; }

    public bool pol { get; set; }

    public DateOnly? date_ro { get; set; }

    public DateOnly? date_sm { get; set; }

    public string? dop { get; set; }

    public int fk_alone { get; set; }

    public string? family { get; set; }

    public string? name { get; set; }

    public string? surname { get; set; }

    public virtual alone fk_aloneNavigation { get; set; } = null!;
}
