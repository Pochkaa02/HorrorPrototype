public sealed class RulesTests
{
    [Theory]
    [InlineData(TargetKind.Rubbish, 0, 0)]
    [InlineData(TargetKind.Rubbish, 0.45f, 1)]
    [InlineData(TargetKind.Dust, 1.05f, 0.5f)]
    [InlineData(TargetKind.Debris, 1.65f, 1)]
    [InlineData(TargetKind.Debris, 3, 1)]
    public void ComputesFraction(TargetKind kind, float seconds, float expected)
    {
        var a = new CleaningAttempt(kind, "a", 1, seconds, default, default);
        Assert.Equal(expected, CleaningRules.Fraction(a));
    }

    [Fact]
    public void InvalidKindIsProgrammingError() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CleaningRules.Required((TargetKind)99));

    [Fact]
    public void RoundingCannotCompleteAnAttempt()
    {
        var a = new CleaningAttempt(TargetKind.Dust, "a", 1, 2.09999f, default, default);
        Assert.EndsWith("99.99% | не завершено", new AttemptFormatter().Describe(a));
    }

    [Fact]
    public void ResetClearsAccumulatedWork()
    {
        var p = new CleaningProgress();
        p.Advance(-1, 2);
        Assert.Equal(0, p.ElapsedSeconds);
        p.Advance(1, 2);
        p.Reset();
        Assert.Equal(0, p.Fraction(2));
        Assert.Equal(0, p.Fraction(0));
    }

    [Theory]
    [InlineData(float.NaN, 1)]
    [InlineData(float.PositiveInfinity, 1)]
    [InlineData(1, 0)]
    [InlineData(1, float.NaN)]
    [InlineData(1, float.PositiveInfinity)]
    public void RejectsUnsafeIntervals(float delta, float required) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new CleaningProgress().Advance(delta, required));
}
