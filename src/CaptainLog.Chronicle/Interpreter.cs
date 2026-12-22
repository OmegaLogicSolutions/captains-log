using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal sealed class Interpreter(History history, TimeZoneInfo zone, TextWriter diagnostics)
{
    private Career? _career;

    public void BeginFile(JournalFile file)
    {
        bool continuation = file.Part > 1 && history.Execution == file.FilenameTimestamp;
        _career = continuation ? history.Careers.Find(c => c.Directory == history.ActiveDirectory) : null;
        if (!continuation)
        {
            history.ActiveDirectory = null;
        }
        history.Execution = file.FilenameTimestamp;
        history.LastPart = file.Part;
    }

    public void Read(JournalRecord record)
    {
        if (record.EventName is "Commander" or "NewCommander" or "LoadGame")
        {
            Identify(record);
        }
        if (_career is not Career career)
        {
            if (record.EventName is "FSDJump" or "CarrierJump" or "Docked" or "Location")
            {
                diagnostics.WriteLine($"{record.Source}: no established identity.");
            }
            return;
        }

        if (record.Timestamp is DateTimeOffset time)
        {
            if (career.Execution != history.Execution || !career.GameplayDate.HasValue)
            {
                if (career.Execution != history.Execution)
                {
                    career.Context.ConflictZone = null;
                }
                DateOnly date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, zone).DateTime);
                if (career.LastTime is not DateTimeOffset last || time < last || time - last > TimeSpan.FromHours(1)
                    || !career.GameplayDate.HasValue)
                {
                    BeginDay(career, date);
                }
                career.Execution = history.Execution;
            }
            career.LastTime = time;
            if (career.LatestEvidence == null || time > career.LatestEvidence)
            {
                career.LatestEvidence = time;
            }
        }

        career.LastEvent = record.EventName;
        long? vessel = VesselProfiles.Observe(career, record);
        // Loss and rebuy evidence needs control as it stood before the event.
        if (career.Execution == history.Execution)
        {
            new ActivityInterpreter(career, record, diagnostics).Read(vessel);
        }
        career.Control.Apply(record, vessel, career.Fleet);
        if (career.Execution == history.Execution)
        {
            LocationContext.Observe(career, record, diagnostics);
        }
        else if (record.EventName is "Location" or "FSDJump" or "CarrierJump")
        {
            diagnostics.WriteLine($"{record.Source}: no dated gameplay context.");
        }
    }

    private static void BeginDay(Career career, DateOnly date)
    {
        if (career.Working is Day previous && previous.Date != date)
        {
            Totals daily = previous.Summarize();
            career.Finalized.Include(daily);
            career.Entries.Add(Report.Complete(career, previous, daily));
            // Finalized purchases cannot be reclassified. Keep just the latest hint per commodity.
            foreach (List<PurchaseContext> hints in career.Context.Purchases.Values)
            {
                hints.RemoveRange(0, hints.Count - 1);
            }
            career.Working = null;
        }
        career.GameplayDate = date;
    }

    private void Identify(JournalRecord record)
    {
        JsonElement data = record.Payload;
        string? fid = data.Text("FID");
        string? name = data.Text("Name") ?? data.Text("Commander");
        bool creation = record.EventName == "NewCommander";
        if (fid == null || name == null)
        {
            diagnostics.WriteLine($"{record.Source}: incomplete Commander identity.");
            _career = null;
            history.ActiveDirectory = null;
            return;
        }

        Career? career = history.Careers.LastOrDefault(c => c.Fid == fid);
        bool initialPair = career != null && career.Name == name && !career.CreationSeen &&
            career.FirstExecution == history.Execution && career.Working == null && career.Entries.Count == 0;
        if (career == null || (creation && !initialPair))
        {
            career = history.Initialize(fid, name);
            career.FirstExecution = history.Execution;
        }
        career.CreationSeen |= creation;
        _career = career;
        history.ActiveDirectory = career.Directory;
    }
}

internal static class Fields
{
    public static long? NonNegative(JsonElement data, string key) =>
        data.TryGetProperty(key, out JsonElement field) && field.ValueKind == JsonValueKind.Number &&
        field.TryGetInt64(out long id) && id >= 0 ? id : null;

    public static string? Display(JsonElement data, string key)
    {
        string? name = data.Text(key + "_Localised") ?? data.Text(key);
        if (name?.StartsWith('$') != true)
        {
            return name;
        }
        string suffix = name.Split(';').Last().Trim();
        return suffix.Length > 0 ? suffix : name.Trim('$', ';').Replace("_name", "").Replace('_', ' ');
    }

    public static string? Text(this JsonElement data, string key)
    {
        if (data.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.String)
        {
            try
            {
                string? text = value.GetString();
                return string.IsNullOrWhiteSpace(text) ? null : text;
            }
            catch (InvalidOperationException)
            {
                // Escaped, unpaired surrogate in a syntactically valid JSON string.
                return null;
            }
        }
        return null;
    }

    public static bool Flag(this JsonElement data, string key) =>
        data.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.True;
}
