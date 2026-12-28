using System.Globalization;

public sealed class BoundaryTests
{
    public static IEnumerable<object[]> Cases()
    {
        foreach (var (kind, norm) in new[] { ("Rubbish", .45f), ("Dust", 2.1f), ("Debris", 1.65f) })
        foreach (float n in new[] { MathF.BitDecrement(norm), norm, MathF.BitIncrement(norm) })
        foreach (char separator in new[] { '.', ',' })
        foreach (int spaces in new[] { 1, 3 })
            yield return new object[] { kind, n, separator, spaces, n >= norm };
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ComparesBothVersions(string kind, float seconds, char separator, int spaces, bool done)
    {
        string value = seconds.ToString("R", CultureInfo.InvariantCulture).Replace('.', separator);
        string line = string.Join(new string(' ', spaces), kind, "\"стол  2\"", "1", value, "2024.02.29", "23:59");
        var old = MotherHouse.Practice02.CleaningAttempt.Parse(line);
        var current = new AttemptParser().Parse(line);
        Assert.Equal(done, old.Fraction() == 1);
        Assert.Equal(done, CleaningRules.Fraction(current) == 1);
        Assert.Equal(old.Fraction(), CleaningRules.Fraction(current));
        Assert.Equal(old.Id, current.Id);
        Assert.Equal(seconds, current.Seconds);
    }
}
