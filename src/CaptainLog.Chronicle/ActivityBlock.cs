using CaptainLog.Journals;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal enum ActivityType
{
    Construction, Commerce, Carrier, Procurement, Combat, EngineeringWork, Equipment, Milestone, Exploration, Missions, Mining, Gathering, Services
}

internal sealed class ActivityBlock(ActivityType type, Activity first)
{
    public ActivityType Type { get; } = type;
    public Activity First { get; } = first;
    public List<Activity> Items { get; } = [];
    public List<Activity> Supporting { get; } = [];
    public Activity Last { get; private set; } = first;
    public Accomplishments Summary { get; } = new();

    public static List<ActivityBlock> Consolidate(Day day)
    {
        Dictionary<RecordSource, ActivityType> destinations = [];
        foreach (Activity item in day.Activities)
        {
            foreach (PurchaseContext source in item.Suppliers ?? [])
            {
                destinations[source.Source] = Classify(item);
            }
        }

        List<ActivityBlock> blocks = [];
        // Determine survey significance before allowing a scan to split another operation.
        List<ActivityBlock> runs = [];
        foreach (Activity item in day.Activities.Where(a => a.Work?.Kind != WorkKind.Redirected))
        {
            ActivityType type = item.Kind == Purchase
                ? destinations.GetValueOrDefault(item.Evidence.Source, ActivityType.Procurement)
                : Classify(item);
            if (runs.Count == 0 || !runs[^1].Continues(type, item))
            {
                runs.Add(new(type, item));
            }
            runs[^1].Items.Add(item);
        }
        foreach (ActivityBlock run in runs.Where(r => r.IsSignificant()))
        {
            ActivityBlock? current = blocks.LastOrDefault();
            bool supporting = run.Type == ActivityType.Gathering && current != null && current.CanSupport(run.First);
            if (current == null || !supporting && !current.Continues(run.Type, run.First))
            {
                current = new(run.Type, run.First);
                blocks.Add(current);
            }
            foreach (Activity item in run.Items)
            {
                (supporting ? current.Supporting : current.Items).Add(item);
                current.Summary.Record(item);
                current.Last = item;
            }
        }
        return blocks;
    }

    private bool IsSignificant()
    {
        if (Type != ActivityType.Exploration || Items.Any(i => i.FindingType is not
            (Discovery.Surveyed or Discovery.Complete or Discovery.Detailed)))
        {
            return true;
        }
        // Presentation threshold only. A series of completed systems or a deep survey
        // of a single system can stand on its own without mapping or landing.
        return Items.Count(i => i.FindingType == Discovery.Complete) >= 3 ||
            Items.Count(i => i.FindingType == Discovery.Detailed) >= 10;
    }

    private bool CanSupport(Activity pickup)
    {
        if (Last.RouteIndex != pickup.RouteIndex || Last.SystemName != pickup.SystemName ||
            First.Evidence.Vessel != pickup.Evidence.Vessel || First.ShipLabel != pickup.ShipLabel ||
            Type != ActivityType.Exploration && First.OnFoot != pickup.OnFoot)
        {
            return false;
        }
        return Type switch
        {
            ActivityType.Combat => First.Engagement == pickup.Engagement && (First.Engagement != null || First.Place == pickup.Place),
            ActivityType.Exploration => Last.Place != null && Last.Place == pickup.Place,
            ActivityType.Mining => First.Place == pickup.Place,
            _ => false
        };
    }

    private bool Continues(ActivityType next, Activity item) =>
        Type == next && Type != ActivityType.Milestone &&
        First.Evidence.Vessel == item.Evidence.Vessel && First.ShipLabel == item.ShipLabel &&
        First.Modification?.Session == item.Modification?.Session &&
        (First.Kind != Operation || First.RouteIndex == item.RouteIndex) &&
        First.OnFoot == item.OnFoot && First.Engagement == item.Engagement &&
        (Type != ActivityType.Services || First.Work?.Kind == item.Work?.Kind && First.SystemName == item.SystemName) &&
        (Type is not (ActivityType.Combat or ActivityType.Mining or ActivityType.Gathering) || First.SystemName == item.SystemName && First.Place == item.Place);

    private static ActivityType Classify(Activity item) => item.Kind switch
    {
        Operation => item.Work!.Kind switch
        {
            WorkKind.Accepted or WorkKind.Redirected or WorkKind.Completed or WorkKind.Failed or WorkKind.Abandoned
                or WorkKind.DepotCollection or WorkKind.DepotDelivery => ActivityType.Missions,
            WorkKind.Prospect or WorkKind.Refine => ActivityType.Mining,
            WorkKind.Gather => ActivityType.Gathering,
            _ => ActivityType.Services
        },
        Finding => ActivityType.Exploration,
        Delivery => ActivityType.Construction,
        MarketSale when item.Site?.Type == "FleetCarrier" => ActivityType.Carrier,
        MarketSale => ActivityType.Commerce,
        Participation or Bond or Bounty or CapitalBond or PlayerKill => ActivityType.Combat,
        Engineering or Experimental => ActivityType.EngineeringWork,
        Outfitting or ModuleChange => ActivityType.Equipment,
        _ => ActivityType.Milestone
    };
}
