using System.Text;
using static CaptainLog.Chronicle.Report;
using static CaptainLog.Chronicle.WorkKind;

namespace CaptainLog.Chronicle;

internal static class OperationsReport
{
    private static string MiningLocation(string location, bool narrative = false)
    {
        string[] parts = location.Split(" · ", 2);
        return Aliases.SystemLabel(parts[0], narrative: narrative) + (parts.Length == 2 ? $" · {Encode(parts[1])}" : "");
    }

    private static readonly WorkKind[] Lifecycle = [Accepted, Completed, Failed, Abandoned, Redirected, DepotCollection, DepotDelivery];
    private static readonly WorkKind[] Production = [Prospect, Refine, MinedSale];
    private static readonly WorkKind[] Services = [Trade, Rescue, Fines, Bounties, Broker, Contribution, Synthesis, Pledge, PowerDelivery];

    public static string Label(WorkKind kind) => kind switch
    {
        Accepted => "Missions accepted",
        Redirected => "Mission redirects",
        Completed => "Missions completed",
        Failed => "Missions failed",
        Abandoned => "Missions abandoned",
        DepotCollection => "Mission cargo collected",
        DepotDelivery => "Mission cargo delivered",
        Prospect => "Asteroids prospected",
        Refine => "Refined production",
        MinedSale => "Sales linked to refining",
        Gather => "Materials collected",
        Trade => "Material trades",
        Rescue => "Search and rescue",
        Fines => "Fines paid",
        Bounties => "Bounties paid",
        Broker => "Technology broker transactions",
        Contribution => "Engineer contributions",
        Synthesis => "Synthesis",
        Pledge => "Power pledges",
        PowerDelivery => "Powerplay deliveries",
        _ => kind.ToString()
    };

    private static string FlowName(Flow flow) => flow switch
    {
        Flow.Collected => "Collected",
        Flow.TradeReceived => "Received in trade",
        Flow.TradePaid => "Spent in trade",
        Flow.MissionReward => "Mission material rewards",
        Flow.CargoReward => "Mission commodity rewards",
        Flow.Discarded => "Discarded",
        Flow.Engineering => "Used in engineering",
        Flow.Synthesis => "Used in synthesis",
        Flow.Broker => "Used at technology brokers",
        Flow.Contribution => "Contributed to engineers",
        Flow.Purchased => "Purchased microresources",
        Flow.Refined => "Refined by commodity",
        Flow.MinedSale => "Linked sales by commodity",
        Flow.Merits => "Powerplay merits gained",
        _ => throw new ArgumentOutOfRangeException(nameof(flow))
    };

    private static string Amount(WorkKind kind, Measure measure)
    {
        string quantity = kind switch
        {
            Refine or MinedSale or DepotCollection or DepotDelivery => $"{measure.Quantity:N0} t",
            Gather => $"{measure.Quantity:N0} units",
            _ => $"{measure.Count:N0}"
        };
        string money = measure.Count == measure.MissingValues ? "" :
            $" · {measure.Credits:N0} cr{(measure.MissingValues > 0 ? " recorded" : "")}";
        return $"{Label(kind)} · {quantity}{money}";
    }

