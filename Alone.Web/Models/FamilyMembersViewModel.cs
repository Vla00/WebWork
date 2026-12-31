using System.ComponentModel.DataAnnotations;

namespace Alone.Web.Models;

public sealed class FamilyMembersViewModel
{
    public int CaseNumber { get; set; }
    public string PersonName { get; set; } = "";
    public bool IsClosed { get; set; }
    public string? ReturnUrl { get; set; }

    public PartnerViewModel Partner { get; set; } = new();
    public bool HasPartner { get; set; }
    public List<RelativeRowViewModel> Relatives { get; set; } = [];
    public RelativeViewModel RelativeForm { get; set; } = new();
    public List<ChildRowViewModel> Children { get; set; } = [];
    public ChildViewModel ChildForm { get; set; } = new();
    public string? OtherChildrenInfo { get; set; }
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> RelationshipOptions { get; set; } = [];
}

public sealed class PartnerViewModel
{
    public string? Family { get; set; }
    public string? Name { get; set; }
    public string? Surname { get; set; }
    [Required(ErrorMessage = "Выберите пол.")]
    public bool? IsMale { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly? DeathDate { get; set; }
    public string? AdditionalInfo { get; set; }
}

public sealed class RelativeViewModel
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Укажите ФИО родственника.")]
    public string? FullName { get; set; }
    public string? AdditionalInfo { get; set; }
    public int? RelationshipId { get; set; }
}

public sealed class RelativeRowViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? AdditionalInfo { get; set; }
    public string? Relationship { get; set; }
}

public sealed class ChildViewModel
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Укажите ФИО ребёнка.")]
    public string? FullName { get; set; }
    [Range(1, 2100, ErrorMessage = "Укажите корректный год рождения.")]
    public int? BirthYear { get; set; }
    public string? PlaceOfWork { get; set; }
    public string? Address { get; set; }
}

public sealed class ChildRowViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public int? BirthYear { get; set; }
    public string? PlaceOfWork { get; set; }
    public string? Address { get; set; }
}
