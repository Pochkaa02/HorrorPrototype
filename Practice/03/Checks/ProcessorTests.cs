public sealed class ProcessorTests
{
    private readonly AttemptProcessor processor = new(new AttemptParser(), new AttemptFormatter());

    [Fact]
    public void ContinuesAfterAnErrorAndStopsAtBlankLine()
    {
        string valid = "Dust \"пол\" 2 1,05 2024.02.29 23:59";
        using var input = new StringReader($"bad\n{valid}\n\n{valid}");
        using var output = new StringWriter { NewLine = "\n" };
        processor.Run(input, output);
        Assert.Equal("Ошибка. Строка: нужно шесть полей и имя в кавычках.\n" +
            "Dust «пол» №2 2024.02.29 23:59 | 1.05/2.1 с | 50% | не завершено\n", output.ToString());
    }

    [Theory]
    [InlineData("Rubbish", "0.45")]
    [InlineData("Debris", "1.65")]
    [InlineData("Dust", "2.1")]
    public void FinishesAtDeadline(string kind, string seconds)
    {
        string line = $"{kind} \"x\" 1 {seconds} 2026.01.01 00:00";
        Assert.EndsWith("100% | завершено", processor.Process(line));
    }

    [Fact]
    public void DoesNotHideUnexpectedErrors()
    {
        var service = new AttemptProcessor(new BrokenParser(), new AttemptFormatter());
        Assert.Throws<InvalidOperationException>(() => service.Process("x"));
    }

    [Fact]
    public void StopsAtEndOfStream()
    {
        using var output = new StringWriter();
        processor.Run(new StringReader(""), output);
        Assert.Empty(output.ToString());
    }

    private sealed class BrokenParser : IAttemptParser
    {
        public CleaningAttempt Parse(string line) => throw new InvalidOperationException();
    }
}
