public sealed class InputError(string field, string reason)
    : FormatException($"{field}: {reason}.")
{
    public string Field { get; } = field;
}
