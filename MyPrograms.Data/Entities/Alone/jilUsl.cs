using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class jilUsl
{
    public int key_jilUsl { get; set; }

    public int? countRoom { get; set; }

    public string? place { get; set; }

    public int? fk_woter { get; set; }

    public int? fk_plita { get; set; }

    public int? fk_kanal { get; set; }

    public int? fk_otopl { get; set; }

    public int fk_alone { get; set; }

    public virtual alone fk_aloneNavigation { get; set; } = null!;

    public virtual statusKanal? fk_kanalNavigation { get; set; }

    public virtual statusOtopl? fk_otoplNavigation { get; set; }

    public virtual statusPlitum? fk_plitaNavigation { get; set; }

    public virtual statusWoter? fk_woterNavigation { get; set; }
}
