using System.Text;
using static CaptainLog.Chronicle.ActionKind;
using static CaptainLog.Chronicle.Report;

namespace CaptainLog.Chronicle;

internal static class ActivityReport
{
    private static string Label(ActionKind kind) => kind switch
    {
        Promotion => "Promotion",
        PowerRank => "Power rank recorded",
        GoalReward => "Community goal reward",
        Acquisition => "Vessel acquired",
        Sale => "Vessel sold",
        Naming => "Name or registration set",
        Engineering => "Completed engineering grades",
        Experimental => "Experimental effects",
        CreditedDestruction => "Credited enemy ship destructions",
        ModuleChange => "Module change",
        Outfitting => "Module purchased",
        Purchase => "Purchased",
        MarketSale => "Sold",
        Delivery => "Construction deliveries",
        Bond => "Combat bond",
        CapitalBond => "Capital ship bond",
        Bounty => "Bounty award",
        BondRedemption => "Combat bonds redeemed",
        BountyRedemption => "Bounties redeemed",
        Participation => "Conflict zone participation",
        PlayerKill => "Confirmed PvP kill",
        Death => "Commander death",
        Destruction => "Ship destroyed",
        Rebuy => "Insurance rebuy",
        FighterLoss => "Fighter destroyed",
        SrvLoss => "SRV destroyed",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static string Amount(ActionKind kind, Measure value)
    {
        string count = kind is Purchase or MarketSale or Delivery ? $"{value.Quantity:N0} t" : $"{value.Count:N0}";
        string money = value.MissingValues == value.Count ? "" :
            $" · {value.Credits:N0} cr" + (value.MissingValues > 0 ? " recorded (partial)" : "");
        string label = kind switch
        {
            Purchase => "Purchased · expenditure",
            MarketSale => "Sold · gross proceeds",
            _ => Label(kind)
        };
        string units = kind == Delivery ? (value.Count == 1 ? "delivery" : "deliveries")
            : (value.Count == 1 ? "transaction" : "transactions");
        return kind is Purchase or MarketSale or Delivery
            ? $"{label} · {count}{money} · {value.Count:N0} {units}"
            : $"{label} · {count}{money}";
    }

    public static void Summary(StringBuilder html, Accomplishments totals, ActivityContext context, bool projects)
    {
        if (totals.Counts.Count == 0)
        {
            return;
        }
        html.Append("<ul>");
        foreach ((ActionKind kind, Measure value) in totals.Counts)
        {
            string lines = kind == Delivery ? $" · {totals.MaterialLines:N0} material lines" : "";
            html.Append($"<li>{Amount(kind, value)}{lines}</li>");
        }
        html.Append("</ul>");
        if (projects && totals.Commodities.Tonnes.Count > 0)
        {
            html.Append($"<details><summary>Construction by material and project</summary><p>{Encode(Manifest(totals.Commodities))}</p>");
            foreach ((long id, Materials materials) in totals.Projects)
            {
                Project(html, context, id, materials);
            }
            html.Append("</details>");
        }
        if (totals.Service.Count > 0)
        {
            html.Append("<details><summary>Service history · UTC</summary><ol>");
            foreach (ServiceRecord item in totals.Service)
            {
                html.Append($"<li>{Time(item.Time)} — {Encode(Detail(item.Kind, item.Modification == null ? item.Description : Describe(item.Modification, item.Kind), item.Credits))}</li>");
            }
            html.Append("</ol></details>");
        }
    }

    private static void Project(StringBuilder html, ActivityContext context, long id, Materials materials)
    {
        string project = Place(materials.SystemName, materials.Destination) ?? $"Project {id}";
        string units = materials.Deliveries == 1 ? "delivery" : "deliveries";
        html.Append($"<p><strong>{Encode(project)}</strong>{Progress(context, id)}<br>" +
            $"{materials.Deliveries:N0} {units} · {materials.Tonnes.Values.Sum():N0} t<br>{Encode(Manifest(materials))}</p>");
    }

    private static string Progress(ActivityContext context, long? project) =>
        project is long id && context.Progress.TryGetValue(id, out decimal progress)
            ? $" · last observed project progress {progress:0.##%}" : "";

    public static string Manifest(Materials materials) => string.Join(", ",
        materials.Tonnes.Select(pair => $"{pair.Value:N0} t of {materials.Names[pair.Key]}"));

    public static string Detail(ActionKind kind, string? description, decimal? credits) =>
        Join(Label(kind), description, credits is decimal value ? $"{value:N0} cr" : null);

    private static string Time(DateTimeOffset? time) =>
        time?.UtcDateTime.ToString("yyyy-MM-dd HH:mm") ?? "Time unavailable";

    private static string Join(params string?[] fields) =>
        string.Join(" · ", fields.Where(s => !string.IsNullOrWhiteSpace(s)));

    private static string? BlueprintName(string? key) => key switch
    {
        "PowerDistributor_PriorityEngines" => "Power Distributor — Engine Focused",
        "PowerDistributor_PrioritySystems" => "Power Distributor — System Focused",
        "PowerDistributor_PriorityWeapons" => "Power Distributor — Weapon Focused",
        _ => key == null ? null : System.Text.RegularExpressions.Regex.Replace(
            key.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ")
    };

    private static string Describe(Modification mod, ActionKind kind)
    {
        string? blueprint = BlueprintName(mod.Blueprint);
        string? module = mod.Module?.Trim('$', ';').Replace('_', ' ');
        return Join(module, mod.Slot, blueprint, kind == Experimental ? mod.Effect : $"Grade {mod.Grade}", mod.Engineer);
    }

    public static string EngineeringSummary(IEnumerable<Activity> items)
    {
        List<string> modifications = [];
        foreach (var group in items.GroupBy(a => new { a.Modification!.Instance, a.Modification.Engineer, a.Modification.EngineerId }))
        {
            Modification last = group.Last().Modification!;
            long?[] grades = group.Where(a => a.Kind == Engineering).Select(a => a.Modification!.Grade).ToArray();
            string? grade = grades.Length == 0 ? null : $"Grade {string.Join(" → ", grades)}";
            string effects = string.Join(", ", group.Where(a => a.Kind == Experimental).Select(a => a.Modification!.Effect));
            modifications.Add(Join(last.Module?.Trim('$', ';').Replace('_', ' '), last.Slot,
                BlueprintName(last.Blueprint), grade, effects, last.Engineer));
        }
        return string.Join(". ", modifications);
    }

    public static void Details(StringBuilder html, Career career, ActivityBlock block)
    {
        Activity first = block.First;
        string title = block.Type switch
        {
            ActivityType.Carrier => "Fleet Carrier Logistics",
            ActivityType.EngineeringWork => "Engineering",
            ActivityType.Equipment => "Outfitting",
            ActivityType.Milestone => Label(first.Kind),
            _ => block.Type.ToString()
        };
        string start = Time(first.Evidence.Time);
        string end = Time(block.Items[^1].Evidence.Time);
        string period = start == end ? start : $"{start}–{(start[..10] == end[..10] ? end[11..] : end)}";
        string vessel = VesselReference(career, first.Evidence.Vessel, first.ShipLabel, false);
        html.Append($"<details><summary>{title} · UTC · {period}</summary><p>{(first.OnFoot ? "On foot" : vessel)}</p>");
        switch (block.Type)
        {
            case ActivityType.Procurement:
            case ActivityType.Construction:
            case ActivityType.Commerce:
            case ActivityType.Carrier:
                Freight(html, block, career.Context);
                break;
            case ActivityType.Combat:
                html.Append($"<p>{Encode(Place(first.SystemName, first.Place))}</p>");
                foreach (var pair in block.Items.Where(a => a.Support != null || a.Opponent != null)
                    .Select(a => (a.Support, a.Opponent)).Distinct())
                {
                    html.Append($"<p>Supporting {Encode(pair.Support)} against {Encode(pair.Opponent)}</p>");
                }
                Summary(html, block.Summary, career.Context, false);
                break;
            case ActivityType.EngineeringWork:
                html.Append($"<p>{Encode(EngineeringSummary(block.Items))}</p>");
                break;
            default:
                foreach (Activity item in block.Items)
                {
                    html.Append($"<p>{Encode(Join(Detail(item.Kind, item.Description, item.Credits), Place(item.SystemName, item.Place)))}</p>");
                }
                break;
        }
        html.Append("</details>");
    }

    private static void Freight(StringBuilder html, ActivityBlock block, ActivityContext context)
    {
        Summary(html, block.Summary, context, false);
        IEnumerable<MarketSite> suppliers = block.Items.Where(a => a.Kind == Purchase).Select(a => a.Site!)
            .Concat(block.Items.SelectMany(a => a.Suppliers ?? []).Select(p => p.Site));
        string[] locations = suppliers.Select(s => Place(s.SystemName, s.Station) ??
            (s.Market == null ? null : $"Market {s.Market}")).OfType<string>().Distinct().ToArray();
        if (locations.Length > 0 && block.Items.Any(a => a.Kind != Purchase))
        {
            html.Append($"<p>Suppliers · {Encode(string.Join(", ", locations))}</p>");
        }
        foreach ((long id, Materials project) in block.Summary.Projects)
        {
            Project(html, context, id, project);
        }
        Activity[] unknown = block.Items.Where(a => a.Kind == Delivery && a.Project == null).ToArray();
        if (unknown.Length > 0)
        {
            html.Append($"<p>Unidentified projects · {Encode(Commodities(unknown))}</p>");
        }
        foreach (var market in block.Items.Where(a => a.Kind is Purchase or MarketSale)
            .GroupBy(a => new { a.Kind, a.Site }))
        {
            MarketSite site = market.Key.Site!;
            string place = Place(site.SystemName, site.Station) ?? (site.Market == null ? "an unidentified market" : $"Market {site.Market}");
            string label = market.Key.Kind == Purchase ? "Purchased" : "Sold";
            string trips = block.Type == ActivityType.Carrier && market.Key.Kind == MarketSale
                ? $" · {market.Count():N0} {(market.Count() == 1 ? "delivery" : "deliveries")}" : "";
            html.Append($"<p>{label} at {Encode(place)} · {Encode(Commodities(market))}{trips}</p>");
        }
    }

    private static string Commodities(IEnumerable<Activity> rows) =>
        string.Join(", ", rows.GroupBy(a => a.Commodity).Select(g =>
            $"{g.Sum(a => a.Quantity):N0} t of {g.First().Description ?? "unidentified material"}"));
}
