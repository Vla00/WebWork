using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class kinder
{
    public int key_kinder { get; set; }

    public string fio { get; set; } = null!;

    public int fk_alone { get; set; }

    public DateOnly? date_ro { get; set; }

    public string? placeWork { get; set; }

    public string? adres { get; set; }

    public int? date_r { get; set; }

    public virtual alone fk_aloneNavigation { get; set; } = null!;
}
