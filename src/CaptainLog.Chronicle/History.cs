using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal sealed class History
{
    public required int Version { get; init; }
    public HashSet<string> Processed { get; init; } = [];
    public List<Career> Careers { get; init; } = [];
    public string? ActiveDirectory { get; set; }
    public DateTime? Execution { get; set; }
    public int LastPart { get; set; }

    public Career Initialize(string fid, string name)
    {
        string stem = string.Concat(name.Select(c =>
            c == ' ' || Path.GetInvalidFileNameChars().Contains(c) || "<>:\"/\\|?*".Contains(c) ? '-' : c)).TrimEnd('.');
        if (stem.Length == 0 || System.Text.RegularExpressions.Regex.IsMatch(stem,
            @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            stem = "_" + stem;
        }

        string directory = stem;
        for (int suffix = 2; Careers.Any(c => c.Directory.Equals(directory, StringComparison.OrdinalIgnoreCase)); suffix++)
        {
            directory = $"{stem}_{suffix}";
        }

        Career career = new(fid, name, directory);
        Careers.Add(career);
        return career;
    }
}

internal sealed record Career(string Fid, string Name, string Directory)
{
    public DateTimeOffset? LastTime { get; set; }
    public string? LastEvent { get; set; }
    public string? SystemName { get; set; }
    public string? Location { get; set; }
    public string? NearbyBody { get; set; }
    public bool OnSurface { get; set; }
    public Occupancy Control { get; init; } = new();
    public Dictionary<long, Vessel> Fleet { get; init; } = [];
    public DateOnly? GameplayDate { get; set; }
    public Day? Working { get; set; }
    public Totals Finalized { get; init; } = new();
    public List<Entry> Entries { get; init; } = [];
    public DateTime? FirstExecution { get; set; }
    public DateTime? Execution { get; set; }
    public bool CreationSeen { get; set; }

}

internal sealed class Vessel
{
    public string? Name { get; set; }
    public string? Type { get; set; }

    public string? Localized { get; set; }
    public string? Ident { get; set; }
    public bool Auxiliary { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string Model => Localized ?? (Type is string type && type.All(char.IsLetter)
        ? char.ToUpperInvariant(type[0]) + type[1..].ToLowerInvariant() : "Unknown model");
    [System.Text.Json.Serialization.JsonIgnore]
    public string Label => Auxiliary && Name != null && Name != Model ? $"{Name} — {Model}" : Name ?? Model;
}

internal sealed record Travel(RecordSource Source, DateTimeOffset? Time, string Kind,
    string? Origin, string? SystemName, string? Place, long? Ship, string? ShipLabel, decimal? Distance, bool Visit);

internal sealed record Entry(DateOnly Date, string Html, List<Evidence> Sources);

internal sealed record Evidence(RecordSource Source, DateTimeOffset? Time, long? Vessel);

internal sealed record Day(DateOnly Date, List<Travel> Route)
{
    public Totals Summarize()
    {
        Totals totals = new();
        foreach (Travel item in Route)
        {
            if (item.Visit && item.SystemName is string system)
            {
                totals.Visits++;
                totals.Systems.Add(system.ToUpperInvariant());
            }
            if (item.Kind == "FSDJump")
            {
                Mileage jump = new(1, item.Distance ?? 0, item.Distance == null ? 1 : 0);
                totals.Travel += jump;
                if (item.Ship is long id)
                {
                    totals.ByShip[id] = totals.ByShip.GetValueOrDefault(id) + jump;
                }
            }
        }
        return totals;
    }
}

internal readonly record struct Mileage(int Jumps, decimal Distance, int Missing)
{
    public static Mileage operator +(Mileage a, Mileage b) =>
        new(a.Jumps + b.Jumps, a.Distance + b.Distance, a.Missing + b.Missing);
}

internal sealed class Totals
{
    public int Visits { get; set; }
    public HashSet<string> Systems { get; init; } = [];
    public Mileage Travel { get; set; }
    public Dictionary<long, Mileage> ByShip { get; init; } = [];

    public void Include(Totals other)
    {
        Visits += other.Visits;
        Systems.UnionWith(other.Systems);
        Travel += other.Travel;
        foreach ((long id, Mileage mileage) in other.ByShip)
        {
            ByShip[id] = ByShip.GetValueOrDefault(id) + mileage;
        }
    }
}
