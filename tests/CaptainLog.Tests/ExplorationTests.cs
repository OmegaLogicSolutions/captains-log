using CaptainLog.Chronicle;
using System.Text.RegularExpressions;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string SurveyStart = """
        "event":"FSSDiscoveryScan","SystemAddress":12,"BodyCount":2,"SystemName":"Alpha"
        """;
    private const string Star = """
        "event":"Scan","SystemAddress":12,"BodyID":0,"StarType":"N","ScanType":"AutoScan","WasDiscovered":true
        """;
    private const string World = """
        "event":"Scan","SystemAddress":12,"BodyID":1,"BodyName":"Alpha 1","PlanetClass":"Water world","ScanType":"Detailed","Landable":true,"WasDiscovered":false,"WasMapped":false,"WasFootfalled":false
        """;
    private const string Mapping = """
        "event":"SAAScanComplete","SystemAddress":12,"BodyID":1,"BodyName":"Alpha 1"
        """;
    private const string Walk = """
        "event":"Disembark","SystemAddress":12,"BodyID":1,"Body":"Alpha 1","SRV":true,"ID":19,"OnPlanet":true,"OnStation":false
        """;
    private const string Analysis = """
        "event":"ScanOrganic","ScanType":"Analyse","SystemAddress":12,"Body":1,"Species":"s","Variant":"v","Species_Localised":"Example plant","Variant_Localised":"Example plant - Red & Gold"
        """;
    private const string Beagle = """
        "event":"FSDJump","StarSystem":"Beagle Point","StarPos":[3,4,0],"JumpDist":25
        """;
    private const string Land = Landing + ",\"BodyID\":1,\"SystemAddress\":12";

    [Fact]
    public void RoutineActivityAndIncompleteSamplingStayOutOfExploration()
    {
        Write(1, 1, 1, Parent, Jump, SurveyStart, Star, Land, Walk, Analysis.Replace("Analyse", "Log"),
            Analysis.Replace("Analyse", "Sample"), Shutdown);
        Career career = Run().Careers.Single();
        Assert.Empty(career.Working!.Activities);
        Assert.Equal(1, career.Exploration.Landings);
        Assert.Empty(career.Exploration.Species);
    }

    [Fact]
    public void SurveyAcrossRunsUsesActualActionsAndIndependentPopulations()
    {
        Write(1, 1, 1, Parent, SurveyStart, World, World, Mapping, Mapping, Shutdown);
        Career first = Run().Careers.Single();
        Assert.Equal(Survey.Started, first.Exploration.Systems["12"].Awards);
        Assert.Equal(1, first.Working!.Summarize().Actions.Findings[Discovery.FirstMapped]);
        Write(2, 1, 1, Parent, Star, Land, Land, Launch, Walk, Analysis, Analysis,
            "\"event\":\"FSSAllBodiesFound\",\"SystemAddress\":12,\"Count\":2", Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(Survey.Started | Survey.Complete | Survey.Landed | Survey.Mapped | Survey.Walked | Survey.FirstFootfalls,
            career.Exploration.Systems["12"].Awards);
        Day day = career.Working!;
        Assert.Single(ActivityBlock.Consolidate(day));
        Assert.Equal(1, day.Summarize().ShipActions[8].Findings[Discovery.Analysis]);
        Assert.DoesNotContain(19L, day.Summarize().ShipActions.Keys);
        string html = Report.Render(career);
        Assert.Contains("Example plant - Red &amp; Gold", html);
        Assert.Contains("Supported by Nomad", html);
        Assert.Contains("Unique bodies landed upon · 1", html);
        Assert.Contains("Planetary landings · 2", html);
        Assert.Contains("Celestial bodies discovered · 1", html);
        Assert.DoesNotContain("Previously uncharted systems", html);
        Assert.Equal(html, Report.Render(Run(true).Careers.Single()));
    }

    [Theory]
    [InlineData("H", "Black holes")]
    [InlineData("WNC", "Wolf-Rayet stars")]
    [InlineData("WO", "Wolf-Rayet stars")]
    [InlineData("Earthlike body", "Earth-like worlds")]
    [InlineData("Ammonia world", "Ammonia worlds")]
    public void KnownNoteworthyBodiesAreUnique(string code, string expected)
    {
        string scan = code.Contains(' ') ? World.Replace("Water world", code).Replace("false", "true") :
            Star.Replace("\"N\"", $"\"{code}\"");
        Write(1, 1, 1, Parent, SurveyStart, scan, scan, Shutdown);
        Accomplishments actions = Run().Careers.Single().Working!.Summarize().Actions;
        Assert.Contains($"{expected} · 1", Report.Render(Run().Careers.Single()));
        Assert.False(actions.Findings.ContainsKey(Discovery.Discovered));
    }

    [Fact]
    public void RedemptionIsIndependentOfCollectionAndInterveningCommerce()
    {
        Write(1, 1, 1, Parent, SurveyStart, World, Supplier, Buy, Mapping, Analysis,
            "\"event\":\"ShipyardSwap\",\"ShipID\":12", Supplier,
            """
            "event":"MultiSellExplorationData","BaseValue":40,"Bonus":2,"TotalEarnings":44
            """,
            """
            "event":"SellOrganicData","MarketID":42,"BioData":[{"Value":100,"Bonus":400}]
            """, Shutdown);
        Day day = Run().Careers.Single().Working!;
        Assert.Equal(2, ActivityBlock.Consolidate(day).Count(b => b.Type == ActivityType.Exploration));
        Totals totals = day.Summarize();
        Assert.Equal(44, totals.Actions.Counts[ActionKind.Cartography].Credits);
        Assert.Equal(500, totals.Actions.Counts[ActionKind.Biology].Credits);
        Assert.All(totals.ShipActions.Values, a => Assert.False(a.Counts.ContainsKey(ActionKind.Biology)));
        Assert.All(day.Activities.Where(a => a.Kind is ActionKind.Cartography or ActionKind.Biology),
            a => Assert.Equal("Hub", a.Place));
    }

    [Fact]
    public void RecordsNavigateToExactSourcesAndCarrierDoesNotEarnMileage()
    {
        Write(1, 1, 1, Parent, Beagle, Beagle,
            """
            "event":"CarrierJump","StarSystem":"Oevasy SG-Y d0","StarPos":[0,-12,5],"JumpDist":500
            """, Shutdown);
        Career career = Run().Careers.Single();
        Dictionary<string, PersonalRecord> records = career.Exploration.Records;
        Assert.Equal(13, records["Furthest from Sol"].Value);
        Assert.Null(records["Lowest below plane"].Evidence.Vessel);
        Assert.Equal(4, records["Highest above plane"].Value);
        Assert.Equal(25, records["Longest hyperspace jump"].Value);
        Assert.Equal(2, career.Working!.Activities.Count(a => a.Kind == ActionKind.Destination));
        Assert.Equal(50, career.Working.Summarize().ByShip[8].Distance);
        string html = Report.Render(career);
        Assert.Contains("Ishum", html);
        CheckLinks(html);
    }

    [Fact]
    public void CompletionRequiresPopulationAndPersonalEvidence()
    {
        string known = World.Replace("false", "true");
        Write(1, 1, 1, Parent, SurveyStart, Star, known, Walk, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(Survey.Started | Survey.Walked, career.Exploration.Systems["12"].Awards);
        Assert.False(career.Working!.Summarize().Actions.Findings.ContainsKey(Discovery.FirstFootfall));
        Write(2, 1, 1, Parent, Mapping, Mapping, Star, Shutdown);
        career = Run().Careers.Single();
        Assert.Equal(Survey.Started | Survey.Walked | Survey.Mapped, career.Exploration.Systems["12"].Awards);
        Assert.Equal(1, career.Working!.Summarize().Actions.Findings[Discovery.Mapped]);
        Assert.DoesNotContain("First mappings", Report.Render(career));
    }

    [Fact]
    public void MissingEligibilityAndConflictingCountsPreventExhaustiveClaims()
    {
        Write(1, 1, 1, Parent, SurveyStart, Star, World.Replace(",\"Landable\":true", ""),
            Land, SurveyStart.Replace("Count\":2", "Count\":3"), Mapping, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(Survey.Started, career.Exploration.Systems["12"].Awards);
        Assert.Contains("Bodies mapped · 1", Report.Render(career));
    }

    [Fact]
    public void DestinationRequiresStationEvidenceAndBiologyRetainsVariants()
    {
        const string arrival = """
            "event":"Location","StarSystem":"Stuemeae FG-Y d7561","SystemAddress":12
            """;
        Write(1, 1, 1, Parent, arrival, World, Analysis, Shutdown);
        Assert.Empty(Run().Careers.Single().Exploration.Destinations);
        Write(1, 2, 1, Parent, Analysis.Replace("\"v\"", "\"v2\"").Replace("Example plant - Red & Gold", "Blue"),
            "\"event\":\"Docked\",\"StationName\":\"Explorer's Anchorage\"", Shutdown);
        Career career = Run().Careers.Single();
        Assert.Single(career.Exploration.Destinations);
        Assert.Single(career.Exploration.Species);
        Assert.Equal(2, career.Exploration.Analyses.Count);
        Assert.Contains("Example plant · Blue", System.Net.WebUtility.HtmlDecode(Report.Render(career)));
    }

    [Fact]
    public void ProfileAndActivityDetailsOmitRedundantCounters()
    {
        Write(1, 1, 1, Parent, Location, "\"event\":\"ModuleBuy\",\"ShipID\":8,\"BuyPrice\":321,\"Slot\":\"Left\",\"BuyItem\":\"Recon\"",
            Zone, Award, "\"event\":\"SupercruiseEntry\"", Zone, Award, Supplier, Buy, Station,
            Contribution.Replace("5}]", """5},{"Name":"Copper","Amount":2}]"""), Shutdown);
        string html = Report.Render(Run().Careers.Single());
        string profile = html.Split("Vessel profiles")[1].Split("Historical chronicle")[0];
        Assert.Contains("321 cr spent on modules", profile);
        Assert.DoesNotContain("transaction", profile);
        Assert.DoesNotContain("material lines", profile);
        Assert.DoesNotContain("Acquired ·", profile);
        Assert.Single(Regex.Matches(html, "<summary>Combat</summary>"));
        string combat = html.Split("<summary>Combat</summary>")[1].Split("</details>")[0];
        Assert.DoesNotContain("participation", combat);
        Assert.Equal(2, Regex.Matches(combat, "enemy ship destroyed").Count);
        Assert.Contains("Steel<br>2 t of Copper", html);
    }

    private static void CheckLinks(string html)
    {
        string[] ids = Regex.Matches(html, " id=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
        foreach (Match match in Regex.Matches(html, " href=\"#([^\"]+)\""))
        {
            Assert.Contains(match.Groups[1].Value, ids);
        }
        Assert.Contains("node.open=true", html);
        Assert.Contains("a[href^=\"#\"]", html);
    }

    [Fact]
    public void SameTimestampLifecycleLinksSurviveRenameLossAndSale()
    {
        Write(1, 1, 1, Parent, "\"event\":\"ShipyardNew\",\"NewShipID\":9",
            "\"event\":\"SetUserShipName\",\"ShipID\":9,\"UserShipName\":\"Old\"",
            "\"event\":\"SetUserShipName\",\"ShipID\":9,\"UserShipName\":\"Next\"",
            "\"event\":\"Died\"", "\"event\":\"Resurrect\",\"Option\":\"rebuy\",\"Cost\":52",
            "\"event\":\"ShipyardSell\",\"SellShipID\":9", Shutdown);
        string html = Report.Render(Run().Careers.Single());
        Assert.Single(Regex.Matches(html, "Acquired ·"));
        Assert.Contains("Sold · <a", html);
        Assert.Contains("Formerly known as", html);
        Assert.Contains("insurance rebuy 52 cr", html);
        CheckLinks(html);
    }

    [Fact]
    public void AlternatingAccountsAndResetMatchSingleRebuild()
    {
        string other = Parent.Replace("\"A\"", "\"B\"");
        Write(1, 1, 1, Parent, Beagle, SurveyStart, World, Shutdown);
        Run();
        Write(2, 1, 1, other, Beagle, SurveyStart, Star, Analysis, Shutdown);
        Assert.Equal(2, Run().Careers.Count);
        Write(3, 1, 1, Parent, Mapping, Analysis, Shutdown);
        Run();
        Write(4, 1, 1, other, World, Shutdown);
        Write(5, 1, 1, Parent, Star, Shutdown);
        History history = Run();
        Assert.All(history.Careers, career =>
        {
            Assert.Single(career.Exploration.Species);
            Assert.Single(career.Exploration.Destinations);
            Assert.Single(career.Exploration.Analyses);
            Assert.Single(career.Exploration.Encounters);
            CheckLinks(Report.Render(career));
        });
        Assert.True(history.Careers[0].Exploration.Systems["12"].Awards.HasFlag(Survey.Mapped));
        Assert.False(history.Careers[1].Exploration.Systems["12"].Awards.HasFlag(Survey.Mapped));
        string[] reports = history.Careers.Select(Report.Render).ToArray();
        byte[] snapshot = File.ReadAllBytes(State);
        Assert.Equal(reports, Run(true).Careers.Select(Report.Render));
        Assert.Equal(snapshot, File.ReadAllBytes(State));
        Write(6, 1, 1, Creation, Shutdown);
        ExplorationLog reset = Run().Careers[2].Exploration;
        Assert.Empty(reset.Systems);
        Assert.Empty(reset.Encounters);
    }
}
