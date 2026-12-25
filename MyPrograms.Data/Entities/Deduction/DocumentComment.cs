using System;
using System.Collections.Generic;

namespace MyPrograms.Data.Entities.Deduction;

public partial class DocumentComment
{
    public int CommentId { get; set; }

    public int DocumentId { get; set; }

    public DateTime CommentDate { get; set; }

    public string CommentText { get; set; } = null!;

    public virtual Document Document { get; set; } = null!;
}
