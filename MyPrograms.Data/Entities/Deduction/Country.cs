
namespace MyPrograms.Data.Entities.Deduction;

public partial class Country
{
    public int key_country { get; set; }

    public string country { get; set; } = null!;

    public int fk_selsovet { get; set; }

    public string? zam { get; set; }

    public virtual ICollection<Address> Addresses { get; set; } = [];

    public virtual Selsovet fk_selsovetNavigation { get; set; } = null!;
}
