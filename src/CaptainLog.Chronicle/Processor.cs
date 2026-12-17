using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal sealed class Processor(TimeZoneInfo zone, TextWriter diagnostics)
{
    private const int Version = 4;

    public History Run(string source, string output, bool rebuild = false)
    {
        DiscoveryResult discovery = new JournalDiscovery().Discover(source);
        if (discovery.Problems.Count != 0)
        {
            throw new InvalidDataException(string.Join(Environment.NewLine, discovery.Problems));
        }
        if (Path.GetRelativePath(source, output) == ".")
        {
            throw new ArgumentException("Choose a separate output directory.");
        }

        Directory.CreateDirectory(output);
        using FileStream lease = new(Path.Combine(output, ".lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        string path = Path.Combine(output, "history.json");
        History history = rebuild || !File.Exists(path) ? new History { Version = Version } : Load(path);
        int before = history.Processed.Count;
        Process(discovery.Files, history);
        diagnostics.WriteLine($"Processed {history.Processed.Count - before} new journals.");
        if (rebuild && history.Processed.Count == 0)
        {
            throw new InvalidDataException("No eligible journals for rebuild.");
        }

        List<string> reports = [];
        foreach (Career career in history.Careers)
        {
            if (career.Directory is "." or ".." or "" || Path.GetFileName(career.Directory) != career.Directory)
            {
                throw new InvalidDataException("Invalid career directory.");
            }
            string folder = Directory.CreateDirectory(Path.Combine(output, "careers", career.Directory)).FullName;
            string report = Path.Combine(folder, "chronicle.html");
            string html = Report.Render(career);
            if (!File.Exists(report) || File.ReadAllText(report) != html)
            {
                File.WriteAllText(report + ".tmp", html);
                reports.Add(report);
            }
        }

        // One commit point for the entire batch. Reports are replaceable views repaired even on idle runs.
        if (history.Processed.Count != before)
        {
            using (FileStream stream = File.Create(path + ".tmp"))
            {
                JsonSerializer.Serialize(stream, history);
                stream.Flush(true);
            }
            File.Move(path + ".tmp", path, true);
        }
        foreach (string report in reports)
        {
            File.Move(report + ".tmp", report, true);
        }
        RetireObsoleteReports(output, history);
        return history;
    }

    private static void RetireObsoleteReports(string output, History history)
    {
        string root = Path.Combine(output, "careers");
        if (!Directory.Exists(root))
        {
            return;
        }
        HashSet<string> current = new(history.Careers.Select(c => c.Directory), StringComparer.OrdinalIgnoreCase);
        foreach (DirectoryInfo directory in new DirectoryInfo(root).EnumerateDirectories())
        {
            if (current.Contains(directory.Name) || directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                continue;
            }
            string path = Path.Combine(directory.FullName, "chronicle.html");
            if (File.Exists(path) && File.ReadLines(path).FirstOrDefault() == Report.Marker)
            {
                File.Move(path, path + ".previous", true);
            }
        }
    }

    private static History Load(string path)
    {
        using FileStream stream = File.OpenRead(path);
        History? history = JsonSerializer.Deserialize<History>(stream);
        return history?.Version == Version ? history : throw new InvalidDataException("Incompatible history. Back up output and rerun with --rebuild using all available journals.");
    }

    private void Process(IReadOnlyList<JournalFile> files, History history)
    {
        JournalReader reader = new();
        Interpreter interpreter = new(history, zone, diagnostics);
        foreach (JournalFile file in files)
        {
            if (history.Processed.Contains(file.Filename))
            {
                continue;
            }
            if (history.Execution > file.FilenameTimestamp ||
                (history.Execution == file.FilenameTimestamp && history.LastPart >= file.Part))
            {
                throw new InvalidDataException($"Earlier journal {file.Filename} discovered. Review sources before rebuilding.");
            }
            if (!reader.IsEligible(file, files[^1]))
            {
                diagnostics.WriteLine($"Deferred {file.Filename}.");
                continue;
            }

            interpreter.BeginFile(file);
            foreach (RecordResult result in reader.Read(file))
            {
                if (result.Diagnostic != null)
                {
                    diagnostics.WriteLine($"{result.Source}: {result.Diagnostic}");
                }
                if (result.Record != null)
                {
                    interpreter.Read(result.Record);
                }
            }
            history.Processed.Add(file.Filename);
        }
    }
}
