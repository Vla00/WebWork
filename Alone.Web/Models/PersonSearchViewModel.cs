namespace Alone.Web.Models;

public sealed class PersonSearchViewModel
{
    public string? Family { get; set; }
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public DateTime? BirthDate { get; set; }
    public int? CaseNumber { get; set; }
    public bool SearchSubmitted { get; set; }
    public string? Message { get; set; }
    public List<PersonSearchResult> Results { get; set; } = new();
}

public sealed class PersonSearchResult
{
    public int CaseNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly? BirthDate { get; set; }
    public string Country { get; set; } = string.Empty;
}
