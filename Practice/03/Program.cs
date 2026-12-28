using System.Text;

Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);
var processor = new AttemptProcessor(new AttemptParser(), new AttemptFormatter());
if (args.Contains("--test"))
    Tests.Run();
else
{
    if (!Console.IsInputRedirected)
        Console.WriteLine("Введите запись уборки. Пустая строка завершает ввод.");
    processor.Run(Console.In, Console.Out);
}
