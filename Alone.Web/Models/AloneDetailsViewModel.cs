namespace Alone.Web.Models;

public sealed class AloneDetailsViewModel
{
    public int CaseNumber { get; set; }
    public string? Family { get; set; }
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public bool IsMale { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly? PensionDate { get; set; }

    public string? Selsovet { get; set; }
    public string? Country { get; set; }
    public string? StreetType { get; set; }
    public string? Street { get; set; }
    public int? House { get; set; }
    public string? Housing { get; set; }
    public int? Apartment { get; set; }

    public string? Phone { get; set; }
    public string? PlaceWork { get; set; }
    public string? AdditionalInfo { get; set; }

    public bool IsClosed { get; set; }
    public DateOnly? ClosureDate { get; set; }
    public string? ClosureReason { get; set; }
    public string? ClosureComment { get; set; }

    public string FullName => string.Join(" ",
        new[] { Family, Name, Surname }.Where(x => !string.IsNullOrWhiteSpace(x)));
    public string? FullAddress
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(StreetType) || !string.IsNullOrWhiteSpace(Street))
                parts.Add($"{StreetType} {Street}".Trim());
            if (House.HasValue) parts.Add($"д. {House}");
            if (!string.IsNullOrWhiteSpace(Housing)) parts.Add($"корп. {Housing}");
            if (Apartment.HasValue) parts.Add($"кв. {Apartment}");
            return parts.Count == 0 ? null : string.Join(", ", parts);
        }
    }
}
