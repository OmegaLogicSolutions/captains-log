using CaptainLog.Journals;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal enum ActivityType
{
    Construction, Hauling, Commerce, Carrier, Procurement, Combat, EngineeringWork, Equipment, Milestone, Exploration, Missions, Mining, Gathering, Services
}

internal sealed class ActivityBlock(ActivityType type, Activity first)
{
    public ActivityType Type { get; private set; } = type;
    public Activity First { get; } = first;
    public List<Activity> Items { get; } = [];
    public List<Activity> Supporting { get; } = [];
    public Activity Last { get; private set; } = first;
    public Accomplishments Summary { get; } = new();

    public static List<ActivityBlock> Consolidate(Day day) => Consolidate(day, out _);

    public static List<ActivityBlock> Consolidate(Day day, out ActivityBlock? materials)
    {
        materials = null;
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
                ? destinations.GetValueOrDefault(item.Evidence.Source, item.Site?.Type == "FleetCarrier" ? ActivityType.Carrier : ActivityType.Procurement)
                : Classify(item);
            if (runs.Count == 0 || !runs[^1].Continues(type, item))
            {
                runs.Add(new(type, item));
            }
            runs[^1].Items.Add(item);
        }
        // Keep short shipboard scan pickups with the day, outside the chronological runs.
        List<ActivityBlock> primary = [];
        for (int i = 0; i < runs.Count; i++)
        {
            ActivityBlock pickup = runs[i];
            if (!pickup.IsRoutinePickup() || !(pickup.BordersFreight(runs, i, -1) || pickup.BordersFreight(runs, i, 1)))
            {
                primary.Add(pickup);
                continue;
            }
            materials ??= new(ActivityType.Gathering, pickup.First);
            foreach (Activity item in pickup.Items)
            {
                materials.Items.Add(item);
                materials.Summary.Record(item);
            }
        }
        runs = primary;
        for (int index = 0; index < runs.Count; index++)
        {
            ActivityBlock run = runs[index];
            if (!run.IsSignificant() || index > 0 && index + 1 < runs.Count &&
                run.IsIncidental(runs[index - 1], runs[index + 1]))
            {
                continue;
            }
            ActivityBlock? current = blocks.LastOrDefault();
            bool supporting = run.Type == ActivityType.Gathering && current != null && current.CanSupport(run.First);
            if (current == null || !supporting && !current.Continues(run.Type, run.First, combineHauling: true))
            {
                current = new(run.Type, run.First);
                blocks.Add(current);
            }
            else if (!supporting && current.Type != run.Type)
            {
                current.Type = ActivityType.Hauling;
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

    private static bool IsHauling(ActivityType type) =>
        type is ActivityType.Carrier or ActivityType.Construction or ActivityType.Hauling;

    private bool BordersFreight(List<ActivityBlock> runs, int index, int step)
    {
        for (int i = index + step; i >= 0 && i < runs.Count; i += step)
        {
            ActivityBlock other = runs[i];
            if (other.First.Evidence.Vessel != First.Evidence.Vessel)
            {
                return false;
            }
            if (!other.IsRoutineSurvey() && !other.IsRoutinePickup())
            {
                return IsHauling(other.Type) || other.Type is ActivityType.Commerce or ActivityType.Procurement;
            }
        }
        return false;
    }

    private bool IsRoutinePickup() =>
        Type == ActivityType.Gathering && Items.Count <= 3 && First.Evidence.Vessel != null &&
        Items.All(a => !a.OnFoot && a.Engagement == null && a.Work is
        { SignalSource: false, Resources: [{ Category: "Encoded" }] });

    private bool IsRoutineSurvey() => Type == ActivityType.Exploration &&
        Items.All(i => i.FindingType is Discovery.Surveyed or Discovery.Complete or Discovery.Detailed);

    private bool IsIncidental(ActivityBlock before, ActivityBlock after) =>
        IsRoutineSurvey() &&
        before.First.Evidence.Vessel == First.Evidence.Vessel &&
        before.Continues(after.Type, after.First, combineHauling: true);

    private bool IsSignificant()
    {
        if (!IsRoutineSurvey())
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

    private bool Continues(ActivityType next, Activity item, bool combineHauling = false) =>
        (Type == next || combineHauling && IsHauling(Type) && IsHauling(next)) && Type != ActivityType.Milestone &&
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
        MarketSale when item.Site?.Type == "FleetCarrier" || item.Suppliers?.Any(p => p.Site.Type == "FleetCarrier") == true => ActivityType.Carrier,
        MarketSale => ActivityType.Commerce,
        Participation or Bond or Bounty or CapitalBond or PlayerKill => ActivityType.Combat,
        Engineering or Experimental => ActivityType.EngineeringWork,
        Outfitting or ModuleChange => ActivityType.Equipment,
        _ => ActivityType.Milestone
    };
}
