#:property PublishAot=false
#:property NuGetAudit=false

using System.Formats.Tar;
using System.IO.Compression;

// Windows hosts cannot supply Unix execution bits through filesystem metadata.
const UnixFileMode Document = UnixFileMode.UserRead | UnixFileMode.UserWrite |
    UnixFileMode.GroupRead | UnixFileMode.OtherRead;
const UnixFileMode Executable = Document | UnixFileMode.UserExecute |
    UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
Dictionary<string, UnixFileMode> inventory = new()
{
    ["CaptainLog.Chronicle"] = Executable,
    ["README.txt"] = Document,
    ["LICENSE.md"] = Document,
    ["Microsoft.NETCore.App-LICENSE.txt"] = Document,
    ["Microsoft.NETCore.App-NOTICES.txt"] = Document
};

using FileStream archive = new(args[1], FileMode.CreateNew, FileAccess.Write);
using GZipStream gzip = new(archive, CompressionLevel.Optimal);
using TarWriter writer = new(gzip, TarEntryFormat.Ustar);
foreach ((string name, UnixFileMode mode) in inventory)
{
    using FileStream source = File.OpenRead(Path.Combine(args[0], name));
    writer.WriteEntry(new UstarTarEntry(TarEntryType.RegularFile, name)
    {
        Mode = mode,
        DataStream = source
    });
}