    public static void Summary(StringBuilder html, OperationTotals totals, Career? career = null)
    {
        void Measures(IEnumerable<WorkKind> kinds)
        {
            html.Append("<ul>");
            foreach (WorkKind kind in kinds.Where(totals.Counts.ContainsKey))
            {
                string text = Amount(kind, totals.Counts[kind]);
                html.Append($"<li><a href=\"#{Anchor(totals.First[kind])}\">{text}</a></li>");
            }
            html.Append("</ul>");
        }

        if (Lifecycle.Any(totals.Counts.ContainsKey) || career?.Missions.Count > 0)
        {
            html.Append("<details><summary>Missions</summary>");
            foreach (WorkKind stage in Lifecycle.Where(k => k != Redirected && totals.Counts.ContainsKey(k)))
            {
                html.Append($"<p>{Amount(stage, totals.Counts[stage])}</p>");
            }
            if (career != null)
            {
                int listed = career.Missions.Values.Count(m => m.ListedActive);
                int unresolved = career.Missions.Values.Count(m => (m.ListedActive || m.Acceptance != null) && m.Resolution == null);
                html.Append($"<p>Distinct missions observed in active lists · {listed:N0}<br>Observed without a recorded outcome · {unresolved:N0}</p>");
                if (totals.Completions.Count > 0)
                {
                    html.Append("<strong>Completed by category</strong><ul>");
                    foreach ((string name, int count) in totals.Completions.OrderBy(p => p.Key, StringComparer.Ordinal))
                    {
                        html.Append($"<li>{Encode(name)} · {count:N0}</li>");
                    }
                    html.Append("</ul>");
                }
                Breakdown(html, totals.Resources, true, Flow.MissionReward, Flow.CargoReward);
            }
            html.Append("</details>");
        }
        if (Production.Any(totals.Counts.ContainsKey))
        {
            html.Append("<details><summary>Mining</summary>");
            Measures(Production);
            if (totals.Counts.ContainsKey(MinedSale))
            {
                html.Append("<p>Linked sales are included in market sales. Amounts are gross proceeds.</p>");
            }
            Breakdown(html, totals.Resources, true, Flow.Refined, Flow.MinedSale);
            if (totals.Locations.Count > 0)
            {
                html.Append("<details><summary>Recorded locations</summary><ul>");
                foreach (var pair in totals.Locations.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    html.Append($"<li><a href=\"#{Anchor(pair.Value)}\">{MiningLocation(pair.Key)}</a></li>");
                }
                html.Append("</ul></details>");
            }
            html.Append("</details>");
        }
        if (career == null)
        {
            return;
        }
        Flow[] materials = [Flow.Collected, Flow.TradeReceived, Flow.TradePaid, Flow.Purchased, Flow.Discarded,
            Flow.Engineering, Flow.Contribution, Flow.Synthesis, Flow.Broker];
        if (totals.Resources.Items.Any(i => materials.Contains(i.Flow)))
        {
            html.Append("<details><summary>Materials</summary>");
            Measures([Gather, Trade]);
            Breakdown(html, totals.Resources, true, materials);
            html.Append("</details>");
        }
        if (Services.Any(k => k != Trade && totals.Counts.ContainsKey(k)) || totals.Resources.Items.Any(r => r.Flow == Flow.Merits))
        {
            html.Append("<details><summary>Services and other activities</summary>");
            Measures(Services.Where(k => k != Trade));
            Breakdown(html, totals.Resources, true, Flow.Merits);
            html.Append("</details>");
        }
    }

    public static void MissionContext(StringBuilder html, Day day)
    {
        Activity[] redirects = day.Activities.Where(i => i.Work?.Kind == Redirected).ToArray();
        if (redirects.Length == 0 && day.MissionNotes.Count == 0)
        {
            return;
        }
        html.Append("<details><summary>Mission context</summary><ul>");
        foreach (Activity item in redirects)
        {
            MissionRow(html, item);
        }
        foreach (var group in day.MissionNotes.GroupBy(n => n))
        {
            MissionNote note = group.Key;
            string title = Encode(note.Title);
            if (note.Acceptance is Evidence evidence)
            {
                title = $"<a href=\"#{Anchor(evidence.Source)}\">{title}</a>";
            }
            string occurrences = group.Count() > 1 ? $" × {group.Count():N0}" : "";
            html.Append($"<li>{title} — {Encode(note.Activity)}{occurrences}</li>");
        }
        html.Append("</ul></details>");
    }

    public static void Support(StringBuilder html, ResourceTotals resources)
    {
        if (resources.Items.Count != 0)
        {
            html.Append("<details><summary>Supporting transactions</summary>");
            Breakdown(html, resources, false, Flow.Engineering, Flow.Discarded, Flow.Purchased, Flow.Merits);
            html.Append("</details>");
        }
    }

