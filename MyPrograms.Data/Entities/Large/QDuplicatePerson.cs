using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MyPrograms.Data.Entities.Large;

[Keyless]
public partial class QDuplicatePerson
{
    [StringLength(1535)]
    public string? PersonKey { get; set; }

    public int? Количество { get; set; }
}
