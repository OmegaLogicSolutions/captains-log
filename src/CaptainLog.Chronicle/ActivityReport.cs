using System.Text;
using static CaptainLog.Chronicle.ActionKind;
using static CaptainLog.Chronicle.Report;

namespace CaptainLog.Chronicle;

internal static class ActivityReport
{
    private static string Label(ActionKind kind) => kind switch
    {
        Destination => "Notable destination",
        Biology => "Biological data earnings",
        Cartography => "Cartographic data earnings",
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
        Outfitting => "Outfitting purchase",
        Purchase => "Purchased",
        MarketSale => "Sold",
        Delivery => "Construction deliveries",
        Bond => "Combat bonds earned",
        CapitalBond => "Capital ship bonds earned",
        Bounty => "Bounties earned",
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

    private static string Amount(ActionKind kind, Measure value, bool compact = false)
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
        if (compact)
        {
            string suffix = value.Count == 1 ? "" : "s";
            string? description = kind switch
            {
                Acquisition => $"vessel{suffix} acquired",
                Sale => $"vessel{suffix} sold",
                Promotion => $"promotion{suffix}",
                Destruction => $"ship{suffix} destroyed",
                Death => $"Commander death{suffix}",
                Rebuy => $"insurance rebuy{suffix}",
                Engineering => $"completed engineering grade{suffix}",
                Experimental => $"experimental effect{suffix} applied",
                GoalReward => $"Community Goal reward{suffix}",
                CreditedDestruction => $"credited enemy ship destruction{suffix}",
                Bond => $"combat bond{suffix} earned",
                CapitalBond => $"capital ship bond{suffix} earned",
                Bounty => value.Count == 1 ? "bounty earned" : "bounties earned",
                BountyRedemption => $"bounty redemption{suffix}",
                BondRedemption => $"combat bond redemption{suffix}",
                Participation => $"conflict zone engagement{suffix}",
                Delivery => $"construction materials across {Deliveries(value.Count)}",
                _ => null
            };
            if (description != null)
            {
                return $"{count} {description}{money}";
            }
        }
        return kind == Delivery
            ? $"{label} · {count}{money} · {Deliveries(value.Count)}"
            : $"{label} · {count}{money}";
    }

    public static void Summary(StringBuilder html, Accomplishments totals, ActivityContext context, bool projects, bool profile = false, bool construction = false, bool daily = false, IEnumerable<Activity>? activities = null)
    {
        if (totals.Counts.Count == 0 || daily && totals.Counts.Keys.All(k => k == Purchase))
        {
            return;
        }
        html.Append("<ul>");
        foreach ((ActionKind kind, Measure value) in totals.Counts)
        {
            if (kind == MarketSale && activities != null)
            {
                foreach (var group in activities.Where(a => a.Kind == MarketSale).GroupBy(a => a.Site?.Type == "FleetCarrier"))
                {
                    string destination = group.Key ? "fleet carriers" : "other markets";
                    string proceeds = group.Any(a => a.Credits != null)
                        ? $" · gross proceeds {group.Sum(a => a.Credits):N0} cr" +
                          (group.Any(a => a.Credits == null) ? " recorded (partial)" : "") : "";
                    html.Append($"<li>Commodity sales to {destination} · {group.Sum(a => a.Quantity):N0} t{proceeds}</li>");
                }
                continue;
            }
            if (daily && kind == Purchase)
            {
                continue;
            }
            if (projects && kind is Biology or Cartography or Naming or ModuleChange)
            {
                continue;
            }
            if (profile && kind is Acquisition or Sale or Destruction)
            {
                continue;
            }
            if (projects && kind == Outfitting)
            {
                if (value.MissingValues < value.Count)
                {
                    html.Append($"<li>{value.Credits:N0} cr spent on modules{(value.MissingValues > 0 ? " (partial)" : "")}</li>");
                }
                continue;
            }
            html.Append($"<li>{Amount(kind, value, projects || construction)}</li>");
        }
        html.Append("</ul>");
        if (projects && totals.Commodities.Tonnes.Count > 0)
        {
            Construction(html, context, totals.Projects);
        }
        ServiceRecord[] service = totals.Service.Where(i => i.Kind is Engineering or Experimental or Naming or Rebuy or Outfitting or ModuleChange).ToArray();
        if (service.Length > 0)
        {
            html.Append("<details><summary>Service history · UTC</summary><ol>");
            for (int index = 0; index < service.Length; index++)
            {
                ServiceRecord item = service[index];
                if (item.Modification is Modification first)
                {
                    List<Modification> sequence = [first];
                    while (index + 1 < service.Length && service[index + 1].Modification is Modification next && SameWork(first, next))
                    {
                        sequence.Add(next);
                        index++;
                    }
                    string period = ServiceLink(item);
                    if (item.Source != service[index].Source)
                    {
                        period += "–" + ServiceLink(service[index]);
                    }
                    html.Append($"<li>{period} — {Encode(Describe(sequence, false))}</li>");
                    continue;
                }
                string time = ServiceLink(item);
                string? description = item.Description;
                html.Append($"<li>{time} — {Encode(Detail(item.Kind, description, item.Credits))}</li>");
            }
            html.Append("</ol></details>");
        }
    }

