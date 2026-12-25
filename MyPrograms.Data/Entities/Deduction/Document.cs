namespace MyPrograms.Data.Entities.Deduction;

public partial class Document
{
    public int DocumentId { get; set; }

    public int PersonId { get; set; }

    public byte DocumentTypeId { get; set; }

    public string? ExecutiveDocumentNumber { get; set; }

    public DateOnly? ExecutiveDocumentDate { get; set; }

    public string? CoverLetterNumber { get; set; }

    public DateOnly? CoverLetterDate { get; set; }

    public int? ClaimantId { get; set; }

    public int? SpecialistId { get; set; }

    public int StatusId { get; set; }

    public DateOnly? RegistrationDate { get; set; }

    public DateOnly? CloseDate { get; set; }

    public string? Notes { get; set; }

    public virtual ChildDocument? ChildDocument { get; set; }

    public virtual Claimant? Claimant { get; set; }

    public virtual ICollection<DocumentComment> DocumentComments { get; set; } = [];

    public virtual ICollection<DocumentStatusHistory> DocumentStatusHistories { get; set; } = [];

    public virtual DocumentType DocumentType { get; set; } = null!;

    public virtual Person Person { get; set; } = null!;

    public virtual ProceedingDocument? ProceedingDocument { get; set; }

    public virtual Specialist? Specialist { get; set; }

    public virtual Status Status { get; set; } = null!;

    public byte? DirectionId { get; set; }

    public virtual DocumentDirection? Direction { get; set; }

    public virtual ICollection<DocumentConditionHistory> ConditionHistories { get; set; } = [];

    public int? RecipientPersonId { get; set; }

    public virtual Person? RecipientPerson { get; set; }

    public DateOnly? ObligationStartDate { get; set; }

    public DateOnly? ObligationEndDate { get; set; }
}
