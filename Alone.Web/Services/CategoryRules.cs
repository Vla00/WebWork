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

    // Автоматические возрастные категории старой программы применялись
    // при создании нового дела, а не при каждом открытии существующего.
    public static IReadOnlyList<string> GetInitialPensionCategories(
        DateOnly? pensionDate,
        decimal age)
    {
        if (!pensionDate.HasValue)
        {
            return ["Не пенсионер"];
        }

        if (age < 70m)
        {
            return ["Пенсионер", "Пенсионер ...-69 лет"];
        }

        if (age < 80m) return ["Пенсионер", "Пенсионер 70-79 лет"];
        if (age < 90m) return ["Пенсионер", "Пенсионер 80-89 лет"];
        if (age < 100m) return ["Пенсионер", "Пенсионер 90-99 лет"];

        return ["Пенсионер", "Пенсионер 100-... лет"];
    }
}
