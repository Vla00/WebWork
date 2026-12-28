namespace Alone.Web.Services;

public static class CategoryRules
{
    // Сохраняет расчёт старой AgeCalculation: фактические дни / 365.2425,
    // округление до одного знака после запятой.
    public static decimal CalculateAge(DateOnly birthDate, DateTime? now = null)
    {
        var current = now ?? DateTime.Now;
        var birthDateTime = birthDate.ToDateTime(TimeOnly.MinValue);
        var days = (current - birthDateTime).TotalDays;

        return Math.Round(
            (decimal)(days / 365.2425d),
            1,
            MidpointRounding.AwayFromZero);
    }

    // В старой форме возрастная категория назначалась независимо от наличия даты пенсии.
    public static IReadOnlyList<string> GetInitialPensionCategories(
        DateOnly? pensionDate,
        decimal age)
    {
        var result = new List<string>
        {
            pensionDate.HasValue ? "Пенсионер" : "Не пенсионер"
        };

        if (age < 70m)
        {
            if (pensionDate.HasValue)
                result.Add("Пенсионер ...-69 лет");

            return result;
        }

        if (age < 80m) result.Add("Пенсионер 70-79 лет");
        else if (age < 90m) result.Add("Пенсионер 80-89 лет");
        else if (age < 100m) result.Add("Пенсионер 90-99 лет");
        else result.Add("Пенсионер 100-... лет");

        return result;
    }
}
