using System;
using System.Globalization;

namespace MotherHouse.Practice02;

internal static class Checks
{
    // Таблицы 2 и 3 отчёта № 1. У идентификатора A  B два пробела.
    private static readonly (string Input, string Expected)[] Valid =
    {
        ("Rubbish \"paper-2\" 1 0 2026.12.28 00:00",
         "Rubbish \"paper-2\" 1 0 2026.12.28 00:00 — 0 %, работа не завершена"),
        ("Dust   \"пол у окна\"  2 1,05 2024.02.29 23:59",
         "Dust \"пол у окна\" 2 1.05 2024.02.29 23:59 — 50 %, работа не завершена"),
        ("Debris \"hall-3\" 3 1.65 2026.01.01 09:05",
         "Debris \"hall-3\" 3 1.65 2026.01.01 09:05 — 100 %, работа завершена"),
        ("Rubbish \"box\" 4 2 2026.12.28 12:30",
         "Rubbish \"box\" 4 2 2026.12.28 12:30 — 100 %, работа завершена"),
        (" Dust \"A  B\" 2147483647 0.21 2026.05.01 01:02 ",
         "Dust \"A  B\" 2147483647 0.21 2026.05.01 01:02 — 10 %, работа не завершена")
    };

    private static readonly (string Input, Type Expected)[] Invalid =
    {
        ("Door \"a\" 1 1 2026.01.01 12:00", typeof(FormatException)),
        ("Dust пол 1 1 2026.01.01 12:00", typeof(FormatException)),
        ("Dust \" \" 1 1 2026.01.01 12:00", typeof(FormatException)),
        ("Dust \"a\" 0 1 2026.01.01 12:00", typeof(FormatException)),
        ("Dust \"a\" 2147483648 1 2026.01.01 12:00", typeof(OverflowException)),
        ("Dust \"a\" 1 -1 2026.01.01 12:00", typeof(FormatException)),
        ("Dust \"a\" 1 " + new string('9', 40) + " 2026.01.01 12:00", typeof(FormatException)),
        ("Dust \"a\" 1 1 2025.02.29 12:00", typeof(FormatException)),
        ("Dust \"a\" 1 1 2026.01.01 24:00", typeof(FormatException))
    };

    private static readonly (TargetKind Kind, float Required)[] Limits =
    {
        (TargetKind.Rubbish, 0.45f),
        (TargetKind.Dust, 2.1f),
        (TargetKind.Debris, 1.65f)
    };

    internal static int Run()
    {
        CheckValidLines();
        CheckInvalidLines();
        int count = CheckBoundaries();
        Console.WriteLine($"Работа № 1. Принято {Valid.Length}, отклонено {Invalid.Length}.");
        Console.WriteLine($"Проверки границ — {count}. Расхождений нет.");
        return 0;
    }

    private static void CheckValidLines()
    {
        foreach (var (line, expected) in Valid)
        {
            var result = Compare(line);
            Require(Program.Format(result) == expected, line);
            Console.WriteLine($"OK  {expected}");
        }
    }

    private static CleaningAttempt Compare(string line)
    {
        var before = OriginalParser.Parse(line);
        var after = CleaningAttempt.Parse(line);
        Require(before == after, line);
        Require(Program.Format(before) == Program.Format(after), line);
        return after;
    }

    private static void CheckInvalidLines()
    {
        foreach (var (line, expected) in Invalid)
        {
            var before = Program.Evaluate(line, OriginalParser.Parse);
            var after = Program.Evaluate(line, CleaningAttempt.Parse);
            Require(before == after && after.Error == expected, line);
            Console.WriteLine($"OK  {line} — {expected.Name}");
        }
    }

    private static int CheckBoundaries()
    {
        int count = 0;
        foreach (var (kind, required) in Limits)
        {
            float[] times = { MathF.BitDecrement(required), required, MathF.BitIncrement(required) };
            count += CheckTimes(kind, required, times);
        }
        return count;
    }

    private static int CheckTimes(TargetKind kind, float required, float[] times)
    {
        int count = 0;
        foreach (float time in times)
        {
            string digits = time.ToString("R", CultureInfo.InvariantCulture);
            count += CheckSeparators(kind, required, time, digits);
        }
        return count;
    }

    private static int CheckSeparators(TargetKind kind, float required, float time, string digits)
    {
        int count = 0;
        foreach (string value in new[] { digits, digits.Replace('.', ',') })
        {
            count += CheckTime(kind, required, time, value, " ");
            count += CheckTime(kind, required, time, value, "   ");
        }
        return count;
    }

    private static int CheckTime(TargetKind kind, float required, float time, string value, string space)
    {
        string line = string.Join(space, kind.ToString(), "\"стол  2\"", "1", value, "2024.02.29", "23:59");
        var result = Compare(line);
        Require(result.Seconds == time && result.Required == required, line);
        Require(result.Id == "стол  2" && result.Kind == kind, line);
        Require(result.Fraction() == Math.Min(1f, time / required), line);
        Require((result.Fraction() >= 1f) == (time >= required), line);
        return 1;
    }

    private static void Require(bool ok, string line)
    {
        if (!ok)
        {
            throw new InvalidOperationException("Расхождение на строке — " + line);
        }
    }
}
