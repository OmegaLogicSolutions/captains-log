using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Diagnostics;

public sealed class DiagnosticUtility(
    JournalDiscovery discovery, JournalReader reader, TextWriter output, TextWriter errors)
{
    public int Run(string directory, string? sampleEvent, int sampleLimit)
    {
        DiscoveryResult result;
        try
        {
            result = discovery.Discover(directory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            errors.WriteLine($"Discovery failed: {exception.Message}");
            return 1;
        }

        output.WriteLine($"Journals discovered: {result.Files.Count}");
        if (result.Problems.Count > 0)
        {
            foreach (string problem in result.Problems)
            {
                errors.WriteLine(problem);
            }

            errors.WriteLine("Processing stopped because journal order could not be established.");
            return 1;
        }

        bool inspect = sampleEvent is not null &&
            !sampleEvent.Equals("ReceiveText", StringComparison.OrdinalIgnoreCase) &&
            !sampleEvent.Equals("SendText", StringComparison.OrdinalIgnoreCase);
        if (sampleEvent is not null && !inspect)
        {
            errors.WriteLine("Payload inspection is disabled for journal text-message events.");
        }

        Summary total = new();
        int processed = 0;
        int deferred = 0;
        int failures = 0;
        foreach (JournalFile file in result.Files)
        {
            try
            {
                if (!reader.IsEligible(file, result.Files[^1]))
                {
                    deferred++;
                    output.WriteLine($"Deferred: {file.Filename}");
                    continue;
                }

                Summary journal = ReadJournal(file, inspect ? sampleEvent : null, sampleLimit - total.Samples.Count);
                total.Include(journal);
                processed++;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                failures++;
                errors.WriteLine($"{file.Filename}: processing failed ({exception.GetType().Name}).");
            }
        }

        output.WriteLine($"Journals processed: {processed}");
        output.WriteLine($"Journals deferred: {deferred}");
        output.WriteLine($"Processing failures: {failures}");
        output.WriteLine($"Records encountered: {total.Valid + total.Rejected}");
        output.WriteLine($"Valid records: {total.Valid}");
        output.WriteLine($"Rejected records: {total.Rejected}");
        output.WriteLine($"Distinct event types: {total.EventCounts.Count}");
        output.WriteLine($"Earliest usable timestamp: {FormatTimestamp(total.Earliest)}");
        output.WriteLine($"Latest usable timestamp: {FormatTimestamp(total.Latest)}");

        foreach ((string name, long count) in total.EventCounts.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            output.WriteLine($"  {JsonSerializer.Serialize(name)}: {count}");
        }

        if (inspect)
        {
            output.WriteLine($"Representative records for {JsonSerializer.Serialize(sampleEvent)}: {total.Samples.Count}");
            foreach (JournalRecord record in total.Samples)
            {
                output.WriteLine($"  {record.Source.Filename}:{record.Source.LineNumber} {record.Payload}");
            }
        }

        return failures == 0 ? 0 : 1;
    }

    private Summary ReadJournal(JournalFile file, string? sampleEvent, int sampleLimit)
    {
        Summary summary = new();
        foreach (RecordResult result in reader.Read(file))
        {
            if (result.Diagnostic is not null)
            {
                errors.WriteLine($"{result.Source.Filename}:{result.Source.LineNumber}: {result.Diagnostic}");
            }

            if (result.Record is not JournalRecord record)
            {
                summary.Rejected++;
                continue;
            }

            summary.Valid++;
            summary.AddCount(record.EventName, 1);
            summary.IncludeTimestamps(record.Timestamp, record.Timestamp);
            if (summary.Samples.Count < sampleLimit && record.EventName == sampleEvent)
            {
                summary.Samples.Add(record);
            }
        }

        return summary;
    }

    private static string FormatTimestamp(DateTimeOffset? timestamp) =>
        timestamp?.UtcDateTime.ToString("O", System.Globalization.CultureInfo.InvariantCulture) ?? "none";

    private sealed class Summary
    {
        public Dictionary<string, long> EventCounts { get; } = new(StringComparer.Ordinal);
        public List<JournalRecord> Samples { get; } = [];
        public long Valid { get; set; }
        public long Rejected { get; set; }
        public DateTimeOffset? Earliest { get; private set; }
        public DateTimeOffset? Latest { get; private set; }

        public void AddCount(string name, long count) =>
            EventCounts[name] = EventCounts.GetValueOrDefault(name) + count;

        public void IncludeTimestamps(DateTimeOffset? earliest, DateTimeOffset? latest)
        {
            if (earliest.HasValue && (!Earliest.HasValue || earliest < Earliest))
            {
                Earliest = earliest;
            }

            if (latest.HasValue && (!Latest.HasValue || latest > Latest))
            {
                Latest = latest;
            }
        }

        public void Include(Summary journal)
        {
            Valid += journal.Valid;
            Rejected += journal.Rejected;
            IncludeTimestamps(journal.Earliest, journal.Latest);
            Samples.AddRange(journal.Samples);
            foreach ((string name, long count) in journal.EventCounts)
            {
                AddCount(name, count);
            }
        }
    }
}
