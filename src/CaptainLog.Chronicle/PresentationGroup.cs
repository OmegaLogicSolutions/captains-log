using static CaptainLog.Chronicle.ActivityType;

namespace CaptainLog.Chronicle;

// A transient view of one contiguous slice of a single career day.
internal sealed class PresentationGroup
{
    public IReadOnlyList<ActivityBlock> Parts { get; }
    public ActivityBlock Overview { get; }

    // Parts drive operation totals. Timeline also retains intervening observations.
    public IReadOnlyList<ActivityBlock> Timeline { get; }

    private PresentationGroup(List<ActivityBlock> parts, List<ActivityBlock> timeline)
    {
        Parts = parts;
        Timeline = timeline;
        Overview = parts.Count == 1 ? parts[0] : ActivityBlock.Combine(parts);
    }

    public static List<PresentationGroup> Create(Day day, out ActivityBlock? materials)
    {
        List<ActivityBlock> blocks = ActivityBlock.Consolidate(day, out materials);
        List<PresentationGroup> groups = [];
        int index = 0;
        while (index < blocks.Count)
        {
            int start = index;
            List<ActivityBlock> parts = [blocks[index++]];
            while (index < blocks.Count)
            {
                int next = index;
                // Only bridge observations when the same operation actually resumes.
                if (!parts[0].CanBeIncidental)
                {
                    while (next < blocks.Count && blocks[next].CanBeIncidental)
                    {
                        next++;
                    }
                }
                if (next == blocks.Count || !Compatible(parts[^1], blocks[next]))
                {
                    break;
                }
                parts.Add(blocks[next]);
                index = next + 1;
            }
            groups.Add(new(parts, blocks.GetRange(start, index - start)));
        }
        return groups;
    }

    internal static bool Compatible(ActivityBlock previous, ActivityBlock next)
    {
        if (HasBoundary(previous.Type, previous.Last, next.First))
        {
            return false;
        }
        return previous.Type == next.Type || IsHauling(previous.Type) && IsHauling(next.Type);
    }

    // Historical runs may split more finely, but must never span a presentation boundary.
    internal static bool HasBoundary(ActivityType type, Activity left, Activity right)
    {
        return type switch
        {
            Milestone => true,
            Equipment => !SameWorkshop(left, right),
            EngineeringWork => left.Modification?.Session != right.Modification?.Session ||
                left.Modification?.EngineerId != right.Modification?.EngineerId ||
                left.Modification?.Engineer != right.Modification?.Engineer ||
                left.Evidence.Vessel != right.Evidence.Vessel || DifferentSite(left, right),
            Gathering => DifferentSite(left, right) || left.Work?.SignalSource != right.Work?.SignalSource,
            Routine => left.Kind != right.Kind,
            Services => left.Work?.Kind != right.Work?.Kind,
            _ => false
        };
    }

    private static bool DifferentSite(Activity left, Activity right) =>
        left.SystemName != null && right.SystemName != null && left.SystemName != right.SystemName ||
        left.Site?.Market != null && right.Site?.Market != null && left.Site.Market != right.Site.Market ||
        left.Place != null && right.Place != null && left.Place != right.Place;

    internal static bool IsHauling(ActivityType type) => type is Carrier or Construction or Hauling;

    private static bool SameWorkshop(Activity left, Activity right)
    {
        if (left.SystemName != null && right.SystemName != null && left.SystemName != right.SystemName)
        {
            return false;
        }
        if (left.Site?.Market != null || right.Site?.Market != null)
        {
            return left.Site?.Market == right.Site?.Market;
        }
        if (left.Place == null && right.Place == null)
        {
            return left.SystemName == right.SystemName && left.Evidence.Vessel == right.Evidence.Vessel &&
                left.RouteIndex == right.RouteIndex;
        }
        return left.SystemName != null && left.SystemName == right.SystemName &&
            left.Place != null && left.Place == right.Place;
    }
}
