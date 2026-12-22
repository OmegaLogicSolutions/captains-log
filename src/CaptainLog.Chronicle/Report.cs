using System.Net;
using System.Text;

namespace CaptainLog.Chronicle;

internal static class Report
{
    public const string Marker = "<!-- CaptainLog.Chronicle generated report -->";

    internal static string Anchor(CaptainLog.Journals.RecordSource source) =>
        $"event-{Convert.ToHexString(Encoding.UTF8.GetBytes(source.Filename))}-{source.LineNumber}";

    internal static string Encode(string? value) => WebUtility.HtmlEncode(value ?? "unknown");

    private static string Distance(Mileage mileage) =>
        $"{mileage.Jumps} FSD {(mileage.Jumps == 1 ? "jump" : "jumps")} · {mileage.Distance:N2} LY recorded" +
        (mileage.Missing > 0 ? $" · {mileage.Missing} distances unavailable" : "");

    private static string Summary(Totals totals) =>
        $"{Distance(totals.Travel)} · {totals.Visits} {(totals.Visits == 1 ? "visit" : "visits")} · {totals.Systems.Count} distinct {(totals.Systems.Count == 1 ? "system" : "systems")}";

    public static string Render(Career career) => Render(career, new Aliases());

    public static string Render(Career career, Aliases aliases)
    {
        Totals totals = new();
        totals.Include(career.Finalized);
        List<Entry> entries = [.. career.Entries];
        if (career.Working is Day day)
        {
            Totals daily = day.Summarize();
            totals.Include(daily);
            entries.Add(Complete(career, day, daily));
        }

        StringBuilder html = new(Marker + "\n" + """
            <!doctype html><html lang="en"><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Captain’s Log</title>
            """ + $"<link rel=\"icon\" type=\"image/png\" href=\"{Branding.DataUri(Branding.Product)}\">" + """
            <style>
            body{max-width:64rem;margin:auto;padding:4vw;background:#111b29;color:#edf4fa;font:1rem/1.6 system-ui;overflow-wrap:anywhere}
            h1,h2{color:#ffbe73}article,body>details{border-top:1px solid #486175;padding:1rem 0}
            summary,button{cursor:pointer;color:#87d9ec;font-weight:bold}
            button{background:#24364d;border:0;padding:.7rem;margin:1rem 0}
            small,li{color:#bdcedd}li{padding:.3rem}
            a{color:inherit;text-decoration:underline dotted #87d9ec;text-underline-offset:.2em}
            .celestial{margin-inline-start:clamp(.5rem,2vw,1.125rem);padding-inline-start:.85rem;border-inline-start:2px solid #486175}
            .celestial strong{color:#bfe9f4}.celestial ul{margin-block:.1rem .35rem}
            article details :is(h4,p,ul){margin-block:.25rem}article details h4{margin-top:.65rem}
            header,footer{display:flex;align-items:center;gap:1rem;flex-wrap:wrap}
            header h1{flex:1;min-width:12rem}footer{margin-top:2rem;padding-top:1rem;border-top:1px solid #486175}
            details details,details article,details div[id^="vessel-"]{margin-inline-start:clamp(.35rem,2vw,1.125rem)}
            details :is(ul,ol){padding-inline-start:1.25rem}
            @media(max-width:38rem){details details details details{margin-inline-start:.25rem}}
            </style><body>
            """);
        html.Append($"<header id=\"top\"><img width=\"64\" height=\"64\" src=\"{Branding.DataUri(Branding.Product)}\" alt=\"\">" +
            $"<h1>Captain’s Log · CMDR {Encode(career.Name)}</h1></header>");
        html.Append($"<p>Recorded history · {Encode(career.Directory)} · Available journals only</p>");
        html.Append($"<details><summary>Career statistics</summary><p>{Summary(totals)}</p>");
        OperationsReport.Summary(html, totals.Actions.Operations, career);
        ExplorationReport.Summary(html, totals.Actions, career.Exploration.Landings, career);
        ActivityReport.Summary(html, totals.Actions, career.Context, true);
        if (career.Context.Ranks.Count > 0)
        {
            html.Append("<h3>Last recorded ranks</h3>");
            foreach ((string discipline, string rank) in career.Context.Ranks)
            {
                html.Append($"<p>{Encode(discipline)} · {Encode(rank)}</p>");
            }
        }
        if (career.Context.HighestTransaction is decimal highest)
        {
            html.Append($"<p>Highest single trading transaction · {highest:N0} cr (statistics snapshot)</p>");
        }
        html.Append($"Last known location · {Aliases.Location(career.SystemName, career.Location, career.Context.Dock?.Station == career.Location ? career.Context.Dock?.Market : null)}</details>");
        html.Append("<details><summary>Vessel profiles</summary>");
        html.Append("<p>Current Fleet includes vessels without a recorded sale. Ownership may have changed.</p>");
        foreach (bool sold in new[] { false, true })
        {
            html.Append(sold ? "<details><summary>Former Vessels</summary>" : "<details open><summary>Current Fleet</summary>");
            foreach ((long id, Vessel vessel) in career.Fleet.Where(p => !p.Value.Auxiliary && p.Value.Sold == sold))
            {
                string label = vessel.Name == null ? vessel.Model : $"{vessel.Name} — {vessel.Model}";
                html.Append($"<details id=\"vessel-{id}\"><summary>{Encode(label)}{(vessel.Ident == null ? "" : " · " + Encode(vessel.Ident))}</summary>");
                ActivityReport.Lifecycle(html, vessel, totals.ShipActions.GetValueOrDefault(id));
                if (totals.ByShip.TryGetValue(id, out Mileage mileage))
                {
                    html.Append($"<p>{Distance(mileage)}</p>");
                }
                int landings = career.Exploration.ShipLandings.GetValueOrDefault(id);
                if (totals.ShipActions.TryGetValue(id, out Accomplishments? actions) || landings > 0)
                {
                    actions ??= new();
                    OperationsReport.Summary(html, actions.Operations);
                    ExplorationReport.Summary(html, actions, landings);
                    ActivityReport.Summary(html, actions, career.Context, true, true);
                }
                foreach ((long childId, Vessel child) in career.Fleet.Where(p => p.Value.Auxiliary && p.Value.Parents.Contains(id)))
                {
                    if (child.Parents.First() == id)
                    {
                        string title = child.Name == null ? child.Model : $"{child.Name} — {child.Model}";
                        html.Append($"<div id=\"vessel-{childId}\"><p><strong>{Encode(title)}</strong><br>Auxiliary vehicle</p>");
                        if (totals.ShipActions.TryGetValue(childId, out Accomplishments? service))
                        {
                            ActivityReport.Summary(html, service, career.Context, true, true);
                        }
                        html.Append("</div>");
                    }
                    else
                    {
                        html.Append($"<p>{VesselReference(career, childId, child.Label, false)}<br>Auxiliary vehicle</p>");
                    }
                }
                html.Append("</details>");
            }
            html.Append("</details>");
        }
        html.Append("""
            </details>
            """);
        Dictionary<int, StringBuilder> campaigns = CampaignReport.Render(html, career, totals.Actions, entries);
        html.Append("""
            <details open><summary>Historical chronicle</summary>
            <button id="sort">Show oldest first</button><main>
            """);
        HashSet<CaptainLog.Journals.RecordSource> legacyTargets = totals.ShipActions.Values.SelectMany(a => a.Service)
            .Where(s => s.Kind is ActionKind.Outfitting or ActionKind.ModuleChange or ActionKind.Engineering or ActionKind.Experimental or ActionKind.Rebuy)
            .Select(s => s.Source).ToHashSet();
        foreach (var (entry, index) in entries.Select((item, position) => (item, position)).OrderByDescending(pair => pair.item.Date))
        {
            if (entry.CampaignOnly && !campaigns.ContainsKey(index))
            {
                continue;
            }
            // Version 6 days written before the desktop release have no per-event service anchors.
            if (!entry.Html.StartsWith("<!--service-->", StringComparison.Ordinal))
            {
                StringBuilder links = new();
                foreach (Evidence evidence in entry.Sources.Where(e => legacyTargets.Remove(e.Source)))
                {
                    links.Append($"<span id=\"{Anchor(evidence.Source)}\"></span>");
                }
                html.Append($"<div>{links}{entry.Html}</div>");
            }
            else
            {
                html.Append(campaigns.TryGetValue(index, out StringBuilder? links)
                    ? entry.Html.Replace("<!--campaigns-->", $"<div id=\"day-{index}\">{links}</div>", StringComparison.Ordinal)
                    : entry.Html);
            }
        }
        html.Append($"</main></details><footer><img width=\"40\" src=\"{Branding.DataUri(Branding.Developer)}\" alt=\"\">" +
            "<small>Developed by Omega Logic Solutions<br>Unofficial Elite Dangerous companion. Not endorsed by Frontier Developments.</small></footer>");
        return aliases.Resolve(html.Append("""
            <script>
            const button=document.querySelector('#sort'), days=document.querySelector('main');
            function reveal(hash) {
              const profile=document.getElementById(hash.slice(1));
              if(!profile) return;
              for(let node=profile;node;node=node.parentElement) {
                if(node.tagName==='DETAILS') node.open=true;
              }
              profile.scrollIntoView();
            }
            document.addEventListener('click',e=>{
              const link=e.target.closest('a[href^="#"]');
              if(link) reveal(link.hash);
            });
            window.addEventListener('hashchange',()=>reveal(location.hash));
            reveal(location.hash);
            let newest=true;
            button.onclick=()=>{
              Array.from(days.children).reverse().forEach(day=>days.append(day));
              newest=!newest;
              button.textContent=newest?'Show oldest first':'Show newest first';
            };
            </script></body></html>
            """).ToString(), career);
    }

