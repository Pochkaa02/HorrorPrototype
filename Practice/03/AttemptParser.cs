using System.Globalization;
using System.Text.RegularExpressions;

public interface IAttemptParser
{
    CleaningAttempt Parse(string line);
}

public sealed class AttemptParser : IAttemptParser
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
    private const string Pattern =
        @"\A *([^ \r\n]+) +""([^""\r\n]*)"" +" +
        @"([^ \r\n]+) +([^ \r\n]+) +([^ \r\n]+) +([^ \r\n]+) *\z";

    public CleaningAttempt Parse(string line)
    {
        Match match = Regex.Match(line, Pattern, RegexOptions.NonBacktracking);
        if (!match.Success)
            throw new InputError("Строка", "нужно шесть полей и имя в кавычках");
        GroupCollection g = match.Groups;
        return new CleaningAttempt(Kind(g[1].Value), Id(g[2].Value),
            Number(g[3].Value), Seconds(g[4].Value),
            Date(g[5].Value), Time(g[6].Value));
    }

    private static TargetKind Kind(string value) => value switch
    {
        "Dust" => TargetKind.Dust,
        "Debris" => TargetKind.Debris,
        "Rubbish" => TargetKind.Rubbish,
        _ => throw new InputError("Тип", "ожидается Rubbish, Dust или Debris")
    };

    private static string Id(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InputError("Имя", "укажите непустое название цели");
        return value;
    }

    private static int Number(string value)
    {
        if (!Regex.IsMatch(value, @"\A[0-9]+\z") ||
            !int.TryParse(value, NumberStyles.None, Culture, out int n) || n < 1)
            throw new InputError("Номер", "нужно целое от 1 до 2147483647");
        return n;
    }

    private static float Seconds(string value)
    {
        if (!Regex.IsMatch(value, @"\A[0-9]+([.,][0-9]+)?\z") ||
            !float.TryParse(value.Replace(',', '.'), Culture, out float seconds) ||
            !float.IsFinite(seconds))
            throw new InputError("Длительность", "нужно конечное число от нуля");
        return seconds;
    }

    private static DateOnly Date(string value)
    {
        if (!DateOnly.TryParseExact(value, "yyyy.MM.dd", Culture,
            DateTimeStyles.None, out var date))
            throw new InputError("Дата", "нужна существующая дата гггг.мм.дд");
        return date;
    }

    private static TimeOnly Time(string value)
    {
        if (!Regex.IsMatch(value, @"\A([01][0-9]|2[0-3]):[0-5][0-9]\z"))
            throw new InputError("Время", "нужно значение от 00:00 до 23:59");
        return TimeOnly.ParseExact(value, "HH:mm", Culture);
    }
}
