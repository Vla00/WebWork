using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Alone.Web.Models;

public sealed class HousingViewModel
{
    public int CaseNumber { get; set; }
    public string? PersonName { get; set; }
    public bool IsEditing { get; set; }
    public bool IsClosed { get; set; }

    [Range(0, 100, ErrorMessage = "Количество комнат должно быть от 0 до 100.")]
    public int? CountRoom { get; set; } = 0;

    [StringLength(15)]
    public string? Place { get; set; }

    public int? WaterId { get; set; }
    public int? StoveId { get; set; }
    public int? SewerageId { get; set; }
    public int? HeatingId { get; set; }

    public List<SelectListItem> WaterOptions { get; set; } = [];
    public List<SelectListItem> StoveOptions { get; set; } = [];
    public List<SelectListItem> SewerageOptions { get; set; } = [];
    public List<SelectListItem> HeatingOptions { get; set; } = [];

    public bool HasSubsidiaryFarm { get; set; }
    public bool HasLandPlot { get; set; }

    [StringLength(10)]
    public string? LandLocation { get; set; }

    [StringLength(20)]
    public string? LandUse { get; set; }

    public bool ApiStatus { get; set; }
    [Range(2000, 2100, ErrorMessage = "Год АПИ должен быть от 2000 до 2100.")]
    public int? ApiDate { get; set; }

    public bool SzuStatus { get; set; }
    [Range(2000, 2100, ErrorMessage = "Год СЗУ должен быть от 2000 до 2100.")]
    public int? SzuDate { get; set; }
}