    internal static string VesselReference(Career career, long? ship, string? label, bool named)
    {
        if (label == null)
        {
            return "";
        }
        string text = named ? $"<i>{Encode(label)}</i>" : Encode(label);
        if (ship is long id && career.Fleet.TryGetValue(id, out Vessel? vessel) &&
            (!vessel.Auxiliary || vessel.Parents.Count > 0))
        {
            text = $"<a href=\"#vessel-{id}\">{text}</a>";
        }
        return named && !System.Text.RegularExpressions.Regex.IsMatch(label, @"^The\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)
            ? "the " + text : text;
    }

    public static Entry Complete(Career career, Day day, Totals daily)
    {
        StringBuilder html = new($"<!--service--><article><h2>{day.Date:yyyy-MM-dd}</h2><!--campaigns-->");
        if (day.Route.Count == 0 && day.Activities.Count == 0 && day.MissionNotes.Count == 0 && day.Support.Items.Count == 0)
        {
            return new Entry(day.Date, html.Append("<small><a href=\"#top\">Back to top</a></small></article>").ToString(), [], true);
        }
        IEnumerable<string> ships = day.Route.Select(t => (Id: t.Ship, t.ShipLabel))
            .Concat(day.Activities.Select(a => (Id: a.Evidence.Vessel, a.ShipLabel)))
            .Where(s => s.Id is long id && career.Fleet.GetValueOrDefault(id)?.Auxiliary == false)
            .Select(s => s.ShipLabel).OfType<string>().Distinct();
        html.Append($"<small>Vessels · {Encode(string.Join(", ", ships.DefaultIfEmpty("unconfirmed")))}</small>");
        if (day.Route.Count > 0)
        {
            html.Append($"<p>{Summary(daily)}</p>");
        }
        OperationsReport.Support(html, day.Support);
        OperationsReport.MissionContext(html, day);
        ActivityReport.Summary(html, daily.Actions, career.Context, false, daily: true, activities: day.Activities);
        List<ActivityBlock> blocks = ActivityBlock.Consolidate(day, out ActivityBlock? materials);
        if (materials != null)
        {
            html.Append("<details><summary>Materials Gathered</summary>");
            OperationsReport.Incidental(html, materials);
            html.Append("</details>");
        }
        html.Append($"<p>{Narrative(career, day, daily, blocks)}</p>");
        for (int index = 0; index < blocks.Count;)
        {
            if (blocks[index].Type == ActivityType.Procurement && blocks[index].Items.Count == 1)
            {
                index++;
                continue;
            }
            if (blocks[index].Type == ActivityType.Combat)
            {
                ActivityReport.Combat(html, career, blocks, ref index);
            }
            else
            {
                ActivityReport.Details(html, career, blocks[index++]);
            }
        }
        foreach (Travel location in day.Route.Where(t => t.Kind == "Location" && career.Exploration.Records.Values.Any(r => r.Evidence.Source == t.Source)))
        {
            html.Append($"<p id=\"{Anchor(location.Source)}\">{location.Time:yyyy-MM-dd HH:mm} UTC · {Aliases.SystemLabel(location.SystemName, location.Address)}</p>");
        }
        AppendItinerary(html, day);
        return new Entry(day.Date, html.Append("<small><a href=\"#top\">Back to top</a></small></article>").ToString(),
            day.Route.Select(t => new Evidence(t.Source, t.Time, t.Ship)).Concat(day.Activities.Select(a => a.Evidence)).Distinct()
                .OrderBy(e => e.Source.Filename, StringComparer.Ordinal).ThenBy(e => e.Source.LineNumber).ToList());
    }

    internal static string? Place(string? system, string? place)
    {
        if (place == null || system == null || place.StartsWith(system, StringComparison.OrdinalIgnoreCase))
        {
            return place ?? system;
        }
        return $"{place} in {system}";
    }

    private static void AppendItinerary(StringBuilder html, Day day)
    {
        Travel[] jumps = day.Route.Where(t => t.Kind is "FSDJump" or "CarrierJump").ToArray();
        if (jumps.Length == 0)
        {
            return;
        }
        html.Append("<details><summary>Interstellar itinerary · UTC</summary><ol>");
        foreach (Travel item in jumps)
        {
            string time = item.Time?.UtcDateTime.ToString("yyyy-MM-dd HH:mm") ?? "Time unavailable";
            string route = $"{Aliases.SystemLabel(item.Origin ?? "Unknown origin")} → {Aliases.SystemLabel(item.SystemName ?? "Unknown destination", item.Address)}";
            string mode = item.Kind == "CarrierJump" ? "Fleet carrier" :
                item.Distance is decimal value ? $"{value:N2} LY" : "distance unavailable";
            html.Append($"<li id=\"{Anchor(item.Source)}\">{time} — {route} — {mode}</li>");
        }
        html.Append("</ol></details>");
    }

    private static string Narrative(Career career, Day day, Totals daily, List<ActivityBlock> blocks)
    {
        string subject = $"CMDR {Encode(career.Name)}";
        List<string> sentences = [];
        int position = 0;
        foreach (ActivityBlock block in blocks)
        {
            DescribeRoute(career, day, position, block.First.RouteIndex, subject, sentences);
            position = block.Items[^1].RouteIndex;
            sentences.Add(ActivityNarrative.Describe(career, block));
        }
        DescribeRoute(career, day, position, day.Route.Count, subject, sentences);
        if (daily.Travel.Jumps > 1 && daily.Travel.Missing == 0)
        {
            sentences.Add($"The day’s hyperspace jumps covered {daily.Travel.Distance:N2} LY.");
        }
        return sentences.Count > 0 ? string.Join(" ", sentences) : day.Route.Count > 0 ? $"The log records travel by {subject}." : "";
    }

    private static void DescribeRoute(Career career, Day day, int from, int until, string subject, List<string> sentences)
    {
        if (from == until)
        {
            return;
        }
        Travel first = day.Route[from];
        Travel last = day.Route[until - 1];
        if (from == 0 && first.Kind == "Location")
        {
            sentences.Add($"{subject} was recorded in {Aliases.SystemLabel(first.SystemName, first.Address, narrative: true)}.");
        }
        Travel[] passages = day.Route.GetRange(from, until - from).Where(t => t.Kind is "CarrierJump" or "FSDJump").ToArray();
        int index = 0;
        while (index < passages.Length)
        {
            Travel departure = passages[index];
            if (departure.Kind == "CarrierJump")
            {
                sentences.Add($"A fleet carrier took {subject} to {Aliases.SystemLabel(departure.SystemName ?? "an unidentified system", departure.Address, narrative: true)}.");
                index++;
                continue;
            }

            int start = index++;
            while (index < passages.Length && passages[index].Kind == "FSDJump" &&
                passages[index].Ship == departure.Ship && passages[index].ShipLabel == departure.ShipLabel)
            {
                index++;
            }

            int count = index - start;
            string aboard = departure.ShipLabel is string label ? $"Aboard {VesselReference(career, departure.Ship, label, departure.Named)}, " : "";
            string jumps = count == 1 ? "one hyperspace jump" : $"{count} hyperspace jumps";
            string destination = passages[index - 1].SystemName is string end ? $", reaching {Aliases.SystemLabel(end, passages[index - 1].Address, narrative: true)}" : "";
            sentences.Add($"{aboard}{subject} made {jumps}{destination}.");
        }

        if (last.Kind == "Touchdown" && last.Place != null)
        {
            string vessel = VesselReference(career, last.Ship, last.ShipLabel, last.Named);
            string aboard = vessel.Length == 0 ? "" : $" aboard {vessel}";
            sentences.Add($"{subject} landed on {Aliases.Location(last.SystemName, last.Place, narrative: true)}{aboard}.");
        }
        else if (until == day.Route.Count && last.SystemName != null && last.Kind is not ("FSDJump" or "CarrierJump") && (day.Route.Count > 1 || sentences.Count == 0))
        {
            sentences.Add($"The last recorded position was in {Aliases.SystemLabel(last.SystemName, last.Address, narrative: true)}.");
        }
    }
}
