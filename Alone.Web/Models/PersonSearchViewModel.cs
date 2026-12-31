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

    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public int TotalCount { get; set; }
    public List<SurveyListRowViewModel> SurveyResults { get; set; } = new();
    public List<HelpListRowViewModel> HelpResults { get; set; } = new();
    public List<PreparedSelectionRowViewModel> PreparedSelectionResults { get; set; } = new();
    public string? PreparedFilterCouncil { get; set; }
    public string? PreparedFilterCountry { get; set; }
    public List<string> PreparedCouncilOptions { get; set; } = new();
    public List<string> PreparedCountryOptions { get; set; } = new();

    public int? SortColumn { get; set; }
    public string SortDirection { get; set; } = "desc";
    public List<string> FilterCouncil { get; set; } = new();
    public List<string> FilterCountry { get; set; } = new();
    public List<string> FilterSpecialist { get; set; } = new();
    public List<string> FilterResult { get; set; } = new();
    public List<string> FilterHelpType { get; set; } = new();
    public List<string> CouncilOptions { get; set; } = new();
    public List<string> CountryOptions { get; set; } = new();
    public List<string> SpecialistOptions { get; set; } = new();
    public List<string> ResultOptions { get; set; } = new();
    public List<string> HelpTypeOptions { get; set; } = new();
}

public sealed class PersonSearchResult
{
    public int CaseNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly? BirthDate { get; set; }
    public string Selsovet { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? Address { get; set; }
    public int? ApiDate { get; set; }
    public int? SzuDate { get; set; }
    public DateOnly? ClosureDate { get; set; }
}

public sealed class SurveyListRowViewModel
{
    public int CaseId { get; set; }
    public string? FullName { get; set; }
    public string? Selsovet { get; set; }
    public string? Country { get; set; }
    public string? Address { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly? ClosureDate { get; set; }
    public bool IsClosed { get; set; }
    public string? Specialist { get; set; }
    public DateOnly Date { get; set; }
    public string? Result { get; set; }
}

public sealed class HelpListRowViewModel
{
    public int CaseId { get; set; }
    public string? FullName { get; set; }
    public string? Selsovet { get; set; }
    public string? Country { get; set; }
    public string? Address { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly? ClosureDate { get; set; }
    public bool IsClosed { get; set; }
    public DateOnly Date { get; set; }
    public string? HelpType { get; set; }
    public string? AdditionalInfo { get; set; }
}


public sealed class PreparedSelectionRowViewModel
{
    public int? CaseId { get; set; }
    public string? FullName { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Selsovet { get; set; }
    public string? Country { get; set; }
    public string? Address { get; set; }
    public DateOnly? PensionDate { get; set; }
}
