
namespace MyPrograms.Data.Entities.Deduction;

public partial class Selsovet
{
    public int key_selsovet { get; set; }

    public string selsovet { get; set; } = null!;

    public virtual ICollection<Country> Countries { get; set; } = new List<Country>();
}
