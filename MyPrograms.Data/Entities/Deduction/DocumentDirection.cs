using System;
using System.Collections.Generic;
using System.Text;

namespace MyPrograms.Data.Entities.Deduction
{
    public partial class DocumentDirection
    {
        public byte DirectionId { get; set; }

        public string Name { get; set; } = null!;

        public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
    }
}
