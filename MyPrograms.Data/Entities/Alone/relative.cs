using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class relative
{
    public int key_relative { get; set; }

    public string? fio { get; set; }

    public string? dop { get; set; }

    public int? fk_family { get; set; }

    public int? relationships { get; set; }

    public virtual alone? fk_familyNavigation { get; set; }

    public virtual every_set? relationshipsNavigation { get; set; }
}
