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

    public static string Overview(ActivityBlock block, string vessel)
    {
        Dictionary<Discovery, int> counts = block.Summary.Findings;
        int Total(Discovery type) => counts.GetValueOrDefault(type);
        List<string> survey = [];
        int complete = Total(Discovery.Complete);
        if (complete > 0)
        {
            survey.Add($"fully surveyed {Count(complete, "system")}");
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
        foreach (var system in block.Items.GroupBy(a => a.SystemName, StringComparer.OrdinalIgnoreCase))
        {
            string[] surveys = system.Where(a => a.FindingType is Discovery.Complete or Discovery.Detailed or Discovery.Discovered)
                .GroupBy(a => a.FindingType)
                .OrderBy(g => g.Key switch { Discovery.Complete => 0, Discovery.Detailed => 1, _ => 2 })
                .Select(g => g.Key == Discovery.Complete
                    ? "Fully surveyed" : $"{Label(g.Key)} · {g.Count():N0}").ToArray();
            if (system.All(a => a.FindingType == Discovery.Surveyed))
            {
                continue;
            }
            html.Append($"<h4>{Aliases.SystemLabel(system.Key ?? "System unidentified")}</h4>");
            if (surveys.Length > 0)
            {
                html.Append($"<p>{string.Join(" · ", surveys)}</p>");
            }
            if (system.Any(a => a.FindingType == Discovery.Uncharted))
            {
                html.Append("<p>Previously uncharted system</p>");
            }
            foreach (Activity award in system.Where(a => Coverage.Contains(a.FindingType!.Value)).OrderBy(a => Array.IndexOf(Coverage, a.FindingType!.Value)))
            {
                html.Append($"<p>{CoverageDescription(award.FindingType!.Value)}</p>");
            }
            foreach (var body in system.Where(a => a.Place != null || a.FindingType == Discovery.Analysis)
                .GroupBy(a => a.Place, StringComparer.OrdinalIgnoreCase))
            {
                html.Append("<div class=\"celestial\">");
                BodyDetails(html, system.Key, body);
                html.Append("</div>");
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

    private static void BodyDetails(StringBuilder html, string? system, IGrouping<string?, Activity> body)
    {
        string[] support = body.Where(a => a.FindingType == Discovery.Support).Select(a => Encode(a.Description)).Distinct().ToArray();
        string suffix = support.Length == 0 ? "" : $" — Supported by {string.Join(", ", support)}";
        string label = body.Key ?? "Unidentified body";
        if (system != null && label.StartsWith(system + " ", StringComparison.OrdinalIgnoreCase))
        {
            label = "Body " + label[(system.Length + 1)..];
        }
        html.Append($"<strong>{Encode(label)}</strong>");
        List<string> findings = [];
        foreach (Activity item in body.Where(a => a.FindingType is not (Discovery.Support or Discovery.Analysis)))
        {
            Discovery type = item.FindingType!.Value;
            findings.Add(Categories.Contains(type)
                ? $"<span id=\"{Anchor(item.Evidence.Source)}\">{Singular(type)}</span>" : Singular(type));
        }
        if (findings.Count > 0)
        {
            html.Append($" — {string.Join(", ", findings)}");
        }
        html.Append(suffix);
        Activity[] specimens = body.Where(a => a.FindingType == Discovery.Analysis).ToArray();
        if (specimens.Length > 0)
        {
            html.Append("<br><strong>Biological analyses</strong><ul>");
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
            rows.Append($"<li><a href=\"#{Anchor(encounter.Source)}\">{Aliases.SystemLabel(encounter.SystemName)} — {Encode(encounter.Body)}</a></li>");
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
            rows.Append($"<li>{title} · <a href=\"#{link}\">{record.Value:N2} LY · {Aliases.SystemLabel(record.SystemName)} · {time}</a> {vessel}</li>");
        }
    }
}
