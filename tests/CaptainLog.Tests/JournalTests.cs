using System.Text;
using CaptainLog.Diagnostics;
using CaptainLog.Journals;

namespace CaptainLog.Tests;

public sealed class JournalTests : IDisposable
{
    private const string Older = "Journal.2026-01-01T230000.01.log";
    private const string Newer = "Journal.2026-01-02T230000.01.log";
    private const string Header = """{"timestamp":"2026-01-01T23:00:00Z","event":"Fileheader"}""";
    private const string Shutdown = """{"timestamp":"2026-01-01T23:02:00Z","event":"Shutdown"}""";
    private readonly string _directory = Directory.CreateTempSubdirectory("captain-log-test-").FullName;
    private readonly JournalDiscovery _discovery = new();
    private readonly JournalReader _reader = new();

    [Fact]
    public void DiscoversByTimestampThenNumericalPartAndReportsAmbiguity()
    {
        const string partTen = "Journal.2026-01-02T230000.10.log";
        const string partTwo = "Journal.2026-01-02T230000.02.log";
        Write(partTen, "");
        Write(partTwo, "");
        Write(Older, "");
        Write("Cargo.json", "");
        string subdirectory = Directory.CreateDirectory(Path.Combine(_directory, "nested")).FullName;
        File.WriteAllText(Path.Combine(subdirectory, Newer), "");

        DiscoveryResult discovery = _discovery.Discover(_directory);
        Assert.Empty(discovery.Problems);
        Assert.Equal([Older, partTwo, partTen], discovery.Files.Select(file => file.Filename));

        Write("Journal.2026-01-02T230000.2.log", "");
        Write("Journal.2026-02-30T230000.01.log", "");
        Assert.Equal(2, _discovery.Discover(_directory).Problems.Count);
        using StringWriter output = new();
        using StringWriter errors = new();
        Assert.Equal(1, Run(output, errors));
        Assert.Contains("Ambiguous journal order", errors.ToString());
        Assert.Contains("Malformed journal filename", errors.ToString());
    }

    [Theory]
    [InlineData("", false, 0)]
    [InlineData(Header, false, 1)]
    [InlineData(Shutdown, true, 1)]
    [InlineData(Header + "\r\n" + Shutdown + "\r\n \t\r\n", true, 3)]
    [InlineData(Header + "\n" + Shutdown + "\n", true, 2)]
    [InlineData(Shutdown + "\n{bad", false, 2)]
    [InlineData("""{"event":"shutdown"}""", false, 1)]
    [InlineData("""{"event":"Other","event":"Shutdown"}""", false, 1)]
    [InlineData("""{"event":"Shutdown"}""", true, 1)]
    public void SeparatelyChecksTerminalEligibilityAndPhysicalLineCount(
        string content, bool terminalShutdown, int lines)
    {
        Write(Newer, content);
        JournalFile file = Assert.Single(_discovery.Discover(_directory).Files);
        Assert.Equal(terminalShutdown, _reader.HasTerminalShutdown(file));
        Assert.Equal(lines, _reader.Read(file).Count());
    }

    [Fact]
    public void FindsTerminalRecordAcrossTailBlocksAndHandlesUtf8Bom()
    {
        string terminal = "\uFEFF{\"event\":\"Shutdown\",\"data\":\"" + new string('x', 20_000) +
            "\"}\r\n" + new string(' ', 20_000);
        Write(Newer, terminal);
        JournalFile file = Assert.Single(_discovery.Discover(_directory).Files);
        Assert.True(_reader.HasTerminalShutdown(file));
        Assert.Equal("Shutdown", _reader.Read(file).First().Record?.EventName);
    }

    [Fact]
    public void HistoricalEmptyAndHeaderOnlyJournalsProcessWhileNewestIsDeferred()
    {
        Write(Older, "");
        Write("Journal.2026-01-02T220000.01.log", Header);
        Write(Newer, Header);
        using StringWriter output = new();
        using StringWriter errors = new();

        Assert.Equal(0, Run(output, errors));
        Assert.Contains("Journals processed: 2", output.ToString());
        Assert.Contains("Journals deferred: 1", output.ToString());
        Assert.Contains("Valid records: 1", output.ToString());
        Assert.Equal("", errors.ToString());
    }

    [Fact]
    public void PreservesMultipleSessionsAndPhysicalOrderAcrossDays()
    {
        Write(Older, string.Join('\n', Header,
            """{"timestamp":"2026-01-01T23:01:00Z","event":"LoadGame"}""",
            Shutdown,
            """{"timestamp":"2026-01-02T01:00:00Z","event":"LoadGame"}""",
            """{"timestamp":"2026-01-02T00:59:59Z","event":"UnknownFutureEvent","identifier":9007199254740993}"""));

        JournalFile file = Assert.Single(_discovery.Discover(_directory).Files);
        JournalRecord[] records = _reader.Read(file).Select(result => Assert.IsType<JournalRecord>(result.Record)).ToArray();
        Assert.Equal(["Fileheader", "LoadGame", "Shutdown", "LoadGame", "UnknownFutureEvent"],
            records.Select(record => record.EventName));
        Assert.All(records, record => Assert.Equal(Older, record.Source.Filename));
        Assert.Equal([1L, 2L, 3L, 4L, 5L], records.Select(record => record.Source.LineNumber));
        Assert.Equal(2, records[3].Timestamp?.Day);
        Assert.True(records[4].Timestamp < records[3].Timestamp);
        Assert.Equal(9007199254740993L, records[4].Payload.GetProperty("identifier").GetInt64());
    }

