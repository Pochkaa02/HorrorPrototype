using System;
using System.Globalization;
using System.Text;

namespace MotherHouse.Practice02;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;
        if (args is ["--test"])
        {
            return Checks.Run();
        }
        return ReadAttempt();
    }

    private static int ReadAttempt()
    {
        if (!Console.IsInputRedirected)
        {
            Console.WriteLine("Пример ввода");
            Console.WriteLine("Dust \"пол у окна\" 2 1,05 2024.02.29 23:59");
            Console.WriteLine("Введите запись об уборке");
        }
        return RunLine(Console.ReadLine() ?? string.Empty);
    }

    private static int RunLine(string line)
    {
        var (text, error) = Evaluate(line, CleaningAttempt.Parse);
        if (error is not null)
        {
            return Reject(error, text);
        }
        Console.WriteLine(text);
        return 0;
    }

    private static int Reject(Type error, string text)
    {
        Console.Error.WriteLine($"{error.Name} — {text}");
        return 1;
    }

    internal static (string Text, Type? Error) Evaluate(string line, Func<string, CleaningAttempt> parse)
    {
        try
        {
            return (Format(parse(line)), null);
        } catch (Exception error) when (error is FormatException or OverflowException)
        {
            return (error.Message, error.GetType());
        }
    }

    internal static string Format(CleaningAttempt attempt)
    {
        float fraction = attempt.Fraction();
        string status = fraction >= 1 ? "завершена" : "не завершена";
        string percent = (fraction * 100).ToString("R", CultureInfo.InvariantCulture);
        string seconds = attempt.Seconds.ToString("R", CultureInfo.InvariantCulture);
        string stamp = FormattableString.Invariant($"{attempt.Date:yyyy.MM.dd} {attempt.Time:HH:mm}");
        return $"{attempt.Kind} \"{attempt.Id}\" {attempt.Number} {seconds} {stamp} — {percent} %, работа {status}";
    }
}