    private static string ServiceLink(ServiceRecord item) =>
        $"<a href=\"#{Anchor(item.Source)}\">{Time(item.Time)}</a>";

    public static void Lifecycle(StringBuilder html, Vessel vessel, Accomplishments? actions)
    {
        List<ServiceRecord> history = actions?.Service ?? [];
        string Link(ServiceRecord item) => $"<a href=\"#{Anchor(item.Source)}\">{Time(item.Time)}{(item.Time == null ? "" : " UTC")}</a>";
        if (vessel.FormerNames.Count > 0)
        {
            List<string> names = [];
            foreach (string name in vessel.FormerNames)
            {
                ServiceRecord? naming = history.FirstOrDefault(i => i.Kind == Naming && i.Label == name);
                names.Add(naming == null ? Encode(name) : $"<a href=\"#{Anchor(naming.Source)}\">{Encode(name)}</a>");
            }
            html.Append($"<p>Formerly known as {string.Join(", ", names)}.</p>");
        }
        foreach (ServiceRecord item in history.Where(i => i.Kind is Acquisition or Sale && i.Time != null).DistinctBy(i => i.Kind))
        {
            html.Append($"<p>{(item.Kind == Acquisition ? "Acquired" : "Sold")} · {Link(item)}</p>");
        }
        int losses = history.Count(i => i.Kind == Destruction);
        if (losses == 0)
        {
            if (history.Count > 0)
            {
                html.Append("<p>No recorded losses</p>");
            }
            return;
        }
        html.Append($"<details><summary>Destructions · {losses}</summary><ol>");
        for (int index = 0; index < history.Count; index++)
        {
            if (history[index].Kind != Destruction)
            {
                continue;
            }
            ServiceRecord? rebuy = history.Skip(index + 1).FirstOrDefault(i => i.Kind is Rebuy or Destruction);
            string cost = rebuy is { Kind: Rebuy, Credits: decimal credits } ? $" · insurance rebuy {credits:N0} cr" : "";
            html.Append($"<li>{Link(history[index])}{cost}</li>");
        }
        html.Append("</ol></details>");
    }

