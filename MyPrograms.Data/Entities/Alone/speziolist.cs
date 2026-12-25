using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class speziolist
{
    public int key_speziolist { get; set; }

    public string fio { get; set; } = null!;

    public int typ { get; set; }

    public bool del { get; set; }

    public string? family { get; set; }

    public string? name { get; set; }

    public string? surname { get; set; }

    public string? logins { get; set; }

    public string? passwords { get; set; }

    public DateTime? date_register { get; set; }

    public DateTime? date_last { get; set; }

    public int? fk_role { get; set; }

    public virtual ICollection<category_time> category_times { get; set; } = new List<category_time>();

    public virtual every_set? fk_roleNavigation { get; set; }

    public virtual ICollection<history> histories { get; set; } = new List<history>();

    public virtual ICollection<nad_obsl> nad_obsls { get; set; } = new List<nad_obsl>();

    public virtual ICollection<survey> surveys { get; set; } = new List<survey>();
}
