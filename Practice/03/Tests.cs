public static class Tests
{
    private static readonly (string Input, string Expected)[] Cases =
    {
        ("Rubbish \"paper-2\" 1 0 2026.12.28 00:00", "Rubbish «paper-2» №1 2026.12.28 00:00 | 0/0.45 с | 0% | не завершено"),
        ("Dust   \"пол у окна\"  2 1,05 2024.02.29 23:59", "Dust «пол у окна» №2 2024.02.29 23:59 | 1.05/2.1 с | 50% | не завершено"),
        ("Debris \"hall-3\" 3 1.65 2026.01.01 09:05", "Debris «hall-3» №3 2026.01.01 09:05 | 1.65/1.65 с | 100% | завершено"),
        ("Rubbish \"box\" 4 2 2026.12.28 12:30", "Rubbish «box» №4 2026.12.28 12:30 | 2/0.45 с | 100% | завершено"),
        (" Dust \"A  B\" 2147483647 0.21 2026.05.01 01:02 ", "Dust «A  B» №2147483647 2026.05.01 01:02 | 0.21/2.1 с | 10% | не завершено"),
        ("Door \"a\" 1 1 2026.01.01 12:00", "InputError"),
        ("Dust пол 1 1 2026.01.01 12:00", "InputError"),
        ("Dust \" \" 1 1 2026.01.01 12:00", "InputError"),
        ("Dust \"a\" 0 1 2026.01.01 12:00", "InputError"),
        ("Dust \"a\" 2147483648 1 2026.01.01 12:00", "InputError"),
        ("Dust \"a\" 1 -1 2026.01.01 12:00", "InputError"),
        ("Dust \"a\" 1 " + new string('9', 40) + " 2026.01.01 12:00", "InputError"),
        ("Dust \"a\" 1 1 2025.02.29 12:00", "InputError"),
        ("Dust \"a\" 1 1 2026.01.01 24:00", "InputError")
    };

    public static void Run()
    {
        foreach (var (input, expected) in Cases)
            Check(input, expected);

        Console.WriteLine($"Пройдено проверок: {Cases.Length}");
    }

    private static void Check(string input, string expected)
    {
        string actual = Evaluate(input);
        Console.WriteLine($"{input} => {actual}");
        if (actual != expected)
            throw new Exception($"Ожидалось {expected}");
    }

    private static string Evaluate(string input)
    {
        try { return new AttemptFormatter().Describe(new AttemptParser().Parse(input)); }
        catch (InputError error) { return error.GetType().Name; }
    }
}