    private static void Breakdown(StringBuilder html, ResourceTotals resources, bool collapsible, params Flow[] flows)
    {
        foreach (Flow flow in flows)
        {
            foreach (var group in resources.Items.Where(i => i.Flow == flow).GroupBy(i => i.Category))
            {
                string units = flow is Flow.Refined or Flow.MinedSale or Flow.CargoReward ? " t" : "";
                string category = flow is Flow.Refined or Flow.MinedSale or Flow.CargoReward or Flow.Merits ? "" : $" · {Encode(group.Key)}";
                string title = $"{FlowName(flow)}{category} · {group.Sum(r => r.Quantity):N0}{units}";
                html.Append(collapsible ? $"<details><summary>{title}</summary><ul>" : $"<h4>{title}</h4><ul>");
                foreach (Resource row in group.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
                {
                    html.Append($"<li>{Encode(row.Name)} · {row.Quantity:N0}{units}</li>");
                }
                html.Append(collapsible ? "</ul></details>" : "</ul>");
            }
        }
    }

    private static string Phrases(List<string> phrases) => phrases.Count switch
    {
        0 => "",
        1 => phrases[0],
        _ => string.Join(", ", phrases.SkipLast(1)) + " and " + phrases[^1]
    };

    public static string Narrative(ActivityBlock block, string mode)
    {
        OperationTotals totals = block.Summary.Operations;
        switch (block.Type)
        {
            case ActivityType.Missions:
                return MissionNarrative(block);
            case ActivityType.Mining:
                List<string> actions = [];
                if (totals.Counts.TryGetValue(Prospect, out Measure prospects))
                {
                    actions.Add($"prospected {prospects.Count:N0} {(prospects.Count == 1 ? "asteroid" : "asteroids")}");
                }
                if (totals.Counts.TryGetValue(Refine, out Measure refined))
                {
                    Resource[] cargo = totals.Resources.Items.Where(r => r.Flow == Flow.Refined).ToArray();
                    string what = cargo.Length <= 2 ? Phrases(cargo.Select(r => $"{r.Quantity:N0} t of {Encode(r.Name)}").ToList())
                        : $"{refined.Quantity:N0} t of commodities";
                    actions.Add($"refined {what}");
                }
                string where = totals.Locations.Count == 1 ? $" in {MiningLocation(totals.Locations.Keys.Single(), true)}" : "";
                return $"The Commander {Phrases(actions)}{where}{mode}.";
            case ActivityType.Gathering:
                long units = totals.Counts[Gather].Quantity;
                return $"The Commander collected {units:N0} {(units == 1 ? "unit" : "units")} of materials.";
            default:
                WorkKind kind = block.First.Work!.Kind;
                Measure measure = totals.Counts[kind];
                string money = measure.MissingValues == 0 ? $" · {measure.Credits:N0} cr" : "";
                string verb = kind switch
                {
                    Trade => $"made {measure.Count:N0} material {(measure.Count == 1 ? "trade" : "trades")}",
                    Fines => "paid fines",
                    Bounties => "paid bounties",
                    Rescue => "turned in recovered items to search and rescue",
                    Broker => "visited a technology broker",
                    Contribution => "made contributions to engineers",
                    Synthesis => "synthesized supplies",
                    Pledge => block.First.Description == null ? "made a Powerplay pledge" : $"pledged to {Encode(block.First.Description)}",
                    PowerDelivery => "delivered Powerplay supplies",
                    _ => $"recorded {Label(block.First.Work!.Kind)}"
                };
                return $"The Commander {verb}{money}.";
        }
    }

    private static string MissionNarrative(ActivityBlock block)
    {
        List<string> phrases = [];
        foreach (var group in block.Items.Where(i => i.Work != null).GroupBy(i => i.Work!.Kind))
        {
            if (group.Key is DepotCollection or DepotDelivery)
            {
                phrases.Add($"{(group.Key == DepotDelivery ? "delivered" : "collected")} {group.Sum(a => a.Quantity):N0} t of mission cargo");
                continue;
            }
            if (group.Key == Redirected && block.Items.Any(i => i.Work?.Kind != Redirected))
            {
                continue;
            }
            string verb = group.Key switch
            {
                Failed => "failed",
                Abandoned => "abandoned",
                Accepted => "accepted",
                Completed => "completed",
                _ => "received new instructions for"
            };
            string? category = group.Select(a => a.Work!.Category).Distinct().Count() == 1 ? group.First().Work!.Category : null;
            string type = category switch
            {
                null or "Other" => "",
                "Donations" => "donation ",
                "Settlement and on-foot operations" => "settlement or on-foot ",
                _ => category.ToLowerInvariant() + " "
            };
            string? issuer = group.Select(a => a.Work!.Faction).Distinct().Count() == 1 ? group.First().Work!.Faction : null;
            string faction = issuer == null ? "" : $" for {Encode(issuer)}";
            phrases.Add($"{verb} {group.Count():N0} {type}{(group.Count() == 1 ? "mission" : "missions")}{faction}");
        }
        return $"The Commander {Phrases(phrases)}.";
    }

    private static void AnchorKind(StringBuilder html, OperationTotals totals, WorkKind kind)
    {
        if (totals.First.TryGetValue(kind, out var source))
        {
            html.Append($"<span id=\"{Anchor(source)}\"></span>");
        }
    }

    public static void Incidental(StringBuilder html, ActivityBlock block)
    {
        OperationTotals totals = block.Summary.Operations;
        if (totals.Counts.ContainsKey(Gather))
        {
            IEnumerable<Activity> pickups = block.Type == ActivityType.Gathering ? block.Items : block.Supporting;
            string[] places = pickups.Where(a => a.SystemName != null || a.Place != null).Select(a => Aliases.Location(a.SystemName, a.Place, a.Site?.Market)).Distinct().ToArray();
            if (places.Length > 0)
            {
                html.Append($"<p>Collected at {string.Join(", ", places)}</p>");
            }
        }
        // A merged daily section can receive links to any of the former pickup runs.
        if (block.Type == ActivityType.Gathering)
        {
            foreach (var source in block.Items.Select(a => a.Evidence.Source).Distinct())
            {
                html.Append($"<span id=\"{Anchor(source)}\"></span>");
            }
        }
        else
        {
            AnchorKind(html, totals, Gather);
        }
        AnchorKind(html, totals, MinedSale);
        Breakdown(html, totals.Resources, false, Flow.Collected, Flow.MinedSale);
    }

    public static void Missions(StringBuilder html, Career career, PresentationGroup group)
    {
        OperationTotals totals = group.Overview.Summary.Operations;
        HashSet<CaptainLog.Journals.RecordSource> exactMatches = group.Overview.Items
            .Where(a => a.Suppliers is [PurchaseContext source] && source.Quantity == a.Quantity)
            .Select(a => a.Suppliers![0].Source).ToHashSet();
        html.Append("<p>");
        html.Append(string.Join(" · ", totals.Counts.Select(pair => Amount(pair.Key, pair.Value))));
        html.Append("</p><h4>Mission details</h4>");
        string? previous = null;
        foreach (ActivityBlock part in group.Timeline)
        {
            foreach (Activity item in part.Items)
            {
                string? location = item.SystemName == null && item.Place == null ? null
                    : Aliases.Location(item.SystemName, item.Place, item.Site?.Market);
                string context = string.Join(" · ", new[] { ActivityReport.VesselLabel(career, item), location }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                if (previous != context)
                {
                    if (previous != null)
                    {
                        html.Append("</ol>");
                    }
                    html.Append($"<p>{context}</p><ol>");
                    previous = context;
                }
                if (part.CanBeIncidental)
                {
                    html.Append($"<li>{ActivityReport.Observation(item)}</li>");
                }
                else if (item.Kind == ActionKind.Purchase)
                {
                    string evidence = exactMatches.Contains(item.Evidence.Source)
                        ? "Matching commodity and quantity." : "Commodity matches the delivery operation.";
                    html.Append($"<li>{ActivityReport.PurchaseLine(item, "")} Possible mission supply. {evidence}</li>");
                }
                else
                {
                    MissionRow(html, item);
                }
            }
        }
        html.Append("</ol>");
    }

    public static void Details(StringBuilder html, ActivityBlock block)
    {
        OperationTotals totals = block.Summary.Operations;
        if (block.Type == ActivityType.Mining)
        {
            foreach (string location in totals.Locations.Keys)
            {
                html.Append($"<strong>{MiningLocation(location)}</strong>");
            }
            foreach (WorkKind kind in new[] { Prospect, Refine })
            {
                if (totals.Counts.TryGetValue(kind, out Measure measure))
                {
                    AnchorKind(html, totals, kind);
                    html.Append($"<p>{Amount(kind, measure)}</p>");
                }
            }
            string[] minerals = block.Items.SelectMany(i => i.Work!.Minerals ?? []).Distinct().Order(StringComparer.Ordinal).ToArray();
            if (minerals.Length > 0)
            {
                html.Append($"<p>Prospecting results · {Encode(string.Join(", ", minerals))}</p>");
            }
            foreach (var group in block.Items.Where(i => i.Work!.Kind == Prospect && i.Description != null).GroupBy(i => i.Description))
            {
                html.Append($"<p>{Encode(group.Key)} · {group.Count():N0}</p>");
            }
            Breakdown(html, totals.Resources, false, Flow.Refined);
            Incidental(html, block);
            return;
        }

        WorkKind service = block.First.Work!.Kind;
        AnchorKind(html, totals, service);
        html.Append($"<p>{Amount(service, totals.Counts[service])}</p>");
        foreach (var group in block.Items.Where(i => !string.IsNullOrWhiteSpace(i.Description))
            .GroupBy(i => new { i.Description, i.SystemName, i.Place, i.Site }))
        {
            string units = group.Any(i => i.Quantity != null) ? $" · {group.Sum(i => i.Quantity):N0}" : "";
            string? location = Place(group.Key.SystemName, group.Key.Place);
            html.Append($"<p>{Encode(group.Key.Description)}{units}{(location == null ? "" : " · " + Aliases.Location(group.Key.SystemName, group.Key.Place, group.Key.Site?.Market))}</p>");
        }
        Breakdown(html, totals.Resources, false, Flow.TradePaid, Flow.TradeReceived, Flow.Synthesis, Flow.Contribution, Flow.Broker);
    }

    private static void MissionRow(StringBuilder html, Activity item)
    {
        Work work = item.Work!;
        string stage = work.Kind switch
        {
            DepotCollection => "Cargo collected",
            DepotDelivery => "Cargo delivered",
            _ => work.Kind.ToString()
        };
        string? title = item.Description ?? work.Category;
        if (work.AfterResolution)
        {
            stage += " after recorded mission outcome";
        }
        if (work.OriginalObjective is string original && title != original)
        {
            title = work.Kind is DepotCollection or DepotDelivery ? $"{title} · {original}" : $"{original} · Later instructions · {title}";
        }
        string? credits = item.Credits == null ? null : $"{item.Credits:N0} cr";
        string? tonnes = item.Quantity == null ? null : $"{item.Quantity:N0} t";
        List<string> fields = new[] { stage, title, work.Faction }.OfType<string>().Select(Encode).ToList();
        if (work.DestinationLocation is MissionDestination destination)
        {
            if (destination.SystemName != null)
            {
                fields.Add(Aliases.SystemLabel(destination.SystemName, destination.Address));
            }
            if (destination.Station != null)
            {
                fields.Add(Aliases.Station(destination.Market, destination.Station));
            }
            if (destination.Settlement != null)
            {
                fields.Add(Encode(destination.Settlement));
            }
        }
        fields.AddRange(new[] { tonnes, credits }.OfType<string>().Select(Encode));
        if (item.Evidence.Time is DateTimeOffset observed)
        {
            fields.Insert(0, $"{observed.UtcDateTime:HH:mm} UTC");
        }
        html.Append($"<li id=\"{Anchor(item.Evidence.Source)}\">{string.Join(" · ", fields)}");
        if (work.PriorAcceptance is Evidence accepted)
        {
            string time = accepted.Time?.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'") ?? "time unavailable";
            html.Append($" · <a href=\"#{Anchor(accepted.Source)}\">Accepted {time}</a>");
        }
        foreach (Resource reward in work.Resources ?? [])
        {
            html.Append($"<br>{FlowName(reward.Flow)} · {Encode(reward.Category)} · {Encode(reward.Name)} × {reward.Quantity:N0}");
        }
        html.Append("</li>");
    }
}
