using System.Globalization;
using CaptainLog.Diagnostics;
using CaptainLog.Journals;

const int DefaultSampleLimit = 3;
const int MaximumSampleLimit = 100;

int limit = DefaultSampleLimit;
if (args.Length is < 1 or > 3 || string.IsNullOrWhiteSpace(args[0]) ||
    (args.Length >= 2 && string.IsNullOrWhiteSpace(args[1])) ||
    (args.Length == 3 &&
     (!int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out limit) ||
      limit is < 1 or > MaximumSampleLimit)))
{
    Console.Error.WriteLine("Usage: CaptainLog.Diagnostics <journal-directory> [event-name [sample-limit]]");
    Console.Error.WriteLine($"Sample limit defaults to {DefaultSampleLimit} and accepts 1–{MaximumSampleLimit}.");
    return 2;
}

string? eventName = args.Length >= 2 ? args[1] : null;
return new DiagnosticUtility(new JournalDiscovery(), new JournalReader(), Console.Out, Console.Error)
    .Run(args[0], eventName, limit);
