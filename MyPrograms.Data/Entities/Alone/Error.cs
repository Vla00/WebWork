using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Alone;

public partial class Error
{
    public int key_errors { get; set; }

    public string? error { get; set; }

    public DateOnly? date_error { get; set; }

    public string? functions { get; set; }
}
