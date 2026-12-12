using System.Text;
using System.Text.Json;

namespace CaptainLog.Journals;

public sealed record RecordSource(string Filename, long LineNumber);

public sealed record JournalRecord(
    RecordSource Source, string EventName, DateTimeOffset? Timestamp, JsonElement Payload);

public sealed record RecordResult(RecordSource Source, JournalRecord? Record, string? Diagnostic);

public sealed class JournalReader
{
    private const int BufferSize = 8192;
    private const string Shutdown = "Shutdown";
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Applies complete-file eligibility using the newest discovered journal.</summary>
    public bool IsEligible(JournalFile file, JournalFile newest) =>
        file != newest || HasTerminalShutdown(file);

    /// <summary>Checks the final non-empty line by seeking from the end of the file.</summary>
    public bool HasTerminalShutdown(JournalFile file)
    {
        using FileStream stream = Open(file);
        (long start, long length) = FindTerminalRecord(stream);
        if (length == 0)
        {
            return false;
        }

        stream.Position = start;
        using MemoryStream line = new();
        byte[] buffer = new byte[BufferSize];
        while (length > 0)
        {
            int count = (int)Math.Min(length, buffer.Length);
            stream.ReadExactly(buffer.AsSpan(0, count));
            line.Write(buffer, 0, count);
            length -= count;
        }

        return Parse(line, new RecordSource(file.Filename, 0), start == 0)
            .Record?.EventName == Shutdown;
    }

    /// <summary>
    /// Streams one result per physical line. Payloads are owned by the returned records.
    /// File access errors propagate to the caller. The caller determines file eligibility.
    /// </summary>
    public IEnumerable<RecordResult> Read(JournalFile file)
    {
        using FileStream stream = Open(file);
        using MemoryStream line = new();
        byte[] buffer = new byte[BufferSize];
        long lineNumber = 0;
        int count;
        while ((count = stream.Read(buffer)) > 0)
        {
            int start = 0;
            while (start < count)
            {
                int newline = Array.IndexOf(buffer, (byte)'\n', start, count - start);
                int end = newline < 0 ? count : newline;
                line.Write(buffer, start, end - start);
                if (newline >= 0)
                {
                    RecordSource source = new(file.Filename, ++lineNumber);
                    yield return Parse(line, source, lineNumber == 1);
                    line.SetLength(0);
                }

                start = end + 1;
            }
        }

        if (line.Length > 0)
        {
            RecordSource source = new(file.Filename, ++lineNumber);
            yield return Parse(line, source, lineNumber == 1);
        }
    }

    private static FileStream Open(JournalFile file) =>
        new(file.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

    private static (long Start, long Length) FindTerminalRecord(FileStream stream)
    {
        byte[] buffer = new byte[BufferSize];
        long position = stream.Length;
        long end = -1;

        while (position > 0)
        {
            int count = (int)Math.Min(position, buffer.Length);
            position -= count;
            stream.Position = position;
            stream.ReadExactly(buffer.AsSpan(0, count));

            for (int index = count - 1; index >= 0; index--)
            {
                byte value = buffer[index];
                if (end < 0)
                {
                    if (value is not ((byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n'))
                    {
                        end = position + index + 1;
                    }
                }
                else if (value == (byte)'\n')
                {
                    long start = position + index + 1;
                    return (start, end - start);
                }
            }
        }

        return (0, Math.Max(0, end));
    }

    private static RecordResult Parse(MemoryStream line, RecordSource source, bool firstLine)
    {
        ReadOnlyMemory<byte> bytes = line.GetBuffer().AsMemory(0, (int)line.Length);
        if (firstLine && bytes.Span.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }))
        {
            bytes = bytes[3..];
        }

        try
        {
            StrictUtf8.GetCharCount(bytes.Span);
            using JsonDocument document = JsonDocument.Parse(bytes);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return new RecordResult(source, null, "Expected a JSON object.");
            }

            string? eventName = null;
            DateTimeOffset? timestamp = null;
            int timestampCount = 0;
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (property.NameEquals("event"))
                {
                    if (eventName is not null || string.IsNullOrWhiteSpace(eventName = ReadEventName(property.Value)))
                    {
                        return new RecordResult(source, null, "Expected one non-empty event name.");
                    }
                }
                else if (property.NameEquals("timestamp"))
                {
                    timestampCount++;
                    timestamp = ParseTimestamp(property.Value);
                }
            }

            if (eventName is null)
            {
                return new RecordResult(source, null, "Missing event name.");
            }

            if (timestampCount != 1)
            {
                timestamp = null;
            }

            JournalRecord record = new(source, eventName, timestamp, root.Clone());
            return new RecordResult(source, record,
                timestamp.HasValue ? null : "Missing, ambiguous, or invalid timestamp.");
        }
        catch (JsonException)
        {
            return new RecordResult(source, null, "Invalid JSON.");
        }
        catch (DecoderFallbackException)
        {
            return new RecordResult(source, null, "Invalid UTF-8.");
        }
    }

    private static string? ReadEventName(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        try
        {
            return value.GetString();
        }
        catch (InvalidOperationException)
        {
            // System.Text.Json can parse a string token containing an unpaired escaped surrogate.
            return null;
        }
    }

    private static DateTimeOffset? ParseTimestamp(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String || !value.TryGetDateTimeOffset(out DateTimeOffset timestamp))
        {
            return null;
        }

        string text = value.GetString()!;
        // A timestamp without a zone would be interpreted using the host's local time.
        return text.EndsWith('Z') || (text.Length >= 6 && text[^6] is '+' or '-')
            ? timestamp.ToUniversalTime()
            : null;
    }
}
