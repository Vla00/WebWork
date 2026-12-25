using System.ComponentModel.DataAnnotations;

namespace DomainComputer.Web.Models
{
    public class GroupPolicyItemViewModel
    {
        public string Name { get; set; } = "";
        public Guid Id { get; set; }
        public string DomainName { get; set; } = "";
        public string Owner { get; set; } = "";
        public string Status { get; set; } = "";
        public string Description { get; set; } = "";

        public DateTime? CreationTime { get; set; }
        public DateTime? ModificationTime { get; set; }

        public string ComputerVersion { get; set; } = "0";
        public string UserVersion { get; set; } = "0";
    }

    public class PoliciesPageViewModel
    {
        public string DomainName { get; set; } = "";
        public List<GroupPolicyItemViewModel> Policies { get; set; } = new();

        public string? ErrorMessage { get; set; }
        public DateTime? LastUpdated { get; set; }

        public int TotalCount => Policies.Count;

        public int EnabledCount => Policies.Count(x =>
            x.Status == "AllSettingsEnabled");

        public int DisabledCount => Policies.Count(x =>
            x.Status == "AllSettingsDisabled");

        public int PartiallyEnabledCount => Policies.Count(x =>
            x.Status == "ComputerSettingsDisabled"
            || x.Status == "UserSettingsDisabled");
    }

    public class GroupPolicyCreateViewModel
    {
        [Required(ErrorMessage = "Укажи название политики.")]
        [StringLength(255, ErrorMessage = "Название не должно превышать 255 символов.")]
        [Display(Name = "Название политики")]
        public string Name { get; set; } = "";

        [StringLength(1024, ErrorMessage = "Описание не должно превышать 1024 символа.")]
        [Display(Name = "Описание")]
        public string Description { get; set; } = "";
    }

    public class GroupPolicyEditViewModel
    {
        [Required]
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Укажи название политики.")]
        [StringLength(255, ErrorMessage = "Название не должно превышать 255 символов.")]
        [Display(Name = "Название политики")]
        public string Name { get; set; } = "";

        [StringLength(1024, ErrorMessage = "Описание не должно превышать 1024 символа.")]
        [Display(Name = "Описание")]
        public string Description { get; set; } = "";
    }
}
