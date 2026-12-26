using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Alone.Web.Models;

public sealed class AloneDetailsViewModel
{
    public int CaseNumber { get; set; }

    [Required(ErrorMessage = "Не заполнена фамилия.")]
    [StringLength(100)]
    public string? Family { get; set; }

    [Required(ErrorMessage = "Не заполнено имя.")]
    [StringLength(100)]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Не заполнено отчество.")]
    [StringLength(100)]
    public string? Surname { get; set; }

    [Required(ErrorMessage = "Не указан пол.")]
    public bool? IsMale { get; set; }

    [Required(ErrorMessage = "Не указана дата рождения.")]
    [DataType(DataType.Date)]
    public DateOnly? BirthDate { get; set; }

    public DateOnly? PensionDate { get; set; }

    [Required(ErrorMessage = "Не выбран сельский совет.")]
    public int? SelsovetId { get; set; }

    [Required(ErrorMessage = "Не выбран населённый пункт.")]
    public int? CountryId { get; set; }
    public int? StreetTypeId { get; set; }

    [Required(ErrorMessage = "Не указана улица.")]
    [StringLength(100)]
    public string? Street { get; set; }

    public int? House { get; set; }

    [StringLength(3)]
    public string? Housing { get; set; }

    public int? Apartment { get; set; }

    [StringLength(15)]
    public string? Phone { get; set; }

    [StringLength(100)]
    public string? PlaceWork { get; set; }

    public string? AdditionalInfo { get; set; }

    public bool IsClosed { get; set; }
    public DateOnly? ClosureDate { get; set; }
    public string? ClosureReason { get; set; }
    public string? ClosureComment { get; set; }

    public bool IsEditing { get; set; }

    public List<SelectListItem> SelsovetOptions { get; set; } = [];
    public List<SelectListItem> CountryOptions { get; set; } = [];
    public List<SelectListItem> StreetTypeOptions { get; set; } = [];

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

    // Текстовые значения нужны только для отображения в режиме просмотра.
    public string? Selsovet { get; set; }
    public string? Country { get; set; }
    public string? StreetType { get; set; }
}
