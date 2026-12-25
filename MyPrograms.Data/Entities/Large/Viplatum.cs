using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

public partial class Viplatum
{
    [Key]
    [Column("key_viplata")]
    public int KeyViplata { get; set; }

    [Column("date_viplata")]
    [Precision(0)]
    public DateTime? DateViplata { get; set; }

    [Column("summ", TypeName = "decimal(18, 2)")]
    public decimal? Summ { get; set; }

    [Column("fk_Home")]
    public int? FkHome { get; set; }

    [Column("chet")]
    [StringLength(255)]
    public string? Chet { get; set; }

    [Column("way_viplata")]
    [StringLength(255)]
    public string? WayViplata { get; set; }

    [Column("process_viplata")]
    public bool? ProcessViplata { get; set; }

    [Column("number_vedomost")]
    [StringLength(255)]
    public string? NumberVedomost { get; set; }

    [Column("date_vedomost")]
    [Precision(0)]
    public DateTime? DateVedomost { get; set; }

    [Column("SSMA_TimeStamp")]
    public byte[] SsmaTimeStamp { get; set; } = null!;

    [ForeignKey("FkHome")]
    [InverseProperty("Viplata")]
    public virtual Home? FkHomeNavigation { get; set; }
}
