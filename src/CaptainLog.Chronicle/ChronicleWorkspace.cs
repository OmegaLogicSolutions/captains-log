using System.Text.Json;

namespace CaptainLog.Chronicle;

internal sealed record DesktopSettings(string Journals, string Output, DateTimeOffset? LastUpdate = null)
{
    public static DesktopSettings Defaults(string savedGames, string documents) => new(
        savedGames.Length == 0 ? "" : Path.Combine(savedGames, "Frontier Developments", "Elite Dangerous"),
        documents.Length == 0 ? "" : Path.Combine(documents, "Captain's Log"));

    public static DesktopSettings Load(string file, DesktopSettings defaults)
    {
        if (!File.Exists(file))
        {
            return defaults;
        }
        DesktopSettings? settings = JsonSerializer.Deserialize<DesktopSettings>(File.ReadAllText(file));
        return settings is { Journals: not null, Output: not null } ? settings
            : throw new InvalidDataException("Invalid settings. Select both directories again.");
    }

    public void Save(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this));
        File.Move(temporary, file, true);
    }
}

internal sealed record ChronicleFile(string Career, string Path)
{
    public override string ToString() => Career;

    public static ChronicleFile[] Discover(string output)
    {
        string root = System.IO.Path.Combine(output, "careers");
        if (!System.IO.Path.IsPathFullyQualified(output) || !Directory.Exists(root))
        {
            return [];
        }
        List<ChronicleFile> files = [];
        foreach (DirectoryInfo directory in new DirectoryInfo(root).EnumerateDirectories())
        {
            string path = System.IO.Path.Combine(directory.FullName, "chronicle.html");
            if (!directory.Attributes.HasFlag(FileAttributes.ReparsePoint) && File.Exists(path)
                && File.ReadLines(path).FirstOrDefault() == Report.Marker)
            {
                files.Add(new(directory.Name, path));
            }
        }
        return files.OrderBy(f => f.Career, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}

internal sealed record UpdateResult(int Processed, int Careers, string? Backup);

internal static class ChronicleWorkspace
{
    public static UpdateResult Update(DesktopSettings settings, bool rebuild, bool confirmed, TextWriter diagnostics)
    {
        if (rebuild && !confirmed)
        {
            throw new InvalidOperationException("Full Rebuild requires confirmation.");
        }
        if (!Path.IsPathFullyQualified(settings.Journals) || !Path.IsPathFullyQualified(settings.Output))
        {
            throw new ArgumentException("Select full paths for both the journal and output folders.");
        }
        Processor processor = new(TimeZoneInfo.Local, diagnostics);
        History history = processor.Run(settings.Journals, settings.Output, rebuild);
        return new(processor.NewJournals, history.Careers.Count, processor.BackupPath);
    }
}
