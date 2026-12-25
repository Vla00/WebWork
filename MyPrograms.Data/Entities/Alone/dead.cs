using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class dead
{
    public int key_dead { get; set; }

    public string fio { get; set; } = null!;

    public DateOnly date_ro { get; set; }

    public string? adres { get; set; }

    public DateOnly? date_sm { get; set; }

    public string? dop { get; set; }

    public string? operation { get; set; }

    public string? dopCat { get; set; }
}
