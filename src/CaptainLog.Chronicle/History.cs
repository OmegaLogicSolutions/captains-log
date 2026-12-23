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
        // Windows also forbids ASCII control characters that Unix permits in filenames.
        string stem = string.Concat(name.Select(c =>
            c <= ' ' || "<>:\"/\\|?*".Contains(c) ? '-' : c)).TrimEnd('.');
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
    public DateTimeOffset? LatestEvidence { get; set; }
    public string? LastEvent { get; set; }
    public Dictionary<string, long> SystemAddresses { get; init; } = [];
    public void ObserveAddress(string name, long address)
    {
        // Zero marks a name that cannot uniquely identify a system.
        SystemAddresses[name] = SystemAddresses.GetValueOrDefault(name, address) == address ? address : 0;
    }

    public string? SystemName { get; set; }
    public string? Location { get; set; }
    public string? NearbyBody { get; set; }
    public bool OnSurface { get; set; }
    public Dictionary<long, ConstructionCampaign> Claims { get; init; } = [];
    public Dictionary<long, ProjectObservations> ConstructionSites { get; init; } = [];
    public Dictionary<long, CommunityCampaign> Goals { get; init; } = [];
    public ExplorationLog Exploration { get; init; } = new();
    public Dictionary<long, Mission> Missions { get; init; } = [];
    public RefineryHold Refinery { get; init; } = new();
    public ActivityContext Context { get; init; } = new();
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
    public List<string> FormerNames { get; init; } = [];
    private string? _name;
    public string? Name
    {
        get => _name;
        set
        {
            if (_name != null && _name != value)
            {
                FormerNames.Add(_name);
            }
            _name = value;
        }
    }
    public string? Type { get; set; }

    public string? Localized { get; set; }
    public string? Ident { get; set; }
    public HashSet<long> Parents { get; init; } = [];
    public bool Auxiliary { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string Model => Localized ?? (Type is string type && type.All(char.IsLetter)
        ? char.ToUpperInvariant(type[0]) + type[1..].ToLowerInvariant() : "Unknown model");
    [System.Text.Json.Serialization.JsonIgnore]
    public string Label => Name ?? Model;
    public bool Sold { get; set; }
}

internal sealed record Travel(RecordSource Source, DateTimeOffset? Time, string Kind,
    string? Origin, string? SystemName, string? Place, long? Ship, string? ShipLabel, decimal? Distance, bool Visit, bool Named, long? Address = null);

internal sealed record Entry(DateOnly Date, string Html, List<Evidence> Sources, bool CampaignOnly = false);

internal sealed record MissionNote(string Activity, string Title, Evidence? Acceptance);

internal sealed record Evidence(RecordSource Source, DateTimeOffset? Time, long? Vessel);

internal sealed record Day(DateOnly Date, List<Travel> Route)
{
    public List<MissionNote> MissionNotes { get; init; } = [];
    public ResourceTotals Support { get; init; } = new();
    public List<Activity> Activities { get; init; } = [];

    public Totals Summarize()
    {
        Totals totals = new();
        totals.Actions.Operations.Resources.Include(Support);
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
        foreach (Activity item in Activities)
        {
            totals.Actions.Record(item);
            if (item.Evidence.Vessel is long id && item.FindingType is not
                (Discovery.MappedAll or Discovery.LandedAll or Discovery.WalkedAll or Discovery.FirstAll or Discovery.Uncharted))
            {
                totals.ForShip(id).Record(item, true);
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
    public Accomplishments Actions { get; init; } = new();
    public Dictionary<long, Accomplishments> ShipActions { get; init; } = [];

    public Accomplishments ForShip(long id) => ShipActions.TryGetValue(id, out Accomplishments? actions)
        ? actions : ShipActions[id] = new();

    public int Visits { get; set; }
    public HashSet<string> Systems { get; init; } = [];
    public Mileage Travel { get; set; }
    public Dictionary<long, Mileage> ByShip { get; init; } = [];

    public void Include(Totals other)
    {
        Actions.Include(other.Actions);
        foreach ((long id, Accomplishments actions) in other.ShipActions)
        {
            ForShip(id).Include(actions);
        }
        Visits += other.Visits;
        Systems.UnionWith(other.Systems);
        Travel += other.Travel;
        foreach ((long id, Mileage mileage) in other.ByShip)
        {
            ByShip[id] = ByShip.GetValueOrDefault(id) + mileage;
        }
    }
}
