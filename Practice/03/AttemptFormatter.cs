public interface IAttemptFormatter
{
    string Describe(CleaningAttempt attempt);
}

public sealed class AttemptFormatter : IAttemptFormatter
{
    public string Describe(CleaningAttempt attempt)
    {
        float required = CleaningRules.Required(attempt.Kind);
        float part = CleaningRules.Fraction(attempt);
        string duration = FormattableString.Invariant($"{attempt.Seconds}/{required} с");
        return $"{Label(attempt)} | {duration} | {Status(part)}";
    }

    private static string Label(CleaningAttempt a) =>
        FormattableString.Invariant($"{a.Kind} «{a.Id}» №{a.Number} {a.Date:yyyy.MM.dd} {a.Time:HH:mm}");

    private static string Status(float part)
    {
        if (part == 1)
            return "100% | завершено";
        float percent = Math.Min(99.99f, part * 100);
        return FormattableString.Invariant($"{percent:0.##}% | не завершено");
    }
}
