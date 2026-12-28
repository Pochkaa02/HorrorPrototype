public enum TargetKind { Rubbish, Dust, Debris }

public sealed record CleaningAttempt(
    TargetKind Kind, string Id, int Number,
    float Seconds, DateOnly Date, TimeOnly Time);
