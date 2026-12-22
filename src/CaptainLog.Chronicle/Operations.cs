using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal enum WorkKind
{
    Accepted, Redirected, Completed, Failed, Abandoned, DepotCollection, DepotDelivery,
    Prospect, Refine, MinedSale, Gather, Trade, Rescue, Fines, Bounties, Broker, Contribution,
    Synthesis, Pledge, PowerDelivery
}

internal enum Flow
{
    Collected, TradeReceived, TradePaid, MissionReward, CargoReward, Discarded,
    Engineering, Synthesis, Broker, Contribution, Purchased, Refined, MinedSale, Merits
}

internal sealed record Resource(Flow Flow, string Category, string Name, long Quantity);

internal sealed class ResourceTotals
{
    public List<Resource> Items { get; init; } = [];

    public void Add(Resource item)
    {
        int index = Items.FindIndex(r => r.Flow == item.Flow && r.Category == item.Category &&
            r.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            Items.Add(item);
        }
        else
        {
            Items[index] = Items[index] with { Quantity = checked(Items[index].Quantity + item.Quantity) };
        }
    }

    public void Include(ResourceTotals other)
    {
        foreach (Resource item in other.Items)
        {
            Add(item);
        }
    }
}

internal sealed record MissionDestination(string? SystemName, string? Station, string? Settlement, long? Address, long? Market);

internal sealed record Work(WorkKind Kind, Resource[]? Resources = null, long? MissionId = null,
    string? Category = null, string? Faction = null, MissionDestination? DestinationLocation = null, string[]? Minerals = null,
    Evidence? PriorAcceptance = null, string? OriginalObjective = null, bool AfterResolution = false, bool SignalSource = false);

internal sealed class Mission
{
    public string Category { get; set; } = "Other";
    public string? OriginalObjective { get; set; }
    public string? Target { get; set; }
    public string? TargetFaction { get; set; }
    public string? Objective { get; set; }
    public string? Faction { get; set; }
    public MissionDestination? DestinationLocation { get; set; }
    public bool ListedActive { get; set; }
    public Evidence? Acceptance { get; set; }
    public Evidence? Resolution { get; set; }
    public WorkKind? Outcome { get; set; }
}

internal sealed class OperationTotals
{
    public Dictionary<WorkKind, Measure> Counts { get; init; } = [];
    public Dictionary<WorkKind, RecordSource> First { get; init; } = [];
    public Dictionary<string, int> Completions { get; init; } = [];
    public Dictionary<string, RecordSource> Locations { get; init; } = [];
    public ResourceTotals Resources { get; init; } = new();

    public void Record(Activity item, bool vessel)
    {
        Work work = item.Work!;
        // Lifecycle records retain the observed ship as context only.
        if (vessel && work.Kind is WorkKind.Gather or WorkKind.Accepted or WorkKind.Redirected or WorkKind.Completed or WorkKind.Failed or WorkKind.Abandoned)
        {
            return;
        }
        First.TryAdd(work.Kind, item.Evidence.Source);
        Counts[work.Kind] = Counts.GetValueOrDefault(work.Kind) +
            new Measure(1, item.Quantity ?? 0, item.Credits ?? 0, item.Credits == null ? 1 : 0);
        if (work.Kind == WorkKind.Completed && work.Category is string category)
        {
            Completions[category] = Completions.GetValueOrDefault(category) + 1;
        }
        if (work.Kind is WorkKind.Prospect or WorkKind.Refine && item.SystemName is string system)
        {
            string location = item.Place?.EndsWith(" Ring", StringComparison.OrdinalIgnoreCase) == true
                ? $"{system} · {item.Place}" : system;
            Locations.TryAdd(location, item.Evidence.Source);
        }
        foreach (Resource resource in work.Resources ?? [])
        {
            Resources.Add(resource);
        }
    }

    public void Include(OperationTotals other)
    {
        foreach ((WorkKind kind, Measure value) in other.Counts)
        {
            Counts[kind] = Counts.GetValueOrDefault(kind) + value;
            First.TryAdd(kind, other.First[kind]);
        }
        foreach ((string name, int count) in other.Completions)
        {
            Completions[name] = Completions.GetValueOrDefault(name) + count;
        }
        foreach ((string name, RecordSource source) in other.Locations)
        {
            Locations.TryAdd(name, source);
        }
        Resources.Include(other.Resources);
    }
}
