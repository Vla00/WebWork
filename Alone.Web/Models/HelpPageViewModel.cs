using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Alone.Web.Models;

public sealed class HelpPageViewModel
{
    public int CaseNumber { get; set; }
    public string PersonName { get; set; } = "";
    public bool IsClosed { get; set; }
    public string? ReturnUrl { get; set; }
    public int? HelpId { get; set; }

    [Required(ErrorMessage = "Выберите тип помощи.")]
    public int? TypeHelpId { get; set; }

    [Required(ErrorMessage = "Укажите дату.")]
    [DataType(DataType.Date)]
    public DateOnly? HelpDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string? AdditionalInfo { get; set; }

    public List<SelectListItem> TypeOptions { get; set; } = [];
    public List<HelpRecordViewModel> Records { get; set; } = [];
}

public sealed class HelpRecordViewModel
{
    public int Id { get; set; }
    public string Type { get; set; } = "";
    public DateOnly Date { get; set; }
    public string? AdditionalInfo { get; set; }
}
