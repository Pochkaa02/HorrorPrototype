public sealed class ComparisonTests
{
    [Fact]
    public void ComparesAllRecordsWithLab2()
    {
        int accepted = 0, rejected = 0;
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "inputs.txt")))
        {
            if (MatchesLab2(line)) accepted++;
            else rejected++;
        }
        Assert.Equal((289, 5), (accepted, rejected));
    }

    private static bool MatchesLab2(string line)
    {
        MotherHouse.Practice02.CleaningAttempt old;
        try { old = MotherHouse.Practice02.CleaningAttempt.Parse(line); }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            Assert.Throws<InputError>(() => new AttemptParser().Parse(line));
            return false;
        }
        return CompareValues(old, new AttemptParser().Parse(line));
    }

    private static bool CompareValues(MotherHouse.Practice02.CleaningAttempt old, CleaningAttempt current)
    {
        Assert.Equal((old.Kind.ToString(), old.Id, old.Number, old.Seconds, old.Date, old.Time),
            (current.Kind.ToString(), current.Id, current.Number, current.Seconds, current.Date, current.Time));
        Assert.Equal(old.Fraction(), CleaningRules.Fraction(current));
        return true;
    }
}
