using Deduction.Web.Services;

namespace Deduction.Web.Models
{
    public class PaymentOrderImportViewModel
    {
        public DateOnly? TransferDate { get; set; }
        public string? UploadToken { get; set; }
        public List<ParsedPaymentOrder> Orders { get; set; } = [];

        public int TotalCount => Orders.Count;
        public int ParsedCount => Orders.Count(x => x.Amount.HasValue);
        public int ErrorsCount => Orders.Count(x => !x.Amount.HasValue);

        public string? SaveMessage { get; set; }

        public int SavedCount { get; set; }

        public int DuplicateCount { get; set; }

        public int RejectedCount { get; set; }
    }
}
