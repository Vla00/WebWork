using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Alone.Web.Models;

public sealed class SurveyPageViewModel
{
    public int CaseNumber { get; set; }
    public string PersonName { get; set; } = "";
    public bool IsClosed { get; set; }
    public string? ReturnUrl { get; set; }
    public int? SurveyId { get; set; }

    [Required(ErrorMessage = "Выберите специалиста.")]
    public int? SpecialistId { get; set; }
    public string? SpecialistSearch { get; set; }

    [Required(ErrorMessage = "Укажите дату обследования.")]
    [DataType(DataType.Date)]
    public DateOnly? SurveyDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Укажите результат обследования.")]
    public string? Result { get; set; }

    public List<SelectListItem> SpecialistOptions { get; set; } = [];
    public List<SurveyRecordViewModel> Records { get; set; } = [];
}

public sealed class SurveyRecordViewModel
{
    public int Id { get; set; }
    public string SpecialistName { get; set; } = "";
    public DateOnly Date { get; set; }
    public string Result { get; set; } = "";
}
