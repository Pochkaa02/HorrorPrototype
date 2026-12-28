public sealed class AttemptProcessor(
    IAttemptParser parser, IAttemptFormatter formatter)
{
    public string Process(string line)
    {
        try { return formatter.Describe(parser.Parse(line)); }
        catch (InputError error)
        {
            return $"Ошибка. {error.Message}";
        }
    }

    public void Run(TextReader input, TextWriter output)
    {
        while (input.ReadLine() is { Length: > 0 } line)
            output.WriteLine(Process(line));
    }
}
