namespace Deduction.Web.Models
{
    public class PeopleImportViewModel
    {
        public string? ImportToken { get; set; }
        public string FileName { get; set; } = "";

        public List<PeopleImportRowViewModel> Rows { get; set; } = new();

        public int TotalRows => Rows.Count;
        public int NewCount => Rows.Count(x => x.Status == "Новый");
        public int ExistingCount => Rows.Count(x => x.Status == "Уже существует");
        public int ErrorCount => Rows.Count(x => x.Status == "Ошибка");
    }

    public class PeopleImportRowViewModel
    {
        public int RowNumber { get; set; }

        public string LastName { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string? MiddleName { get; set; }

        public DateOnly? DateBirth { get; set; }
        public string? LIK { get; set; }
        public DateOnly? DatePension { get; set; }

        public string OriginalAddress { get; set; } = "";
        public string? AddressInfo { get; set; }

        public string Status { get; set; } = "";
        public string? Message { get; set; }


        public int? CountryId { get; set; }

        public string? ParsedStreet { get; set; }
        public string? ParsedHouse { get; set; }
        public string? ParsedBuilding { get; set; }
        public string? ParsedApartment { get; set; }
    }
}
