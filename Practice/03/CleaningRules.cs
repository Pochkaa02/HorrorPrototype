public static class CleaningRules
{
    public static float Fraction(CleaningAttempt attempt)
    {
        var progress = new CleaningProgress();
        progress.Advance(attempt.Seconds, Required(attempt.Kind));
        return progress.Fraction(Required(attempt.Kind));
    }

    public static float Required(TargetKind kind) => kind switch
    {
        TargetKind.Rubbish => 0.45f,
        TargetKind.Dust => 2.10f,
        TargetKind.Debris => 1.65f,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
