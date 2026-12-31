namespace Alone.Web.Models;

public sealed class SurveyListRowViewModel
{
    public int CaseId { get; set; }
    public string? FullName { get; set; }
    public string? Selsovet { get; set; }
    public string? Country { get; set; }
    public string? Address { get; set; }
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
    public DateOnly Date { get; set; }
    public string? HelpType { get; set; }
    public string? AdditionalInfo { get; set; }
}

public sealed class GeneralListFilterViewModel
{
    public DateOnly FromDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly ToDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string? ReturnUrl { get; set; }
}