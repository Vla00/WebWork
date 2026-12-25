using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Table("Country")]
public partial class Country
{
    [Key]
    [Column("key_Country")]
    public int KeyCountry { get; set; }

    [Column("Name_country")]
    [StringLength(255)]
    public string? NameCountry { get; set; }

    [StringLength(255)]
    public string? Index { get; set; }

    [InverseProperty("FkCountryNavigation")]
    public virtual ICollection<Adre> Adres { get; set; } = [];
}
