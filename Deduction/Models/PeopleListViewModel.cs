namespace Deduction.Web.Models
{
    public class PeopleListViewModel
    {
        public string? Search { get; set; }
        public string? Settlement { get; set; }
        public string? Status { get; set; }
        public string Sort { get; set; } = "name";

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;

        public int TotalCount { get; set; }
        public int TotalPages =>
            (int)Math.Ceiling(TotalCount / (double)PageSize);

        public List<PeopleListItemViewModel> People { get; set; } = new();

        public List<string> Settlements { get; set; } = new();
    }

    public class PeopleListItemViewModel
    {
        public int PersonId { get; set; }

        public string LastName { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string? MiddleName { get; set; }

        public DateOnly DateBirth { get; set; }
        public string? LIK { get; set; }

        public DateOnly? DatePension { get; set; }
        public DateOnly? DateDeath { get; set; }

        public string? Settlement { get; set; }
        public string? Street { get; set; }
        public string? House { get; set; }
        public string? Apartment { get; set; }
    }
}
