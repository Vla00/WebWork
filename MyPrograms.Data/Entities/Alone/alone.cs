using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class alone
{
    public int key_alone { get; set; }

    public bool pol { get; set; }

    public DateOnly? date_ro { get; set; }

    public DateOnly? date_sm { get; set; }

    public int fk_country { get; set; }

    public string? phone { get; set; }

    public string? placeWork { get; set; }

    public string? dop { get; set; }

    public string? dopKinder { get; set; }

    public DateOnly? date_exit { get; set; }

    public bool? dublicate { get; set; }

    public DateOnly? date_add { get; set; }

    public string? users { get; set; }

    public string? identitys { get; set; }

    public DateOnly? date_pens { get; set; }

    public bool? closes { get; set; }

    public virtual ICollection<adre> adres { get; set; } = new List<adre>();

    public virtual ICollection<alone_time> alone_times { get; set; } = new List<alone_time>();

    public virtual ICollection<category_time> category_times { get; set; } = new List<category_time>();

    public virtual ICollection<disability> disabilities { get; set; } = new List<disability>();

    public virtual ICollection<dublicate_no> dublicate_nofk_alone_oneNavigations { get; set; } = new List<dublicate_no>();

    public virtual ICollection<dublicate_no> dublicate_nofk_alone_twoNavigations { get; set; } = new List<dublicate_no>();

    public virtual ICollection<dublicate> dublicates { get; set; } = new List<dublicate>();

    public virtual country fk_countryNavigation { get; set; } = null!;

    public virtual ICollection<help> helps { get; set; } = new List<help>();

    public virtual ICollection<history> histories { get; set; } = new List<history>();

    public virtual ICollection<jilUsl> jilUsls { get; set; } = new List<jilUsl>();

    public virtual ICollection<kinder> kinders { get; set; } = new List<kinder>();

    public virtual ICollection<nad_obsl> nad_obsls { get; set; } = new List<nad_obsl>();

    public virtual ICollection<protivopojar> protivopojars { get; set; } = new List<protivopojar>();

    public virtual ICollection<relative> relatives { get; set; } = new List<relative>();

    public virtual ICollection<single> singles { get; set; } = new List<single>();

    public virtual ICollection<sojitel> sojitels { get; set; } = new List<sojitel>();

    public virtual ICollection<survey> surveys { get; set; } = new List<survey>();

    public virtual ICollection<zakritie> zakrities { get; set; } = new List<zakritie>();

    public virtual ICollection<zemelnii> zemelniis { get; set; } = new List<zemelnii>();
}
