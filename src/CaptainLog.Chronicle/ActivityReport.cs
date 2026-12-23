using System.Text;
using System.Text.RegularExpressions;
using static CaptainLog.Chronicle.ActionKind;
using static CaptainLog.Chronicle.Report;

namespace CaptainLog.Chronicle;

internal static class ActivityReport
{
    internal static string Label(ActionKind kind) => kind switch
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
        _ => kind.ToString()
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

    private static void Combat(StringBuilder html, Career career, IReadOnlyList<ActivityBlock> blocks)
    {
        bool multiple = blocks.Count > 1;
        Activity? previous = null;
        foreach (ActivityBlock block in blocks)
        {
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

    public static void Details(StringBuilder html, Career career, PresentationGroup group)
    {
        ActivityBlock block = group.Overview;
        Activity first = block.First;
        string title = block.Type switch
        {
            ActivityType.Gathering => "Material gathering",
            ActivityType.Services => OperationsReport.Label(first.Work!.Kind),
            ActivityType.Carrier => "Fleet Carrier Logistics",
            ActivityType.Hauling => "Construction and Fleet Carrier Logistics",
            ActivityType.EngineeringWork => "Engineering",
            ActivityType.Equipment => "Outfitting",
            ActivityType.Milestone or ActivityType.Routine or ActivityType.CartographicIncome or ActivityType.BiologicalIncome
                or ActivityType.BountyIncome or ActivityType.BondIncome => Label(first.Kind),
            _ => block.Type.ToString()
        };
        string period = Period(block.First, block.Last);
        html.Append($"<details><summary>{title} · UTC · {period}</summary>");
        if (block.Type == ActivityType.Missions)
        {
            OperationsReport.Missions(html, career, group);
        }
        else if (group.Timeline.Count == group.Parts.Count)
        {
            OperationDetails(html, career, block, group.Parts);
        }
        else
        {
            foreach (ActivityBlock part in group.Timeline)
            {
                if (part.CanBeIncidental)
                {
                    foreach (Activity item in part.Items)
                    {
                        html.Append($"<p>{Observation(item)}</p>");
                    }
                    continue;
                }
                html.Append($"<p>UTC · {Period(part.First, part.Last)}</p>");
                OperationDetails(html, career, part, [part]);
            }
        }
        html.Append("</details>");
    }

    internal static string Observation(Activity item)
    {
        string label = item.Work == null ? Encode(Detail(item.Kind, item.Description, item.Credits))
            : Join(OperationsReport.Label(item.Work.Kind), item.Credits is decimal amount ? $"{amount:N0} cr" : "Amount unavailable");
        string? location = item.SystemName == null && item.Place == null ? null
            : Aliases.Location(item.SystemName, item.Place, item.Site?.Market);
        string anchor = item.Work == null ? "" : $"<span id=\"{Anchor(item.Evidence.Source)}\"></span>";
        return $"{anchor}<strong>{label}</strong> · {Join(Time(item.Evidence.Time), "UTC", location)}";
    }

    private static void OperationDetails(StringBuilder html, Career career, ActivityBlock block, IReadOnlyList<ActivityBlock> parts)
    {
        Activity first = block.First;
        if (block.Type == ActivityType.Combat)
        {
            Combat(html, career, parts);
        }
        else if (block.Type == ActivityType.Gathering)
        {
            string vessels = string.Join(", ", parts.Select(p => VesselLabel(career, p.First))
                .Where(label => label.Length > 0).Distinct());
            if (vessels.Length > 0)
            {
                html.Append($"<p>{vessels}</p>");
            }
            OperationsReport.Incidental(html, block);
        }
        else if (first.Income != null)
        {
            IncomeDetails(html, block);
        }
        else
        {
            if (block.Type == ActivityType.Equipment && (first.Place != null || first.SystemName != null || first.Site?.Market != null))
            {
                html.Append($"<p>{Aliases.Location(first.SystemName, first.Place, first.Site?.Market)}</p>");
            }
            foreach (ActivityBlock part in parts)
            {
                string timing = parts.Count > 1 ? Period(part.First, part.Last) : "";
                html.Append($"<p>{Join(VesselLabel(career, part.First), timing)}</p>");
                PartDetails(html, career, part);
            }
        }
    }

    private static string Recorded(IEnumerable<decimal?> amounts)
    {
        decimal?[] values = amounts.ToArray();
        if (values.All(v => v == null))
        {
            return "Amount unavailable";
        }
        return $"{values.Sum():N0} cr" + (values.Contains(null) ? " recorded (partial)" : "");
    }

    private static void IncomeDetails(StringBuilder html, ActivityBlock block)
    {
        foreach (var group in block.Items.GroupBy(a => new { a.Site, a.SystemName, a.Place, a.Description, a.Income!.Unit, a.Income.BrokerPercentage }))
        {
            Activity first = group.First();
            string location = Aliases.Location(first.SystemName, first.Place, first.Site?.Market);
            string? count = group.Key.Unit == null ? null : $"{group.Sum(a => a.Income!.Entries):N0} {group.Key.Unit}";
            VoucherShare[] shares = group.SelectMany(a => a.Income!.Shares ?? []).ToArray();
            bool breakdown = shares.Any(s => !string.IsNullOrWhiteSpace(s.Faction));
            string? faction = !string.IsNullOrWhiteSpace(first.Description) ? Encode(first.Description)
                : !breakdown && first.Kind is BondRedemption or BountyRedemption ? "Faction unavailable" : null;
            html.Append($"<p>{Join(location, faction)}<br>{Join(count, Recorded(group.Select(a => a.Credits)))}");
            if (group.Any(a => a.Income!.Bonus != null))
            {
                string label = first.Kind == Cartography ? "Discovery bonuses" : "Biological bonuses";
                html.Append($"<br>{label} · {Recorded(group.Select(a => a.Income!.Bonus))}");
            }
            if (group.Key.BrokerPercentage is decimal rate)
            {
                html.Append($"<br>Broker percentage · {rate:0.######}%");
            }
            if (breakdown)
            {
                AppendShares(html, shares);
            }
            html.Append("</p>");
        }
    }

    private static void AppendShares(StringBuilder html, VoucherShare[] shares)
    {
        foreach (var share in shares.GroupBy(s => s.Faction))
        {
            string name = string.IsNullOrWhiteSpace(share.Key) ? "Faction unavailable" : Encode(share.Key);
            html.Append($"<br>{name} · {Recorded(share.Select(s => s.Amount))}");
        }
    }

    internal static string VesselLabel(Career career, Activity item) => item.OnFoot ? "On foot" :
        VesselReference(career, item.Evidence.Vessel, item.ShipLabel, item.Named);

    private static void PartDetails(StringBuilder html, Career career, ActivityBlock block)
    {
        switch (block.Type)
        {
            case ActivityType.Equipment:
                Equipment(html, block.Items);
                break;
            case ActivityType.Mining:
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
                    string anchor = item.Kind is Acquisition or Sale or Naming or Destruction or Rebuy ? $" id=\"{Anchor(item.Evidence.Source)}\"" : "";
                    string description = item.Kind == Destination
                        ? Join(Label(item.Kind), DestinationLabel(item, false))
                        : Encode(Detail(item.Kind, item.Description, item.Credits));
                    string? location = item.SystemName == null && item.Place == null ? null
                        : Aliases.Location(item.SystemName, item.Place, item.Site?.Market);
                    html.Append($"<p{anchor}>{Join(description, location)}</p>");
                }
                break;
        }
    }

    private static void Equipment(StringBuilder html, List<Activity> items)
    {
        html.Append("<ul>");
        for (int start = 0; start < items.Count;)
        {
            Activity first = items[start];
            int end = start + 1;
            while (first.Module is { Repeatable: true } && end < items.Count &&
                items[end].Module == first.Module && items[end].Description == first.Description &&
                items[end].Credits == first.Credits)
            {
                end++;
            }
            int count = end - start;
            html.Append("<li>");
            for (int i = start; i < end; i++)
            {
                html.Append($"<span id=\"{Anchor(items[i].Evidence.Source)}\"></span>");
            }
            string operation = first.Kind == Outfitting ? "Purchased " : "";
            string quantity = count == 1 ? "" : $" × {count:N0}";
            string cost = first.Credits == null ? "" : $" · {first.Credits * count:N0} cr";
            html.Append($"{operation}{Encode(first.Description)}{quantity}{cost}");
            if (first.Module is { Operation: not "ModuleSwap" } module)
            {
                string[] specifications = module.Models.Split(", ").Select(ModuleSpecification).OfType<string>().ToArray();
                if (specifications.Length > 0)
                {
                    html.Append($" <small>{Encode(string.Join(" · ", specifications))}</small>");
                }
            }
            html.Append("</li>");
            start = end;
        }
        html.Append("</ul>");
    }

    private static string? ModuleSpecification(string model)
    {
        // Slot and module sizes can differ. Only an explicit rating supplies a letter.
        Match size = Regex.Match(model, @"(?:^|_)size([1-9]\d*)(?=_|;| |$)", RegexOptions.IgnoreCase);
        Match rating = Regex.Match(model, @" \(([A-Za-z])\)$");
        if (!size.Success && !rating.Success)
        {
            return null;
        }
        return Join(size.Success ? $"Size {size.Groups[1].Value}" : null,
            rating.Success ? $"Rating {rating.Groups[1].Value}" : null);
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
