using CaptainLog.Chronicle;
using System.Net;
using System.Text.RegularExpressions;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    [Fact]
    public void GradeSpecificBlueprintNumbersDoNotSplitTheNamedRecipe()
    {
        string grade = Craft.Replace("Efficient", "PowerDistributor_PriorityEngines")
            .Replace("Laser", "int_powerdistributor_size7_class2");
        string next = grade.Replace("ID\":4", "ID\":5").Replace("Level\":1", "Level\":2");
        Write(1, 1, 1, Parent, grade, next.Replace("Quality\":1", "Quality\":0.5"), next,
            next + ",\"ApplyExperimentalEffect\":\"test\",\"ExperimentalEffect_Localised\":\"Stripped Down\"",
            "\"event\":\"Undocked\"", next.Replace("Level\":2", "Level\":3"), Shutdown);
        Career career = Run().Careers.Single();
        Day day = career.Working!;
        Assert.Equal(2, ActivityBlock.Consolidate(day).Count);
        Assert.Equal(3, day.Summarize().Actions.Counts[ActionKind.Engineering].Count);
        string html = WebUtility.HtmlDecode(Report.Render(career));
        Assert.Contains("Power Distributor — Engine Focused · Grade 1 → 2 · Stripped Down", html);
        Assert.DoesNotContain("Grade 1 → 3", html);
        Assert.DoesNotContain("powerdistributor_size", html);
        Assert.DoesNotContain("Grade 0", html);
    }

    [Fact]
    public void EngineeringKeepsNonconsecutiveWorkAndReplacementsSeparate()
    {
        string grade2 = Craft.Replace("Level\":1", "Level\":2");
        Write(1, 1, 1, Parent, Craft, Craft.Replace("Left", "Right"), grade2,
            grade2.Replace("Efficient", "LongRange"),
            "\"event\":\"ModuleBuy\",\"Slot\":\"Left\",\"BuyItem_Localised\":\"Replacement\"", Craft, Shutdown);
        Day day = Run().Careers.Single().Working!;
        Activity[] work = day.Activities.Where(a => a.Kind == ActionKind.Engineering).ToArray();
        Assert.Equal(4, work.Select(a => a.Modification!.Instance).Distinct().Count());
        string html = Report.Render(Run().Careers.Single());
        Assert.DoesNotContain("Grade 1 → 2", html);
        Assert.Contains("Efficient (Left)", html);
        Assert.Contains("Efficient (Right)", html);
    }

    [Fact]
    public void OrdinarySurveysAreAggregatedAndMappingsAreDisjoint()
    {
        string ordinary = World.Replace("Water world", "Rocky body").Replace("false", "true");
        Write(1, 1, 1, Parent, SurveyStart, ordinary,
            "\"event\":\"FSSAllBodiesFound\",\"SystemAddress\":12,\"Count\":2",
            World.Replace("12", "13").Replace("Alpha", "Delta") + ",\"StarSystem\":\"Delta\"",
            Mapping.Replace("12", "13").Replace("Alpha", "Delta"),
            Mapping.Replace("12", "13").Replace("Alpha 1", "Delta 2").Replace("ID\":1", "ID\":2"), Shutdown);
        Career career = Run().Careers.Single();
        string html = Report.Render(career);
        Assert.Contains("<h4>Alpha</h4>", html);
        Assert.Contains("<h4>Delta</h4>", html);
        Assert.Contains("fully surveyed one system", html);
        Assert.DoesNotContain("began surveying", html);
        Assert.DoesNotContain("Surveys begun", html);
        Assert.Contains("mapped 2 celestial bodies, including one first mapping", html);
        Assert.Contains("Bodies mapped · 2", html);
        Assert.Contains("First mappings · 1", html);
        Assert.True(html.IndexOf("Surveying and discovery", StringComparison.Ordinal) <
            html.IndexOf("Mapping and surface exploration", StringComparison.Ordinal));
    }

    [Fact]
    public void UniqueFallbackNamesPromoteToIdsAcrossRunsAndIndexOriginalSource()
    {
        string fallback = World.Replace("\"SystemAddress\":12,\"BodyID\":1,", "\"StarSystem\":\"Alpha\",");
        Write(1, 1, 1, Parent, Location, fallback, Shutdown);
        Encounter encounter = Assert.Single(Run().Careers.Single().Exploration.Encounters);
        Write(2, 1, 1, Parent, Location, World, Mapping, Land, Launch, Walk, Analysis,
            Analysis.Replace("\"v\"", "\"second\"").Replace("Red & Gold", "Azure"), Shutdown);
        Career career = Run().Careers.Single();
        Assert.Single(career.Exploration.Systems);
        Assert.Single(career.Exploration.Systems["12"].Bodies);
        Assert.Equal(encounter, Assert.Single(career.Exploration.Encounters));
        Assert.Single(ActivityBlock.Consolidate(career.Working!));
        string html = Report.Render(career);
        Assert.Contains($"href=\"#{Report.Anchor(encounter.Source)}\">Alpha — Alpha 1", html);
        Assert.Contains($"id=\"{Report.Anchor(encounter.Source)}\">Water world</span>", html);
        Assert.Contains("<strong>Body 1</strong>", html);
        Assert.Contains("First footfall", html);
        Assert.DoesNotContain("inferred", html, StringComparison.OrdinalIgnoreCase);
        Assert.Single(Regex.Matches(html, "Supported by Nomad"));
        Assert.Contains("<strong>Biological analyses</strong><ul><li>Example plant - Red &amp; Gold</li><li>Example plant - Azure</li>", html);
        Assert.Contains("Back to top", html);
        CheckLinks(html);
        Assert.Equal(html, Report.Render(Run(true).Careers.Single()));
    }

    [Fact]
    public void AmbiguousBodyNameOrMissingBodyCannotEstablishFirstFootfall()
    {
        Write(1, 1, 1, Parent, SurveyStart, World, World.Replace("BodyID\":1", "BodyID\":2"),
            Walk.Replace("\"BodyID\":1,", ""), Walk.Replace("\"BodyID\":1,\"Body\":\"Alpha 1\",", ""), Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(2, career.Exploration.Encounters.Count);
        Assert.Equal(2, career.Exploration.Systems["12"].Bodies.Count);
        Assert.False(career.Working!.Summarize().Actions.Findings.ContainsKey(Discovery.FirstFootfall));
    }

    [Fact]
    public void CommanderAndVesselSummariesGroupIdenticallyNamedProjectsBySystem()
    {
        Write(1, 1, 1, Parent, Supplier, Buy, Station, Depot, Contribution,
            Station.Replace("Beta", "Alpha").Replace("4000000000", "123"),
            Contribution.Replace("4000000000", "123"),
            "\"event\":\"ModuleBuy\",\"Slot\":\"Left\",\"BuyItem_Localised\":\"Recon\",\"BuyPrice\":310", Shutdown);
        string html = Report.Render(Run().Careers.Single()).Split("Historical chronicle")[0];
        Assert.Equal(2, Regex.Matches(html, "Construction by System and Project").Count);
        Assert.Equal(2, Regex.Matches(html, "Alpha — 5 t across 1 delivery").Count);
        Assert.Equal(2, Regex.Matches(html, "Beta — 5 t across 1 delivery").Count);
        Assert.Contains("Port &lt;East&gt; · last observed project progress 72%</summary>", html);
        Assert.True(html.IndexOf("Alpha —", StringComparison.Ordinal) < html.IndexOf("Beta —", StringComparison.Ordinal));
        Assert.Equal(2, Regex.Matches(html, "310 cr spent on modules").Count);
        Assert.DoesNotContain("transaction", html);
        Assert.DoesNotContain("Module purchased", html);
    }
}
