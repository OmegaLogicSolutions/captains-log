using System.Globalization;

namespace CaptainLog.Journals;

public sealed record JournalFile(string Path, DateTime FilenameTimestamp, int Part)
{
    public string Filename => System.IO.Path.GetFileName(Path);
}

public sealed record DiscoveryResult(
    IReadOnlyList<JournalFile> Files, IReadOnlyList<string> Problems);

public sealed class JournalDiscovery
{
    private const string Prefix = "Journal.";
    private const string Extension = ".log";
    private const string TimestampFormat = "yyyy-MM-dd'T'HHmmss";

    /// <summary>Discovers top-level journals. Problems indicate ordering cannot safely be established.</summary>
    public DiscoveryResult Discover(string directory)
    {
        List<JournalFile> files = [];
        List<string> problems = [];

        foreach (string path in Directory.EnumerateFiles(Path.GetFullPath(directory)))
        {
            string name = Path.GetFileName(path);
            if (!name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ||
                !name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string[] fields = name.Split('.');
            if (fields.Length != 4 ||
                !DateTime.TryParseExact(fields[1], TimestampFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime timestamp) ||
                !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int part) ||
                part <= 0 || !fields[2].All(char.IsAsciiDigit))
            {
                problems.Add($"Malformed journal filename: {name}");
                continue;
            }

            files.Add(new JournalFile(path, timestamp, part));
        }

        JournalFile[] ordered = files.OrderBy(file => file.FilenameTimestamp)
            .ThenBy(file => file.Part)
            .ThenBy(file => file.Filename, StringComparer.Ordinal)
            .ToArray();

        foreach (IGrouping<(DateTime, int), JournalFile> group in
                 ordered.GroupBy(file => (file.FilenameTimestamp, file.Part)))
        {
            if (group.Count() > 1)
            {
                problems.Add($"Ambiguous journal order: {string.Join(", ", group.Select(file => file.Filename))}");
            }
        }

        return new DiscoveryResult(ordered, problems);
    }
}
