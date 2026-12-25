using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Table("Home")]
public partial class Home
{
    [Key]
    [Column("key_Home")]
    public int KeyHome { get; set; }

    [Column("fk_Family")]
    public int? FkFamily { get; set; }

    [Column("fk_Adres")]
    public int? FkAdres { get; set; }

    [Column("date_add")]
    [Precision(0)]
    public DateTime? DateAdd { get; set; }

    [Column("summ", TypeName = "money")]
    public decimal? Summ { get; set; }

    [Column("count_kinder")]
    public int? CountKinder { get; set; }

    [ForeignKey("FkAdres")]
    [InverseProperty("Homes")]
    public virtual Adre? FkAdresNavigation { get; set; }

    [ForeignKey("FkFamily")]
    [InverseProperty("Homes")]
    public virtual Family? FkFamilyNavigation { get; set; }

    [InverseProperty("FkHomeNavigation")]
    public virtual ICollection<Viplatum> Viplata { get; set; } = [];
}
