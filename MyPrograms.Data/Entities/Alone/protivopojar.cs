using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class protivopojar
{
    public int key_protivopojar { get; set; }

    public bool API { get; set; }

    public int? ApiDate { get; set; }

    public bool SZU { get; set; }

    public int? SzuDate { get; set; }

    public int fk_alone { get; set; }

    public virtual alone fk_aloneNavigation { get; set; } = null!;
}
