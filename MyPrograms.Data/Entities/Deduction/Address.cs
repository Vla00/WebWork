
namespace MyPrograms.Data.Entities.Deduction;

public partial class Address
{
    public int AddressId { get; set; }

    public int CountryId { get; set; }

    public string? Street { get; set; }

    public string? House { get; set; }

    public string? Building { get; set; }

    public string? Apartment { get; set; }

    public virtual Country Country { get; set; } = null!;

    public virtual ICollection<Person> People { get; set; } = [];
}
