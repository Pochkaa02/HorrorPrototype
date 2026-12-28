public sealed class ParserTests
{
    private readonly AttemptParser parser = new();

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("2147483648")]
    [InlineData("1.5")]
    public void RejectsInvalidNumber(string number)
    {
        string line = $"Dust \"пол\" {number} 1 2026.01.01 12:00";
        var error = Assert.Throws<InputError>(() => parser.Parse(line));
        Assert.Equal("Номер", error.Field);
    }

    [Theory]
    [InlineData("", "Строка")]
    [InlineData("   ", "Строка")]
    [InlineData("Dust пол 1 1 2026.01.01 12:00", "Строка")]
    [InlineData("Dust \"x\" 1 1 2026.01.01 12:00 x", "Строка")]
    [InlineData("Door \"x\" 1 1 2026.01.01 12:00", "Тип")]
    [InlineData("1 \"x\" 1 1 2026.01.01 12:00", "Тип")]
    [InlineData("Dust \" \" 1 1 2026.01.01 12:00", "Имя")]
    [InlineData("Dust \"\" 1 1 2026.01.01 12:00", "Имя")]
    [InlineData("Dust \"x\" 1 -1 2026.01.01 12:00", "Длительность")]
    [InlineData("Dust \"x\" 1 NaN 2026.01.01 12:00", "Длительность")]
    [InlineData("Dust \"x\" 1 1,2.3 2026.01.01 12:00", "Длительность")]
    [InlineData("Dust \"x\" 1 1 2025.02.29 12:00", "Дата")]
    [InlineData("Dust \"x\" 1 1 2024-02-29 12:00", "Дата")]
    [InlineData("Dust \"x\" 1 1 2026.01.01 24:00", "Время")]
    [InlineData("Dust \"x\" 1 1 2026.01.01 12:60", "Время")]
    [InlineData("Dust \"x\" 1 1 2026.01.01 9:05", "Время")]
    public void NamesInvalidField(string line, string field)
    {
        var error = Assert.Throws<InputError>(() => parser.Parse(line));
        Assert.Equal(field, error.Field);
        Assert.StartsWith(field, error.Message);
    }

    [Fact]
    public void RejectsInfiniteDuration()
    {
        string line = "Dust \"x\" 1 " + new string('9', 40) + " 2024.01.01 00:00";
        Assert.Equal("Длительность", Assert.Throws<InputError>(() => parser.Parse(line)).Field);
    }

    [Theory]
    [InlineData("1,05")]
    [InlineData("1.05")]
    public void ReadsAllProperties(string seconds)
    {
        string line = $"  Dust   \"A  B\"  2147483647 {seconds} 2024.02.29 23:59  ";
        var expected = new CleaningAttempt(TargetKind.Dust, "A  B", int.MaxValue,
            1.05f, new DateOnly(2024, 2, 29), new TimeOnly(23, 59));
        Assert.Equal(expected, parser.Parse(line));
    }
}
