using System.Globalization;
using CaptainLog.Chronicle;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length is < 2 or > 3 || args.Any(string.IsNullOrWhiteSpace) || (args.Length == 3 && args[2] != "--rebuild"))
{
    Console.Error.WriteLine("Usage: CaptainLog.Chronicle <journal-directory> <output-directory> [--rebuild]");
    return 2;
}

try
{
    bool rebuild = args.Length == 3;
    if (rebuild)
    {
        Console.Error.WriteLine("Rebuilding replaces recorded history using only available eligible journals.");
    }
    History history = new Processor(TimeZoneInfo.Local, Console.Error).Run(args[0], args[1], rebuild);
    Console.WriteLine($"{history.Processed.Count} journals on record, {history.Careers.Count} careers.");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"Chronicle failed: {error.Message}");
    return 1;
}
