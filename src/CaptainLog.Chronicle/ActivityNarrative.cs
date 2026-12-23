using static CaptainLog.Chronicle.ActionKind;
using static CaptainLog.Chronicle.Report;

namespace CaptainLog.Chronicle;

internal static class ActivityNarrative
{
    public static string Describe(Career career, PresentationGroup group)
    {
        ActivityBlock block = group.Overview;
        Activity first = block.First;
        bool mixed = group.Parts.Any(p => p.First.Evidence.Vessel != first.Evidence.Vessel || p.First.ShipLabel != first.ShipLabel || p.First.OnFoot != first.OnFoot);
        string vessel = mixed ? "" : VesselReference(career, first.Evidence.Vessel, first.ShipLabel, first.Named);
        string mode = first.OnFoot ? " on foot" : vessel.Length == 0 ? "" : $" aboard {vessel}";
        if (mixed)
        {
            string[] modes = group.Parts.Select(p => ActivityReport.VesselLabel(career, p.First))
                .Where(label => label.Length > 0).Distinct()
                .Select(label => label == "On foot" ? "on foot" : $"aboard {label}").ToArray();
            mode = modes.Length == 0 ? "" : $" {string.Join(" and ", modes)}";
        }
        string subject = "The Commander";
        Dictionary<ActionKind, Measure> counts = block.Summary.Counts;
        Measure purchases = counts.GetValueOrDefault(Purchase);
        Measure sales = counts.GetValueOrDefault(MarketSale);
        Measure deliveries = counts.GetValueOrDefault(Delivery);
        string? location = group.Parts.Count > 1 ? null : Place(first.SystemName, first.Place);
        string where = location == null ? "" : $" at {Aliases.Location(first.SystemName, first.Place, first.Site?.Market, true)}";
        switch (block.Type)
        {
            case ActivityType.Missions:
            case ActivityType.Mining:
            case ActivityType.Gathering:
            case ActivityType.Services:
                return OperationsReport.Narrative(block, mode);
            case ActivityType.Exploration:
                return ExplorationReport.Overview(block, vessel);
            case ActivityType.Hauling:
                return $"{subject} delivered {deliveries.Quantity:N0} t of construction materials and conducted fleet carrier logistics{mode}.";
            case ActivityType.Construction when deliveries.Count > 0:
                string destination = string.Join(", ", block.Items.Where(a => a.Kind == Delivery)
                    .Select(a => Aliases.Location(a.SystemName, a.Place, a.Project, true)).Distinct());
                string to = destination.Length == 0 ? "" : $" to {destination}";
                return $"{subject} delivered {deliveries.Quantity:N0} t of construction materials{to}{mode} in {Count(deliveries.Count, "delivery", "deliveries")}.";
            case ActivityType.Carrier when sales.Count > 0:
                return $"{subject} sold {sales.Quantity:N0} t of commodities during fleet carrier logistics{mode}{Money(sales)}.";
            case ActivityType.Commerce when sales.Count > 0:
                return $"{subject} sold {sales.Quantity:N0} t of commodities{mode}{Money(sales)}.";
            case ActivityType.Combat:
                List<string> awards = [];
                foreach ((ActionKind kind, Measure value) in counts)
                {
                    if (kind is Participation or CreditedDestruction)
                    {
                        continue;
                    }
                    if (kind == Bond && counts.TryGetValue(CreditedDestruction, out Measure kills) && kills.Count < value.Count)
                    {
                        awards.Add(Count(value.Count, "combat bond") + Money(value));
                        awards.Add(Count(kills.Count, "credited enemy ship destruction"));
                        continue;
                    }
                    string noun = kind switch
                    {
                        Bond when counts.ContainsKey(CreditedDestruction) => "credited enemy ship destruction",
                        Bond => "combat bond",
                        CapitalBond => "capital ship bond",
                        Bounty => "bounty award",
                        _ => "confirmed PvP kill"
                    };
                    awards.Add(Count(value.Count, noun) + Money(value));
                }
                return $"{subject} recorded {string.Join(", ", awards)}{mode}{where}.";
            case ActivityType.Equipment:
                string target = vessel.Length == 0 ? "" : $" for {vessel}";
                if (block.Items.Count == 1 && first.Kind == Outfitting)
                {
                    return $"{subject} purchased {Encode(first.Description ?? "a module")}{target}.";
                }
                return $"{subject} made {Count(block.Items.Count, "outfitting change")}{mode}.";
            case ActivityType.EngineeringWork:
                return $"{subject} completed engineering work{mode}.";
            case ActivityType.CartographicIncome:
            case ActivityType.BiologicalIncome:
            case ActivityType.BountyIncome:
            case ActivityType.BondIncome:
                return $"{ActivityReport.Label(first.Kind)} · {Count(block.Items.Count, "transaction")}{Money(counts[first.Kind])}.";
            case ActivityType.Routine when block.Items.Count > 1:
                return $"{ActivityReport.Label(first.Kind)} · {block.Items.Count:N0} records{mode}.";
            case ActivityType.Routine:
            case ActivityType.Milestone:
                string detail = Encode(first.Description);
                return first.Kind switch
                {
                    Promotion => $"{subject} earned a promotion in {detail}.",
                    PowerRank => $"{subject} recorded a Powerplay standing with {detail}.",
                    Destination => $"{subject} recorded a first visit to {ActivityReport.DestinationLabel(first, true)}{mode}.",
                    GoalReward => $"{subject} received a community goal reward{Money(counts[first.Kind])}.",
                    Death => $"{subject} died{mode}.",
                    Destruction => vessel.Length == 0 ? "The ship was destroyed." : $"The loss of {vessel} was recorded.",
                    Rebuy => $"{subject} selected an insurance rebuy{Money(counts[first.Kind])}.",
                    Sale => $"{subject} sold {(vessel.Length == 0 ? "a vessel" : vessel)}.",
                    Acquisition => $"{subject} acquired {(vessel.Length == 0 ? "a vessel" : vessel)}.",
                    Naming => $"{subject} set vessel details to {detail}.",
                    _ => Encode(ActivityReport.Detail(first.Kind, first.Description, first.Credits)) + where + "."
                };
            case ActivityType.Procurement when purchases.Count == 1:
                return ActivityReport.PurchaseLine(first, mode);
            default:
                return $"{subject} purchased {purchases.Quantity:N0} t of commodities{Money(purchases)}{mode}.";
        }
    }

    private static string Money(Measure total) =>
        total.MissingValues == 0 ? $" for {total.Credits:N0} credits" : "";

    private static string Count(int count, string noun, string? plural = null) =>
        count == 1 ? $"one {noun}" : $"{count:N0} {plural ?? noun + "s"}";
}
