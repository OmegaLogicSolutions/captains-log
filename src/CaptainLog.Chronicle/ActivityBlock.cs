using CaptainLog.Journals;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal enum ActivityType
{
    Construction, Commerce, Carrier, Procurement, Combat, EngineeringWork, Equipment, Milestone, Exploration
}

internal sealed class ActivityBlock(ActivityType type, Activity first)
{
    public ActivityType Type { get; } = type;
    public Activity First { get; } = first;
    public List<Activity> Items { get; } = [];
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
        ActivityBlock? current = null;
        foreach (Activity item in day.Activities)
        {
            ActivityType type = item.Kind == Purchase
                ? destinations.GetValueOrDefault(item.Evidence.Source, ActivityType.Procurement)
                : Classify(item);
            if (current == null || !current.Continues(type, item))
            {
                current = new(type, item);
                blocks.Add(current);
            }
            current.Items.Add(item);
            current.Summary.Record(item);
        }
        return blocks;
    }

    private bool Continues(ActivityType next, Activity item) =>
        Type == next && Type != ActivityType.Milestone &&
        First.Evidence.Vessel == item.Evidence.Vessel && First.ShipLabel == item.ShipLabel &&
        First.Modification?.Session == item.Modification?.Session &&
        First.OnFoot == item.OnFoot && First.Engagement == item.Engagement &&
        (Type != ActivityType.Combat || First.SystemName == item.SystemName && First.Place == item.Place);

    private static ActivityType Classify(Activity item) => item.Kind switch
    {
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
