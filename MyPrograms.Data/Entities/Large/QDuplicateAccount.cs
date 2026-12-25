using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Keyless]
public partial class QDuplicateAccount
{
    [StringLength(255)]
    public string? Счёт { get; set; }

    public int? Количество { get; set; }
}
