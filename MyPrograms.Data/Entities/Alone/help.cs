using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class help
{
    public int key_help { get; set; }

    public int fk_typeHelp { get; set; }

    public DateOnly dateHelp { get; set; }

    public string? dop { get; set; }

    public int fk_alone { get; set; }

    public virtual alone fk_aloneNavigation { get; set; } = null!;

    public virtual typeHelp fk_typeHelpNavigation { get; set; } = null!;
}
