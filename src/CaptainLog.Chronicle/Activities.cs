using CaptainLog.Journals;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal enum ActionKind
{
    Promotion, PowerRank, GoalReward, Acquisition, Sale, Naming, Engineering, Experimental, Outfitting, ModuleChange, CreditedDestruction,
    Purchase, MarketSale, Delivery, Bond, CapitalBond, Bounty, BondRedemption, BountyRedemption,
    Participation, PlayerKill, Death, Destruction, Rebuy, FighterLoss, SrvLoss, Finding, Destination, Cartography, Biology, Operation
}

internal sealed record Activity(Evidence Evidence, int RouteIndex, ActionKind Kind, string? ShipLabel,
    string? SystemName, string? Place, string? Description, long? Quantity, decimal? Credits,
    long? Project, string? Commodity, PurchaseContext[]? Suppliers, bool OnFoot,
    bool Named, MarketSite? Site, Engagement? Engagement, Modification? Modification,
    string? Support, string? Opponent, Discovery? FindingType = null, Work? Work = null, ModuleEvidence? Module = null,
    IncomeEvidence? Income = null);

internal sealed record IncomeEvidence(int? Entries, string? Unit, decimal? Bonus, VoucherShare[]? Shares = null, decimal? BrokerPercentage = null);
internal sealed record VoucherShare(string? Faction, decimal? Amount);

internal sealed record ModuleEvidence(string Operation, string Models, bool Repeatable);

internal sealed record Engagement(RecordSource Arrival, string Intensity);
internal sealed record MarketSite(long? Market, string? Station, string? SystemName, string? Type);
internal sealed record Modification(string? Slot, string? Module, long? BlueprintId, string? Blueprint,
    long? EngineerId, string? Engineer, long? Grade, string? Effect, RecordSource Instance, RecordSource Session);

internal readonly record struct Measure(int Count, long Quantity, decimal Credits, int MissingValues)
{
    public static Measure operator +(Measure left, Measure right) =>
        new(left.Count + right.Count, left.Quantity + right.Quantity, left.Credits + right.Credits,
            left.MissingValues + right.MissingValues);
}

internal sealed class Materials
{
    public string? Destination { get; set; }
    public string? SystemName { get; set; }
    public int Deliveries { get; set; }
    public Dictionary<string, long> Tonnes { get; init; } = [];
    public Dictionary<string, string> Names { get; init; } = [];

    public void Include(Materials other)
    {
        Deliveries += other.Deliveries;
        Destination = other.Destination ?? Destination;
        SystemName = other.SystemName ?? SystemName;
        foreach ((string key, long quantity) in other.Tonnes)
        {
            Tonnes[key] = Tonnes.GetValueOrDefault(key) + quantity;
            Names[key] = other.Names[key];
        }
    }
}

internal sealed class Accomplishments
{
    public OperationTotals Operations { get; init; } = new();
    public Dictionary<Discovery, int> Findings { get; init; } = [];
    public List<ServiceRecord> Service { get; init; } = [];
    public Dictionary<ActionKind, Measure> Counts { get; init; } = [];
    public Dictionary<long, Materials> Projects { get; init; } = [];
    public Materials Commodities { get; init; } = new();

    private RecordSource? _lastDelivery;
    public int MaterialLines { get; set; }

    public void Record(Activity item, bool vessel = false)
    {
        if (item.Work != null)
        {
            Operations.Record(item, vessel);
            if (item.Kind == Operation)
            {
                return;
            }
        }
        if (item.FindingType is Discovery type)
        {
            Findings[type] = Findings.GetValueOrDefault(type) + 1;
            return;
        }
        if (vessel && item.Kind is Acquisition or Sale or Naming
            or Engineering or Experimental or Outfitting or ModuleChange or Destruction or Rebuy)
        {
            Service.Add(new(item.Evidence.Source, item.ShipLabel, item.Evidence.Time, item.Kind, item.Description, item.Credits, item.Modification));
        }
        // Contribution lines from a single source record are emitted together.
        int count = 1;
        if (item.Kind == Delivery)
        {
            MaterialLines++;
            count = _lastDelivery == item.Evidence.Source ? 0 : 1;
            _lastDelivery = item.Evidence.Source;
        }
        if (item.Kind == Bond && !item.OnFoot && item.Evidence.Vessel != null)
        {
            Counts[CreditedDestruction] = Counts.GetValueOrDefault(CreditedDestruction) + new Measure(1, 0, 0, 1);
        }
        Counts[item.Kind] = Counts.GetValueOrDefault(item.Kind) +
            new Measure(count, item.Quantity ?? 0, item.Credits ?? 0, item.Credits == null ? count : 0);
        if (item.Kind == Delivery && item.Commodity is string key && item.Quantity is long quantity)
        {
            Materials load = new() { Destination = item.Place, SystemName = item.SystemName, Deliveries = count };
            load.Tonnes[key] = quantity;
            load.Names[key] = item.Description ?? "Unidentified material";
            Commodities.Include(load);
            if (item.Project is long id)
            {
                Project(id).Include(load);
            }
        }
    }

    private Materials Project(long id) => Projects.TryGetValue(id, out Materials? project)
        ? project : Projects[id] = new();

    public void Include(Accomplishments other)
    {
        Operations.Include(other.Operations);
        MaterialLines += other.MaterialLines;
        Service.AddRange(other.Service);
        foreach ((ActionKind kind, Measure value) in other.Counts)
        {
            Counts[kind] = Counts.GetValueOrDefault(kind) + value;
        }
        foreach ((Discovery type, int count) in other.Findings)
        {
            Findings[type] = Findings.GetValueOrDefault(type) + count;
        }
        Commodities.Include(other.Commodities);
        foreach ((long id, Materials project) in other.Projects)
        {
            Project(id).Include(project);
        }
    }
}

internal sealed record ServiceRecord(RecordSource Source, string? Label, DateTimeOffset? Time, ActionKind Kind, string? Description, decimal? Credits, Modification? Modification);

internal sealed record PurchaseContext(RecordSource Source, long Ship, MarketSite Site, string Commodity, long Quantity, decimal? Expenditure);

internal sealed class ActivityContext
{
    public Dictionary<string, string> Ranks { get; init; } = [];
    public decimal? HighestTransaction { get; set; }
    public Dictionary<long, decimal> Progress { get; init; } = [];
    public Dictionary<string, List<PurchaseContext>> Purchases { get; init; } = [];
    public Dictionary<long, MarketSite> Markets { get; init; } = [];
    public RecordSource? EngineeringSession { get; set; }
    public Dictionary<long, Dictionary<string, Modification>> Modules { get; init; } = [];
    public bool SignalSource { get; set; }
    public Engagement? ConflictZone { get; set; }
    public bool Participated { get; set; }
    public MarketSite? Dock { get; set; }
}
