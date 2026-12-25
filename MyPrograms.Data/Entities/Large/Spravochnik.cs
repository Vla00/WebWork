using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Table("Spravochnik")]
public partial class Spravochnik
{
    [Key]
    public int Код { get; set; }

    [StringLength(255)]
    public string? Nach { get; set; }

    [StringLength(255)]
    public string? Buch { get; set; }
}