    [Fact]
    public void ReportsBadLinesAndRetainsEventsWithUnusableTimestamps()
    {
        Write(Older, "{broken\n[]\n{}\n{\"event\":5}\n{\"event\":\"\\uD800\"}\n" +
            "{\"event\":\"BadUtf8\",\"value\":\"X\"}\n" +
            """{"event":"Unknown","timestamp":"tomorrow"}""" + "\n" + Shutdown);
        string path = Path.Combine(_directory, Older);
        byte[] bytes = File.ReadAllBytes(path);
        bytes[Array.IndexOf(bytes, (byte)'X')] = 255;
        File.WriteAllBytes(path, bytes);

        JournalFile file = Assert.Single(_discovery.Discover(_directory).Files);
        RecordResult[] records = _reader.Read(file).ToArray();
        Assert.Equal(8, records.Length);
        Assert.All(records[..6], result =>
        {
            Assert.Null(result.Record);
            Assert.NotNull(result.Diagnostic);
        });
        Assert.Equal("Unknown", records[6].Record?.EventName);
        Assert.Null(records[6].Record?.Timestamp);
        Assert.NotNull(records[6].Diagnostic);
        Assert.Null(records[7].Diagnostic);
    }

    [Fact]
    public void FileAccessFailuresPropagateAndUtilityReportsFailure()
    {
        Write(Older, Header);
        Write(Newer, Shutdown);
        JournalFile file = _discovery.Discover(_directory).Files[0];
        using (FileStream held = new(file.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            using StringWriter output = new();
            using StringWriter errors = new();

            Assert.Equal(1, Run(output, errors));
            Assert.Contains("Processing failures: 1", output.ToString());
            Assert.Contains("Journals processed: 1", output.ToString());
            Assert.Contains(Older, errors.ToString());
        }

        JournalFile missing = file with { Path = Path.Combine(_directory, "missing.log") };
        Assert.Throws<FileNotFoundException>(() => _reader.Read(missing).ToArray());
        Assert.Throws<FileNotFoundException>(() => _reader.HasTerminalShutdown(missing));
    }

    [Fact]
    public void ReaderYieldsBeforeReadingTheRestOfTheFile()
    {
        Write(Older, Header + "\n" + new string(' ', 100_000));
        JournalFile file = Assert.Single(_discovery.Discover(_directory).Files);
        using IEnumerator<RecordResult> records = _reader.Read(file).GetEnumerator();
        Assert.True(records.MoveNext());
        Assert.Equal("Fileheader", records.Current.Record?.EventName);

        using (FileStream writer = new(file.Path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
        {
            writer.Write(Encoding.UTF8.GetBytes(Shutdown));
        }

        Assert.True(records.MoveNext());
        Assert.Equal("Shutdown", records.Current.Record?.EventName);
        Assert.False(records.MoveNext());
    }

    [Fact]
    public void UtilityCountsOccurrencesAndBoundsRepresentativePayloads()
    {
        Write(Older, Header + "\n" + Header + "\ninvalid");
        Write(Newer, """{"event":"fileheader"}""" + "\n" + Shutdown);
        using StringWriter output = new();
        using StringWriter errors = new();

        Assert.Equal(0, Run(output, errors, "Fileheader", 1));
        string report = output.ToString();
        Assert.Contains("Journals processed: 2", report);
        Assert.Contains("Records encountered: 5", report);
        Assert.Contains("Valid records: 4", report);
        Assert.Contains("Rejected records: 1", report);
        Assert.Contains("Distinct event types: 3", report);
        Assert.Contains("\"Fileheader\": 2", report);
        Assert.Contains("\"fileheader\": 1", report);
        Assert.Contains("Earliest usable timestamp: 2026-01-01T23:00:00", report);
        Assert.Contains("Latest usable timestamp: 2026-01-01T23:02:00", report);
        Assert.Contains("Representative records for \"Fileheader\": 1", report);
        Assert.Contains($"{Older}:1 {Header}", report);
        Assert.DoesNotContain($"{Older}:2", report);
        Assert.Contains($"{Older}:3", errors.ToString());
    }

    [Fact]
    public void UtilityCountsTextEventsWithoutDisplayingMessagePayloads()
    {
        Write(Newer, """{"event":"ReceiveText","Message":"synthetic message"}""" + "\n" + Shutdown);
        using StringWriter output = new();
        using StringWriter errors = new();

        Assert.Equal(0, Run(output, errors, "ReceiveText"));
        Assert.Contains("\"ReceiveText\": 1", output.ToString());
        Assert.DoesNotContain("synthetic message", output.ToString());
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private void Write(string name, string content) => File.WriteAllText(Path.Combine(_directory, name), content);

    private int Run(TextWriter output, TextWriter errors, string? sampleEvent = null, int limit = 3) =>
        new DiagnosticUtility(_discovery, _reader, output, errors).Run(_directory, sampleEvent, limit);
}
