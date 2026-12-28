using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MotherHouse.Practice02;

public enum TargetKind
{
    Rubbish,
    Dust,
    Debris
}

public sealed record CleaningAttempt(
    TargetKind Kind, string Id, int Number, float Seconds, DateOnly Date, TimeOnly Time)
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private const string Pattern =
        @"^ *(Rubbish|Dust|Debris) +""([^""]+)"" +" +
        @"([0-9]+) +([0-9]+(?:[.,][0-9]+)?) +" +
        @"([0-9]{4}\.[0-9]{2}\.[0-9]{2}) +" +
        @"((?:[01][0-9]|2[0-3]):[0-5][0-9]) *$";

    // Нормы для трёх видов уборки из HouseCleaningTarget.WorkSeconds.
    public float Required => Kind switch
    {
        TargetKind.Rubbish => 0.45f,
        TargetKind.Dust => 2.1f,
        TargetKind.Debris => 1.65f,
        _ => throw new ArgumentOutOfRangeException(nameof(Kind))
    };

    public static CleaningAttempt Parse(string line)
    {
        var fields = MatchFields(line);
        var kind = Enum.Parse<TargetKind>(fields[1].Value);
        string id = fields[2].Value;
        var (number, seconds) = ParseNumbers(fields);
        var (date, time) = ParseStart(fields);
        Validate(id, number, seconds);
        return new CleaningAttempt(kind, id, number, seconds, date, time);
    }

    private static GroupCollection MatchFields(string line)
    {
        var match = Regex.Match(line, Pattern);
        if (!match.Success)
        {
            throw new FormatException("Неверный формат записи.");
        }
        return match.Groups;
    }

    private static (int Number, float Seconds) ParseNumbers(GroupCollection fields)
    {
        int number = int.Parse(fields[3].Value, Culture);
        string value = fields[4].Value.Replace(',', '.');
        float seconds = float.Parse(value, Culture);
        return (number, seconds);
    }

    private static (DateOnly Date, TimeOnly Time) ParseStart(GroupCollection fields)
    {
        var date = DateOnly.ParseExact(fields[5].Value, "yyyy.MM.dd", Culture);
        var time = TimeOnly.ParseExact(fields[6].Value, "HH:mm", Culture);
        return (date, time);
    }

    private static void Validate(string id, int number, float seconds)
    {
        if (string.IsNullOrWhiteSpace(id) || number < 1 || !float.IsFinite(seconds))
        {
            throw new FormatException("Недопустимое свойство.");
        }
    }

    public float Fraction()
    {
        var progress = new CleaningProgress();
        progress.Advance(Seconds, Required);
        return progress.Fraction(Required);
    }
}
