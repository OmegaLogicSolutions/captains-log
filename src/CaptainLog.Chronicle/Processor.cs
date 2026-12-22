using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal sealed class Processor(TimeZoneInfo zone, TextWriter diagnostics)
{
    private const int Version = 11;

    public int NewJournals { get; private set; }
    public string? BackupPath { get; private set; }

    public History Run(string source, string output, bool rebuild = false)
    {
        NewJournals = 0;
        BackupPath = null;
        ChroniclePaths.Validate(source, output);
        DiscoveryResult discovery = new JournalDiscovery().Discover(source);
        if (discovery.Problems.Count != 0)
        {
            throw new InvalidDataException(string.Join(Environment.NewLine, discovery.Problems));
        }

        Directory.CreateDirectory(output);
        using FileStream lease = Acquire(output);
        Aliases aliases = Aliases.Load(output);
        string path = Path.Combine(output, "history.json");
        History history = rebuild || !File.Exists(path) ? new History { Version = Version } : Load(path);
        int before = history.Processed.Count;
        Process(discovery.Files, history);
        NewJournals = history.Processed.Count - before;
        diagnostics.WriteLine($"Processed {NewJournals} new journals.");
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
            string folder = Path.Combine(output, "careers", career.Directory);
            ChroniclePaths.CheckOutputEntry(folder);
            Directory.CreateDirectory(folder);
            string report = Path.Combine(folder, "chronicle.html");
            string html = Report.Render(career, aliases);
            if (!File.Exists(report) || File.ReadAllText(report) != html)
            {
                ChroniclePaths.CheckOutputEntry(report + ".tmp");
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
            if (rebuild)
            {
                BackupPath = Backup(path, output);
                if (BackupPath != null)
                {
                    diagnostics.WriteLine($"Previous history backed up to {BackupPath}");
                }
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

    private static FileStream Acquire(string output)
    {
        try
        {
            return new FileStream(Path.Combine(output, ".lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        }
        catch (IOException error)
        {
            throw new IOException("Cannot lock the output folder. Close any other update and check folder access.", error);
        }
    }

    private static string? Backup(string path, string output)
    {
        try
        {
            FileStream existing;
            try
            {
                existing = File.OpenRead(path);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            using (existing)
            {
                string directory = Path.Combine(output, "backups");
                ChroniclePaths.CheckOutputEntry(directory);
                Directory.CreateDirectory(directory);
                string backup = Path.Combine(directory, $"history-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.json");
                using (FileStream copy = new(backup + ".tmp", FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    existing.CopyTo(copy);
                    copy.Flush(true);
                }
                string aliases = Path.Combine(output, "Aliases.json");
                if (File.Exists(aliases))
                {
                    File.Copy(aliases, Path.ChangeExtension(backup, "Aliases.json"));
                }
                File.Move(backup + ".tmp", backup);
                return backup;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new IOException("Backup failed. Existing history is unchanged. Check free space and permissions in the output backups folder.", error);
        }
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
        return history?.Version == Version ? history : throw new InvalidDataException("Incompatible history. Updated chronicle entries require Full Rebuild (CLI --rebuild) from all available journals. Missing journals may leave gaps. Keep the prior version and its output for recovery.");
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
