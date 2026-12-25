using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Keyless]
public partial class QReviseMax
{
    [Column("fk_viplata")]
    public int? FkViplata { get; set; }

    [Precision(0)]
    public DateTime? MaxReviseDate { get; set; }
}
