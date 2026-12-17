using System.Text;
using static CaptainLog.Chronicle.Report;

namespace CaptainLog.Chronicle;

internal static class ExplorationReport
{
    private static string Label(Discovery? type) => type switch
    {
        Discovery.Surveyed => "Systems surveyed",
        Discovery.Complete => "Systems fully surveyed",
        Discovery.Uncharted => "Previously uncharted systems",
        Discovery.MappedAll => "Systems with every eligible body mapped",
        Discovery.LandedAll => "Systems with landings on every landable body",
        Discovery.WalkedAll => "Systems with every landable body visited on foot",
        Discovery.FirstAll => "Systems with first footfall on every landable body",
        Discovery.Discovered => "Celestial bodies discovered",
        Discovery.Mapped => "Other mappings",
        Discovery.FirstMapped => "First mappings",
        Discovery.FirstFootfall => "First footfalls",
        Discovery.Detailed => "Detailed scans",
        Discovery.Earthlike => "Earth-like worlds",
        Discovery.Water => "Water worlds",
        Discovery.Ammonia => "Ammonia worlds",
        Discovery.BlackHole => "Black holes",
        Discovery.WolfRayet => "Wolf-Rayet stars",
        Discovery.Analysis => "Completed biological analyses",
        Discovery.Support => "Auxiliary support",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static readonly Discovery[] Categories =
        [Discovery.Water, Discovery.Ammonia, Discovery.Earthlike, Discovery.BlackHole, Discovery.WolfRayet];

    private static readonly Discovery[] Coverage =
        [Discovery.MappedAll, Discovery.LandedAll, Discovery.WalkedAll, Discovery.FirstAll];

    private static string Singular(Discovery type) => type switch
    {
        Discovery.Earthlike => "Earth-like world",
        Discovery.Water => "Water world",
        Discovery.Ammonia => "Ammonia world",
        Discovery.BlackHole => "Black hole",
        Discovery.WolfRayet => "Wolf-Rayet star",
        Discovery.FirstMapped => "First mapping",
        Discovery.Mapped => "Mapped",
        Discovery.FirstFootfall => "First footfall",
        _ => Label(type)
    };

    private static string Count(int count, string singular, string? plural = null) =>
        count == 1 ? $"one {singular}" : $"{count:N0} {plural ?? singular + "s"}";

    private static string Series(List<string> phrases) => phrases.Count switch
    {
        0 => "",
        1 => phrases[0],
        2 => $"{phrases[0]} and {phrases[1]}",
        _ => $"{string.Join(", ", phrases.SkipLast(1))}, and {phrases[^1]}"
    };

    private static int PartialSurveys(List<Activity> items)
    {
        // A completion can refer to a survey begun in an earlier block.
        HashSet<string?> finished = items.Where(a => a.FindingType == Discovery.Complete)
            .Select(a => a.SystemName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return items.Count(a => a.FindingType == Discovery.Surveyed && !finished.Contains(a.SystemName));
    }

    public static string Overview(ActivityBlock block, string vessel)
    {
        List<Activity> items = block.Items;
        Dictionary<Discovery, int> counts = block.Summary.Findings;
        int Total(Discovery type) => counts.GetValueOrDefault(type);
        List<string> survey = [];
        int complete = Total(Discovery.Complete);
        int started = PartialSurveys(items);
        if (complete > 0)
        {
            survey.Add($"fully surveyed {Count(complete, "system")}");
        }
        if (started > 0)
        {
            survey.Add($"began surveying {Count(started, complete > 0 ? "other system" : "system")}");
        }
        void Include(List<string> phrases, Discovery type, string verb, string noun, string? plural = null)
        {
            if (Total(type) > 0)
            {
                phrases.Add($"{verb} {Count(Total(type), noun, plural)}");
            }
        }
        Include(survey, Discovery.Detailed, "conducted", "detailed celestial scan");
        Include(survey, Discovery.Uncharted, "found", "previously uncharted system");
        Include(survey, Discovery.Discovered, "discovered", "celestial body", "celestial bodies");
        List<string> encounters = Categories.Where(c => Total(c) > 0)
            .Select(c => Count(Total(c), c is Discovery.Earthlike or Discovery.WolfRayet ? Singular(c) : Singular(c).ToLowerInvariant())).ToList();
        if (encounters.Count > 0)
        {
            survey.Add($"encountered {Series(encounters)}");
        }

        List<string> surface = [];
        int first = Total(Discovery.FirstMapped);
        int mapped = first + Total(Discovery.Mapped);
        if (mapped > 0)
        {
            string qualifier = first == 0 ? "" : first == mapped ? " for the first time" : $", including {Count(first, "first mapping")}";
            surface.Add($"mapped {Count(mapped, "celestial body", "celestial bodies")}{qualifier}");
        }
        Include(surface, Discovery.FirstFootfall, "achieved first footfall on", "world");
        Include(surface, Discovery.Analysis, "completed", "biological analysis", "biological analyses");
        Include(surface, Discovery.MappedAll, "mapped every eligible body in", "system");
        Include(surface, Discovery.LandedAll, "landed on every landable body in", "system");
        Include(surface, Discovery.WalkedAll, "visited every landable body on foot in", "system");
        Include(surface, Discovery.FirstAll, "achieved first footfall on every landable body in", "system");

        string lead = vessel.Length == 0 ? "The Commander" : $"Aboard {vessel}, the Commander";
        if (survey.Count == 0 || surface.Count == 0)
        {
            return $"{lead} {Series(survey.Count == 0 ? surface : survey)}.";
        }
        return $"{lead} {Series(survey)}. They {Series(surface)}.";
    }

    public static void Details(StringBuilder html, ActivityBlock block)
    {
        Dictionary<Discovery, int> totals = block.Summary.Findings;
        List<string> ordinary = [];
        int partial = PartialSurveys(block.Items);
        if (partial > 0)
        {
            ordinary.Add($"Surveys begun without recorded completion · {partial:N0}");
        }
        foreach (Discovery type in new[] { Discovery.Complete, Discovery.Detailed, Discovery.Discovered })
        {
            if (totals.TryGetValue(type, out int count))
            {
                ordinary.Add($"{Label(type)} · {count:N0}");
            }
        }
        if (ordinary.Count > 0)
        {
            html.Append($"<p>{string.Join(" | ", ordinary)}</p>");
        }
        foreach (var system in block.Items.GroupBy(a => a.SystemName, StringComparer.OrdinalIgnoreCase))
        {
            if (!system.Any(a => a.Place != null || a.FindingType == Discovery.Uncharted ||
                a.FindingType == Discovery.Analysis || Coverage.Contains(a.FindingType!.Value)))
            {
                continue;
            }
            html.Append($"<h4>{Encode(system.Key)}</h4>");
            if (system.Any(a => a.FindingType == Discovery.Uncharted))
            {
                html.Append("<p>Previously uncharted system</p>");
            }
            foreach (Activity award in system.Where(a => Coverage.Contains(a.FindingType!.Value)))
            {
                html.Append($"<p>{CoverageDescription(award.FindingType!.Value)}</p>");
            }
            foreach (var body in system.Where(a => a.Place != null || a.FindingType == Discovery.Analysis)
                .GroupBy(a => a.Place, StringComparer.OrdinalIgnoreCase))
            {
                BodyDetails(html, body);
            }
        }
    }

    private static string CoverageDescription(Discovery type) => type switch
    {
        Discovery.MappedAll => "Mapped every eligible body",
        Discovery.LandedAll => "Landed on every landable body",
        Discovery.WalkedAll => "Visited every landable body on foot",
        Discovery.FirstAll => "Achieved first footfall on every landable body",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static void BodyDetails(StringBuilder html, IGrouping<string?, Activity> body)
    {
        string[] support = body.Where(a => a.FindingType == Discovery.Support).Select(a => Encode(a.Description)).Distinct().ToArray();
        string suffix = support.Length == 0 ? "" : $" — Supported by {string.Join(", ", support)}";
        html.Append($"<p><strong>{Encode(body.Key ?? "Unidentified body")}{suffix}</strong></p>");
        Activity[] findings = body.Where(a => a.FindingType is not (Discovery.Support or Discovery.Analysis)).ToArray();
        if (findings.Length > 0)
        {
            html.Append("<ul>");
            foreach (Activity item in findings)
            {
                Discovery type = item.FindingType!.Value;
                string anchor = Categories.Contains(type) ? $" id=\"{Anchor(item.Evidence.Source)}\"" : "";
                html.Append($"<li{anchor}>{Singular(type)}</li>");
            }
            html.Append("</ul>");
        }
        Activity[] specimens = body.Where(a => a.FindingType == Discovery.Analysis).ToArray();
        if (specimens.Length > 0)
        {
            html.Append("<strong>Biological analyses</strong><ul>");
            foreach (Activity specimen in specimens)
            {
                html.Append($"<li>{Encode(specimen.Description)}</li>");
            }
            html.Append("</ul>");
        }
    }

    public static void Summary(StringBuilder html, Accomplishments actions, int landings, Career? career = null)
    {
        ExplorationLog? log = career?.Exploration;
        Dictionary<Discovery, int> totals = actions.Findings;
        StringBuilder rows = new();
        StringBuilder sections = new();
        void Row(string label, int count)
        {
            if (count > 0)
            {
                rows.Append($"<li>{label} · {count:N0}</li>");
            }
        }
        void Statistic(Discovery type) => Row(Label(type), totals.GetValueOrDefault(type));
        void Section(string title)
        {
            if (rows.Length > 0)
            {
                sections.Append($"<h4>{title}</h4><ul>{rows}</ul>");
                rows.Clear();
            }
        }
        IEnumerable<BodyFacts> bodies = log?.Systems.Values.SelectMany(s => s.Bodies.Values) ?? [];
        Statistic(Discovery.Surveyed);
        Statistic(Discovery.Complete);
        Statistic(Discovery.Uncharted);
        Statistic(Discovery.Discovered);
        Row("Unique celestial bodies scanned", bodies.Count(b => (b & (BodyFacts.Planet | BodyFacts.Star)) != 0));
        Statistic(Discovery.Detailed);
        Section("Surveying and discovery");

        Row("Bodies mapped", totals.GetValueOrDefault(Discovery.FirstMapped) + totals.GetValueOrDefault(Discovery.Mapped));
        Statistic(Discovery.FirstMapped);
        Row("Planetary landings", landings);
        Row("Unique bodies landed upon", bodies.Count(b => b.HasFlag(BodyFacts.Landed)));
        Statistic(Discovery.FirstFootfall);
        Section("Mapping and surface exploration");

        Statistic(Discovery.Analysis);
        Row("Distinct biological species", log?.Species.Count ?? 0);
        Section("Exobiology");

        foreach (Discovery category in Categories)
        {
            if (log == null)
            {
                Statistic(category);
            }
            else
            {
                CategoryIndex(rows, category, log);
            }
        }
        Section("Noteworthy celestial bodies");
        foreach (Discovery type in Coverage)
        {
            Statistic(type);
        }
        Section("System-wide accomplishments");

        foreach (ActionKind kind in new[] { ActionKind.Cartography, ActionKind.Biology })
        {
            if (actions.Counts.TryGetValue(kind, out Measure sales) && sales.MissingValues < sales.Count)
            {
                string label = kind == ActionKind.Cartography ? "Cartographic" : "Biological";
                rows.Append($"<li>{label} data earnings · {sales.Credits:N0} cr{(sales.MissingValues == 0 ? "" : " (partial)")}</li>");
            }
        }
        Section("Exploration earnings");
        if (career != null)
        {
            Records(rows, career);
            Section("Personal exploration records");
        }
        if (sections.Length > 0)
        {
            html.Append($"<details><summary>Exploration</summary>{sections}</details>");
        }
    }

    private static void CategoryIndex(StringBuilder rows, Discovery category, ExplorationLog log)
    {
        Encounter[] encounters = log.Encounters.Where(e => e.Category == category)
            .OrderBy(e => e.SystemName, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Body, StringComparer.OrdinalIgnoreCase).ToArray();
        if (encounters.Length == 0)
        {
            return;
        }
        rows.Append($"<li><details><summary>{Label(category)} · {encounters.Length:N0}</summary><ul>");
        foreach (Encounter encounter in encounters)
        {
            rows.Append($"<li><a href=\"#{Anchor(encounter.Source)}\">{Encode(encounter.SystemName)} — {Encode(encounter.Body)}</a></li>");
        }
        rows.Append("</ul></details></li>");
    }

    private static void Records(StringBuilder rows, Career career)
    {
        string[] order = ["Furthest from Sol", "Longest hyperspace jump", "Highest above plane", "Lowest below plane"];
        foreach (string title in order)
        {
            if (!career.Exploration.Records.TryGetValue(title, out PersonalRecord? record))
            {
                continue;
            }
            string link = Anchor(record.Evidence.Source);
            string vessel = VesselReference(career, record.Evidence.Vessel, record.Label, record.Named);
            string time = record.Evidence.Time?.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'") ?? "Time unavailable";
            rows.Append($"<li>{title} · <a href=\"#{link}\">{record.Value:N2} LY · {Encode(record.SystemName)} · {time}</a> {vessel}</li>");
        }
    }
}
