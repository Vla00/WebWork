

namespace MyPrograms.Data.Entities.Deduction;

public partial class DocumentType
{
    public byte DocumentTypeId { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
}
