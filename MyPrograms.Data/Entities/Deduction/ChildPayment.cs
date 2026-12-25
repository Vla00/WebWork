
namespace MyPrograms.Data.Entities.Deduction;

public partial class ChildPayment
{
    public int PaymentId { get; set; }

    public int DocumentId { get; set; }

    public string PaymentOrderNumber { get; set; } = null!;

    public DateOnly TransferDate { get; set; }

    public decimal Amount { get; set; }

    public virtual ChildDocument Document { get; set; } = null!;
}
