namespace Alone.Web.Models;

public sealed class CaseHeaderViewModel
{
    public int CaseNumber { get; set; }
    public string? PersonName { get; set; }
    public bool IsClosed { get; set; }
    public string? ReturnUrl { get; set; }
    public bool ShowCaseButton { get; set; }
}
