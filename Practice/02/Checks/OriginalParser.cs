using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MotherHouse.Practice02;

// Листинги 1 и 2 из работы № 1. Обёртка нужна для запуска двух версий в одной программе.
internal static class OriginalParser
{
    private const string Pattern =
        @"^ *(Rubbish|Dust|Debris) +""([^""]+)"" +" +
        @"([0-9]+) +([0-9]+(?:[.,][0-9]+)?) +" +
        @"([0-9]{4}\.[0-9]{2}\.[0-9]{2}) +" +
        @"((?:[01][0-9]|2[0-3]):[0-5][0-9]) *$";

    public static CleaningAttempt Parse(string line)
    {
        var match = Regex.Match(line, Pattern);
        if (!match.Success)
            throw new FormatException("Неверный формат записи.");

        var g = match.Groups;
        var culture = CultureInfo.InvariantCulture;
        var kind = Enum.Parse<TargetKind>(g[1].Value);
        string id = g[2].Value;
        int number = int.Parse(g[3].Value, culture);
        float seconds = float.Parse(
            g[4].Value.Replace(',', '.'), culture);
        var date = DateOnly.ParseExact(
            g[5].Value, "yyyy.MM.dd", culture);
        var time = TimeOnly.ParseExact(
            g[6].Value, "HH:mm", culture);

        if (string.IsNullOrWhiteSpace(id) || number < 1 ||
            !float.IsFinite(seconds))
            throw new FormatException("Недопустимое свойство.");

        return new CleaningAttempt(
            kind, id, number, seconds, date, time);
    }
}
