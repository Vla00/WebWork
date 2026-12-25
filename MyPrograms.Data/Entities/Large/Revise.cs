using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Table("Revise")]
public partial class Revise
{
    [Key]
    [Column("key_revise")]
    public int KeyRevise { get; set; }

    [Column("fk_viplata")]
    public int? FkViplata { get; set; }

    [Column("revise_date")]
    [Precision(0)]
    public DateTime? ReviseDate { get; set; }
}
