using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class spec_soc
{
    public int key_spec_soc { get; set; }

    public int? fk_speciolist { get; set; }

    public int? fk_socRabotnik { get; set; }

    public virtual speziolist? fk_socRabotnikNavigation { get; set; }

    public virtual speziolist? fk_speciolistNavigation { get; set; }
}
