using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Keyless]
public partial class Поиск
{
    [Column("Key_family")]
    public int KeyFamily { get; set; }

    [Column("ФИО")]
    [StringLength(767)]
    public string? Фио { get; set; }
}
