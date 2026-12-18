namespace CaptainLog.Chronicle;

internal static class ChroniclePaths
{
    public static void Validate(string source, string output)
    {
        if (string.IsNullOrWhiteSpace(source) || !Directory.Exists(source))
        {
            throw new DirectoryNotFoundException("Journal folder unavailable. Choose an existing, readable journal directory.");
        }
        if (string.IsNullOrWhiteSpace(output) || File.Exists(output))
        {
            throw new ArgumentException("Choose a writable output directory, not a file.");
        }
        string journals = Resolve(new DirectoryInfo(source));
        string destination = Resolve(new DirectoryInfo(output));
        if (Contains(journals, destination) || Contains(destination, journals))
        {
            throw new ArgumentException("Choose a separate output folder outside the journal directory. Neither may contain the other.");
        }
        CheckOutputEntry(Path.Combine(output, ".lock"));
        CheckOutputEntry(Path.Combine(output, "history.json"));
        CheckOutputEntry(Path.Combine(output, "history.json.tmp"));
        CheckOutputEntry(Path.Combine(output, "careers"));
    }

    // A pre-existing redirect inside an otherwise safe output root can point back at journals.
    public static void CheckOutputEntry(string path)
    {
        if (new FileInfo(path).LinkTarget != null)
        {
            throw new IOException($"Choose a dedicated output folder without linked files or directories. Check {path}.");
        }
    }

    private static bool Contains(string parent, string child)
    {
        string relative = Path.GetRelativePath(parent, child);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    private static string Resolve(DirectoryInfo folder)
    {
        if (folder.Parent == null)
        {
            return folder.FullName;
        }
        if (folder.Exists && folder.Attributes.HasFlag(FileAttributes.ReparsePoint) && folder.ResolveLinkTarget(true) is DirectoryInfo target)
        {
            return Resolve(target);
        }
        return Path.Combine(Resolve(folder.Parent), folder.Name);
    }
}
