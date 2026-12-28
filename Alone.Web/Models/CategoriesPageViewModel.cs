namespace Alone.Web.Models;

public sealed class CategoriesPageViewModel
{
    public int CaseNumber { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly? PensionDate { get; set; }
    public DateOnly? CloseDate { get; set; }
    public decimal? Age { get; set; }
    public string? ReturnUrl { get; set; }
    public string? ViCategory { get; set; }
    public List<string> ViOptions { get; set; } = [];
    public List<CategoryGroupViewModel> Groups { get; set; } = [];
}

public sealed class CategoryGroupViewModel
{
    public string Title { get; set; } = "";
    public List<CategoryOptionViewModel> Items { get; set; } = [];
}

public sealed class CategoryOptionViewModel
{
    public string Name { get; set; } = "";
    public bool IsSelected { get; set; }
    public bool IsReadOnly { get; set; }
    public bool IsDisabilityGroup { get; set; }
}