    private static void Construction(StringBuilder html, ActivityContext context, Dictionary<long, Materials> projects)
    {
        html.Append("<details><summary>Construction by System and Project</summary>");
        foreach (var system in projects.GroupBy(p => p.Value.SystemName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            int deliveries = system.Sum(p => p.Value.Deliveries);
            long tonnes = system.Sum(p => p.Value.Tonnes.Values.Sum());
            html.Append($"<details><summary>{Aliases.SystemLabel(system.Key)} — {tonnes:N0} t across {Deliveries(deliveries)}</summary>");
            foreach ((long id, Materials project) in system.OrderBy(p => p.Value.Destination, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Key))
            {
                string name = project.Destination ?? $"Project {id}";
                html.Append($"<details><summary>{Aliases.Station(id, name)}{Progress(context, id)}</summary>" +
                    $"<p>{project.Tonnes.Values.Sum():N0} t · {Deliveries(project.Deliveries)}<br>{Manifest(project, true)}</p></details>");
            }
            html.Append("</details>");
        }
        html.Append("</details>");
    }

    internal static string Deliveries(int count) => $"{count:N0} {(count == 1 ? "delivery" : "deliveries")}";

    private static void Project(StringBuilder html, ActivityContext context, long id, Materials materials)
    {
        string project = Aliases.Location(materials.SystemName, materials.Destination ?? $"Project {id}", id);
        string units = materials.Deliveries == 1 ? "delivery" : "deliveries";
        html.Append($"<p><strong>{project}</strong>{Progress(context, id)}<br>" +
            $"{materials.Deliveries:N0} {units} · {materials.Tonnes.Values.Sum():N0} t<br>{Manifest(materials)}</p>");
    }

    private static string Progress(ActivityContext context, long? project) =>
        project is long id && context.Progress.TryGetValue(id, out decimal progress)
            ? $" · last observed project progress {progress:0%}" : "";

    internal static string Manifest(Materials materials, bool alphabetical = false)
    {
        IEnumerable<string> keys = materials.Tonnes.Keys;
        if (alphabetical)
        {
            keys = keys.OrderBy(key => materials.Names[key], StringComparer.OrdinalIgnoreCase);
        }
        return string.Join("<br>", keys.Select(key => Encode($"{materials.Tonnes[key]:N0} t of {materials.Names[key]}")));
    }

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
            key.Replace('_', ' '), "(?<=[a-z])(?=[A-Z0-9])", " ")
    };

    private static bool SameWork(Modification first, Modification next) =>
        first.Instance == next.Instance && first.Session == next.Session &&
        first.Engineer == next.Engineer && first.EngineerId == next.EngineerId;

    private static string Describe(List<Modification> sequence, bool showSlot)
    {
        Modification first = sequence[0];
        long?[] grades = sequence.Where(m => m.Effect == null && m.Grade != null).Select(m => m.Grade).ToArray();
        string? grade = grades.Length switch
        {
            0 => null,
            1 => $"Grade {grades[0]}",
            _ => $"Grade {grades[0]} → {grades[^1]}"
        };
        string effects = string.Join(", ", sequence.Select(m => m.Effect).OfType<string>());
        string blueprint = BlueprintName(first.Blueprint) ?? "Engineering";
        string slot = showSlot && first.Slot != null ? $" ({BlueprintName(first.Slot)})" : "";
        return Join(blueprint + slot, grade, effects, first.Engineer);
    }

    private static void EngineeringDetails(StringBuilder html, ActivityBlock block)
    {
        List<List<Modification>> runs = [];
        foreach (Activity item in block.Items)
        {
            Modification current = item.Modification!;
            if (runs.Count == 0 || !SameWork(runs[^1][0], current))
            {
                runs.Add([]);
            }
            runs[^1].Add(current);
        }
        html.Append("<ul>");
        int position = 0;
        foreach (List<Modification> run in runs)
        {
            bool distinguish = runs.Any(r => r[0].Blueprint == run[0].Blueprint && r[0].Slot != run[0].Slot);
            html.Append("<li>");
            foreach (Modification modification in run)
            {
                html.Append($"<span id=\"{Anchor(block.Items[position++].Evidence.Source)}\"></span>");
            }
            html.Append($"{Encode(Describe(run, distinguish))}</li>");
        }
        html.Append("</ul>");
    }

    private static string Period(Activity first, Activity last)
    {
        string start = Time(first.Evidence.Time);
        string end = Time(last.Evidence.Time);
        return start == end ? start : $"{start}–{(start[..10] == end[..10] ? end[11..] : end)}";
    }

    public static void Combat(StringBuilder html, Career career, List<ActivityBlock> blocks, ref int index)
    {
        ActivityBlock final = blocks.Skip(index).TakeWhile(b => b.Type == ActivityType.Combat).Last();
        html.Append($"<details><summary>Combat · UTC · {Period(blocks[index].First, final.Last)}</summary>");
        bool multiple = blocks[index] != final;
        Activity? previous = null;
        while (index < blocks.Count && blocks[index].Type == ActivityType.Combat)
        {
            ActivityBlock block = blocks[index++];
            Activity first = block.First;
            if (previous == null || previous.Evidence.Vessel != first.Evidence.Vessel || previous.ShipLabel != first.ShipLabel ||
                previous.OnFoot != first.OnFoot || previous.SystemName != first.SystemName)
            {
                string mode = first.OnFoot ? "On foot" : VesselReference(career, first.Evidence.Vessel, first.ShipLabel, first.Named);
                html.Append($"<h4>{Join(mode, Aliases.SystemLabel(first.SystemName))}</h4>");
            }
            previous = first;
            string period = Period(block.First, block.Last);
            List<string> results = [];
            foreach ((ActionKind kind, Measure value) in block.Summary.Counts)
            {
                if (kind is Participation or CreditedDestruction)
                {
                    continue;
                }
                string label = kind == Bond && block.Summary.Counts.ContainsKey(CreditedDestruction)
                    ? $"{value.Count} enemy {(value.Count == 1 ? "ship" : "ships")} destroyed" : $"{Label(kind)} · {value.Count}";
                results.Add(value.MissingValues == value.Count ? label : $"{label} · {value.Credits:N0} cr");
            }
            string timing = multiple ? $"<strong>UTC · {period}</strong> — " : "";
            html.Append($"<p>{timing}{Join(Aliases.Station(first.Site?.Market, first.Place), string.Join(", ", results))}");
            foreach (var pair in block.Items.Where(a => a.Support != null || a.Opponent != null)
                .Select(a => (a.Support, a.Opponent)).Distinct())
            {
                html.Append($"<br>Supporting {Encode(pair.Support)} against {Encode(pair.Opponent)}");
            }
            html.Append("</p>");
            OperationsReport.Incidental(html, block);
        }
        html.Append("</details>");
    }

    internal static string DestinationLabel(Activity item, bool narrative)
    {
        if (item.Description == Destinations.Anchorage)
        {
            return Aliases.Station(item.Site?.Market, item.Description);
        }
        return item.SystemName == item.Description
            ? Aliases.SystemLabel(item.SystemName, narrative: narrative) : Encode(item.Description);
    }

    public static void Details(StringBuilder html, Career career, ActivityBlock block)
    {
        Activity first = block.First;
        string title = block.Type switch
        {
            ActivityType.Gathering => "Material gathering",
            ActivityType.Services => OperationsReport.Label(first.Work!.Kind),
            ActivityType.Carrier => "Fleet Carrier Logistics",
            ActivityType.Hauling => "Construction and Fleet Carrier Logistics",
            ActivityType.EngineeringWork => "Engineering",
            ActivityType.Equipment => "Outfitting",
            ActivityType.Milestone => Label(first.Kind),
            _ => block.Type.ToString()
        };
        string period = Period(block.First, block.Last);
        string vessel = VesselReference(career, first.Evidence.Vessel, first.ShipLabel, first.Named);
        html.Append($"<details><summary>{title} · UTC · {period}</summary><p>{(first.OnFoot ? "On foot" : vessel)}</p>");
        switch (block.Type)
        {
            case ActivityType.Missions:
            case ActivityType.Mining:
            case ActivityType.Gathering:
            case ActivityType.Services:
                OperationsReport.Details(html, block);
                break;
            case ActivityType.Exploration:
                ExplorationReport.Details(html, block);
                OperationsReport.Incidental(html, block);
                break;
            case ActivityType.Procurement:
            case ActivityType.Construction:
            case ActivityType.Commerce:
            case ActivityType.Hauling:
            case ActivityType.Carrier:
                Freight(html, block, career.Context);
                OperationsReport.Incidental(html, block);
                break;
            case ActivityType.EngineeringWork:
                EngineeringDetails(html, block);
                break;
            default:
                foreach (Activity item in block.Items)
                {
                    string anchor = item.Kind is Acquisition or Sale or Naming or Destruction or Rebuy or Outfitting or ModuleChange ? $" id=\"{Anchor(item.Evidence.Source)}\"" : "";
                    string description = item.Kind == Destination
                        ? Join(Label(item.Kind), DestinationLabel(item, false))
                        : Encode(Detail(item.Kind, item.Description, item.Credits));
                    string? location = item.SystemName == null && item.Place == null ? null
                        : Aliases.Location(item.SystemName, item.Place, item.Site?.Market);
                    html.Append($"<p{anchor}>{Join(description, location)}</p>");
                }
                break;
        }
        html.Append("</details>");
    }

    private static void Freight(StringBuilder html, ActivityBlock block, ActivityContext context)
    {
        Summary(html, block.Summary, context, false, construction: block.Type is ActivityType.Construction or ActivityType.Hauling, daily: true);
        IEnumerable<MarketSite> suppliers = block.Items.Where(a => a.Kind == Purchase).Select(a => a.Site!)
            .Concat(block.Items.SelectMany(a => a.Suppliers ?? []).Select(p => p.Site));
        string[] locations = suppliers.Select(s => Aliases.Location(s.SystemName, s.Station, s.Market)).Distinct().ToArray();
        bool combined = block.Type == ActivityType.Hauling;
        if (combined)
        {
            html.Append("<h4>Construction</h4>");
        }
        if (!combined && block.Type != ActivityType.Carrier && locations.Length > 0 && block.Items.Any(a => a.Kind != Purchase))
        {
            html.Append($"<p>Suppliers · {string.Join(", ", locations)}</p>");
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
        if (combined)
        {
            html.Append("<h4>Fleet Carrier Logistics</h4>");
            if (block.Items.Any(a => a.Kind == MarketSale))
            {
                Transactions(html, block, block.Items.Where(a => a.Kind == MarketSale));
            }
            else
            {
                html.Append("<p>Carrier purchases are included in procurement below.</p>");
            }
            if (block.Items.Any(a => a.Kind == Purchase))
            {
                html.Append("<h4>Procurement</h4>");
                Transactions(html, block, block.Items.Where(a => a.Kind == Purchase));
            }
            return;
        }
        Transactions(html, block, block.Items.Where(a => a.Kind is Purchase or MarketSale));
    }

    private static void Transactions(StringBuilder html, ActivityBlock block, IEnumerable<Activity> transactions)
    {
        foreach (var market in transactions
            .GroupBy(a => new
            {
                a.Kind,
                a.Site,
                Sources = block.Type is ActivityType.Carrier or ActivityType.Hauling && a.Suppliers != null
                    ? string.Join(", ", a.Suppliers.Select(p => p.Site).Distinct().Select(MarketLabel)) : ""
            }))
        {
            MarketSite site = market.Key.Site!;
            string place = MarketLabel(site);
            if (market.Key.Kind == Purchase)
            {
                string cost = market.Any(a => a.Credits != null) ? $" for {market.Sum(a => a.Credits):N0} cr" +
                    (market.Any(a => a.Credits == null) ? " recorded (partial)" : "") : "";
                html.Append($"<p>Purchased {market.Sum(a => a.Quantity):N0} t of commodities{cost} at {place}.</p><ul>");
                foreach (var commodity in market.GroupBy(a => a.Commodity))
                {
                    html.Append($"<li>{Encode(Commodities(commodity))}</li>");
                }
                html.Append("</ul>");
                continue;
            }
            string from = market.Key.Sources.Length == 0 ? "" : $"Purchases at {market.Key.Sources} → ";
            html.Append($"<p>{from}Sold at {place} · {Encode(Commodities(market))}</p>");
        }
    }

    private static string MarketLabel(MarketSite site) =>
        (site.Type == "FleetCarrier" ? "fleet carrier " : "") + Aliases.Location(site.SystemName, site.Station, site.Market);

    internal static string PurchaseLine(Activity item, string mode)
    {
        string? location = item.Site == null ? null : Aliases.Location(item.Site.SystemName, item.Site.Station, item.Site.Market, true);
        string cost = item.Credits == null ? "" : $" for {item.Credits:N0} cr";
        string where = location == null ? "" : $" at {location}";
        return $"Purchased {Encode(Commodities([item]))}{cost}{where}{mode}. <small>Procurement · UTC · {Time(item.Evidence.Time)}</small>";
    }

    private static string Commodities(IEnumerable<Activity> rows) =>
        string.Join(", ", rows.GroupBy(a => a.Commodity).Select(g =>
            $"{g.Sum(a => a.Quantity):N0} t of {g.First().Description ?? "unidentified material"}"));
}
