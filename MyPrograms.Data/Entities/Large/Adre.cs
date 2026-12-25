using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

public partial class Adre
{
    [Key]
    [Column("key_adres")]
    public int KeyAdres { get; set; }

    [Column("Adres_Index")]
    [StringLength(255)]
    public string? AdresIndex { get; set; }

    [StringLength(255)]
    public string? Ulica { get; set; }

    [Column("fk_Country")]
    public int? FkCountry { get; set; }

    [ForeignKey("FkCountry")]
    [InverseProperty("Adres")]
    public virtual Country? FkCountryNavigation { get; set; }

    [InverseProperty("FkAdresNavigation")]
    public virtual ICollection<Home> Homes { get; set; } = [];
}
