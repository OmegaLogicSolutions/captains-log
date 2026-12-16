using System.Net;
using System.Text;

namespace CaptainLog.Chronicle;

internal static class Report
{
    public const string Marker = "<!-- CaptainLog.Chronicle generated report -->";

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? "unknown");

    private static string Distance(Mileage mileage) =>
        $"{mileage.Jumps} FSD {(mileage.Jumps == 1 ? "jump" : "jumps")} · {mileage.Distance:N2} LY recorded" +
        (mileage.Missing > 0 ? $" · {mileage.Missing} distances unavailable" : "");

    private static string Summary(Totals totals) =>
        $"{Distance(totals.Travel)} · {totals.Visits} {(totals.Visits == 1 ? "visit" : "visits")} · {totals.Systems.Count} distinct {(totals.Systems.Count == 1 ? "system" : "systems")}";

    public static string Render(Career career)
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
            <style>
            body{max-width:64rem;margin:auto;padding:4vw;background:#111b29;color:#edf4fa;font:1rem/1.6 system-ui;overflow-wrap:anywhere}
            h1,h2{color:#ffbe73}article,body>details{border-top:1px solid #486175;padding:1rem 0}
            summary,button{cursor:pointer;color:#87d9ec;font-weight:bold}
            button{background:#24364d;border:0;padding:.7rem;margin:1rem 0}
            small,li{color:#bdcedd}li{padding:.3rem}
            </style><body>
            """);
        html.Append($"<h1>Captain’s Log · CMDR {Encode(career.Name)}</h1>");
        html.Append($"<p>Recorded history · {Encode(career.Directory)} · Available journals only</p>");
        html.Append($"<details><summary>Career statistics</summary><p>{Summary(totals)}</p>");
        html.Append($"Last known location · {Encode(Place(career.SystemName, career.Location))}</details>");
        html.Append("<details><summary>Vessel profiles</summary>");
        foreach ((long id, Vessel vessel) in career.Fleet)
        {
            string label = vessel.Name == null ? vessel.Model : $"{vessel.Name} — {vessel.Model}";
            string info = vessel.Auxiliary ? "Auxiliary vehicle" : Distance(totals.ByShip.GetValueOrDefault(id));
            html.Append($"<p><strong>{Encode(label)}</strong><br>{info}</p>");
        }
        html.Append("""
            </details><details open><summary>Historical chronicle</summary>
            <button id="sort">Show oldest first</button><main>
            """);
        foreach (Entry entry in entries.OrderByDescending(e => e.Date))
        {
            html.Append(entry.Html);
        }
        return html.Append("""
            </main></details><script>
            const button=document.querySelector('#sort'), days=document.querySelector('main');
            let newest=true;
            button.onclick=()=>{
              Array.from(days.children).reverse().forEach(day=>days.append(day));
              newest=!newest;
              button.textContent=newest?'Show oldest first':'Show newest first';
            };
            </script></body></html>
            """).ToString();
    }

    public static Entry Complete(Career career, Day day, Totals daily)
    {
        StringBuilder html = new($"<article><h2>{day.Date:yyyy-MM-dd}</h2>");
        IEnumerable<string> ships = day.Route.Select(t => t.ShipLabel).OfType<string>().Distinct();
        html.Append($"<small>Vessels · {Encode(string.Join(", ", ships.DefaultIfEmpty("unconfirmed")))}</small>");
        html.Append($"<p>{Summary(daily)}</p><p>{Encode(Narrative(career, day, daily))}</p>");
        AppendItinerary(html, day);
        return new Entry(day.Date, html.Append("</article>").ToString(),
            day.Route.Select(t => new Evidence(t.Source, t.Time, t.Ship)).ToList());
    }

    private static string? Place(string? system, string? place)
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
            string time = item.Time?.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss") ?? "Time unavailable";
            string route = $"{item.Origin ?? "Unknown origin"} → {item.SystemName ?? "Unknown destination"}";
            string mode = item.Kind == "CarrierJump" ? "Fleet carrier" :
                item.Distance is decimal value ? $"{value:N2} LY" : "distance unavailable";
            html.Append($"<li>{time} — {Encode(route)} — {mode}</li>");
        }
        html.Append("</ol></details>");
    }

    private static string Narrative(Career career, Day day, Totals daily)
    {
        Travel first = day.Route[0];
        Travel last = day.Route[^1];
        string subject = $"CMDR {career.Name}";
        List<string> sentences = [];
        if (first.Kind == "Location")
        {
            sentences.Add($"{subject} was recorded in {first.SystemName}.");
        }
        Travel[] passages = day.Route.Where(t => t.Kind is "CarrierJump" or "FSDJump").ToArray();
        int index = 0;
        while (index < passages.Length)
        {
            Travel departure = passages[index];
            if (departure.Kind == "CarrierJump")
            {
                sentences.Add($"A fleet carrier took {subject} to {departure.SystemName ?? "an unidentified system"}.");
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
            string aboard = departure.ShipLabel is string label ? $"Aboard {label}, " : "";
            string jumps = count == 1 ? "one hyperspace jump" : $"{count} hyperspace jumps";
            string destination = passages[index - 1].SystemName is string end ? $", reaching {end}" : "";
            sentences.Add($"{aboard}{subject} made {jumps}{destination}.");
        }

        if (daily.Travel.Jumps > 1 && daily.Travel.Missing == 0)
        {
            sentences.Add($"The day’s hyperspace jumps covered {daily.Travel.Distance:N2} LY.");
        }
        if (last.Kind == "Touchdown" && last.Place != null)
        {
            sentences.Add($"{subject} landed on {Place(last.SystemName, last.Place)}.");
        }
        else if (last.Kind == "Docked" && last.Place != null)
        {
            sentences.Add($"{subject} docked at {Place(last.SystemName, last.Place)}.");
        }
        else if (last.SystemName != null && last.Kind is not ("FSDJump" or "CarrierJump") && (day.Route.Count > 1 || sentences.Count == 0))
        {
            sentences.Add($"The last recorded position was in {last.SystemName}.");
        }
        return sentences.Count > 0 ? string.Join(" ", sentences) : $"The log records travel by {subject}.";
    }
}
