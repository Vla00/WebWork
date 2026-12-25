using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Table("Family")]
public partial class Family
{
    [Key]
    [Column("Key_family")]
    public int KeyFamily { get; set; }

    [Column("Family_mather")]
    [StringLength(255)]
    public string? FamilyMather { get; set; }

    [Column("Name_mather")]
    [StringLength(255)]
    public string? NameMather { get; set; }

    [Column("Surname_mather")]
    [StringLength(255)]
    public string? SurnameMather { get; set; }

    [InverseProperty("FkFamilyNavigation")]
    public virtual ICollection<Home> Homes { get; set; } = [];
}
