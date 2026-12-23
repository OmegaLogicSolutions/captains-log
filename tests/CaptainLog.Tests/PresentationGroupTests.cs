using CaptainLog.Chronicle;
using System.Text.Json;
using System.Text.RegularExpressions;
using static CaptainLog.Chronicle.ActivityType;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    [Fact]
    public void FifteenActivitiesProduceNineOrderedGroupsWithoutChangingEvidence()
    {
        string carrier = Supplier.Replace("Orbis", "FleetCarrier");
        Write(1, 1, 1, Parent, Location,
            Zone, Award, Zone, Award, Zone, Award,
            carrier, Sell, Zone, Award, carrier, Sell, Station, Contribution,
            SurveyStart, World, Zone, Award, Station, Contribution, Contribution, Contribution,
            carrier, Sell, Zone, Award, Location, SurveyStart.Replace("12", "13"), World.Replace("12", "13"), Shutdown);
        Career career = Run().Careers.Single();
        Day day = career.Working!;
        string before = JsonSerializer.Serialize(day.Summarize());
        List<PresentationGroup> groups = PresentationGroup.Create(day, out _);
        Assert.Equal([Combat, Carrier, Combat, Hauling, Exploration, Combat, Hauling, Combat, Exploration],
            groups.Select(g => g.Overview.Type));
        Assert.Equal(3, groups[0].Parts.Count);
        Assert.Equal(6, groups.SelectMany(g => g.Parts).Where(p => p.Type == Combat)
            .Select(p => p.First.Engagement).Distinct().Count());
        Assert.Equal(3, groups[6].Overview.Summary.Counts[ActionKind.Delivery].Count);
        Activity[] items = groups.SelectMany(g => g.Overview.Items).ToArray();
        Assert.Equal(day.Activities, items);
        Assert.Equal(15, items.Count(a => a.Kind is ActionKind.Bond or ActionKind.Delivery or ActionKind.MarketSale ||
            a.FindingType == Discovery.Water));
        string html = Report.Render(career);
        Assert.Equal(9, Regex.Matches(html, "<summary>[^<]* · UTC · ").Count);
        string[] combat = html.Split("<summary>Combat · UTC · ").Skip(1)
            .Select(section => section.Split("</details>")[0]).ToArray();
        Assert.Equal(4, combat.Length);
        Assert.Equal(6, combat.Sum(section => Regex.Matches(section, "High intensity conflict zone").Count));
        Assert.Equal(before, JsonSerializer.Serialize(day.Summarize()));
        CheckLinks(html);
    }

    [Fact]
    public void MissionGroupsSpanTravelAndJournalsButStopAtEngineering()
    {
        Write(1, 1, 1, Parent, Supplier, Contract, EncodedPickup, Jump, CompleteSurvey, EncodedPickup, Shutdown);
        Run();
        Write(1, 2, 1, Parent, Station, TurnIn, Craft, Contract.Replace("42", "43"), Shutdown);
        Career career = Run().Careers.Single();
        List<PresentationGroup> groups = PresentationGroup.Create(career.Working!, out ActivityBlock? daily);
        Assert.Equal([Missions, EngineeringWork, Missions], groups.Select(g => g.Overview.Type));
        Assert.Equal(2, groups[0].Overview.Items.Count);
        Assert.Equal(6, daily!.Summary.Operations.Counts[WorkKind.Gather].Quantity);
        string html = Report.Render(career);
        foreach (Activity pickup in daily.Items)
        {
            Assert.Contains($"id=\"{Report.Anchor(pickup.Evidence.Source)}\"", html);
        }
        Assert.Equal(2, Regex.Matches(html, "<summary>Missions · UTC · ").Count);
        Assert.Contains("Mission details", html);
        Assert.Contains(42L, career.Missions.Keys);
        Assert.Contains(43L, career.Missions.Keys);
        Assert.DoesNotContain("Mission 42", html);
        Assert.DoesNotContain("Mission 43", html);
        Assert.Contains("100 cr", html);
        Assert.Contains("Interstellar itinerary", html);
        CheckLinks(html);
    }

    [Fact]
    public void WorkshopUsesLocationAndExactModelsAndRetainsEveryVesselLink()
    {
        const string rack = """
            "event":"ModuleRetrieve","ShipID":8,"MarketID":42,"RetrievedItem":"rack_size5_class1","RetrievedItem_Localised":"Rack"
            """;
        string otherShip = rack.Replace("ID\":8", "ID\":9");
        string otherDock = otherShip.Replace("42", "43");
        Write(1, 1, 1, Parent, Supplier, rack, Parent.Replace("ID\":8", "ID\":9"), Supplier,
            otherShip, otherShip, otherShip.Replace("size5", "size6"), otherDock, Award, otherDock, Shutdown);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output, "Aliases.json"), """
            {"Stations":[{"MarketID":42,"FriendlyName":"Workshop & Co"},{"MarketID":43,"FriendlyName":"Workshop & Co"}]}
            """);
        Career career = Run().Careers.Single();
        List<PresentationGroup> groups = PresentationGroup.Create(career.Working!, out _);
        Assert.Equal([Equipment, Equipment, Combat, Equipment], groups.Select(g => g.Overview.Type));
        Assert.Equal([8L, 9L], groups[0].Parts.Select(p => p.First.Evidence.Vessel!.Value));
        Assert.Equal(1, Observed(career).ShipActions[8].Counts[ActionKind.ModuleChange].Count);
        Assert.Equal(5, Observed(career).ShipActions[9].Counts[ActionKind.ModuleChange].Count);
        string html = File.ReadAllText(ChronicleFile.Discover(Output).Single().Path);
        string first = html.Split("<summary>Outfitting · UTC · ")[1].Split("</details>")[0];
        Assert.Contains("Workshop &amp; Co", first);
        Assert.Contains("Retrieved Rack × 2", first);
        Assert.Contains("Size 5", first);
        Assert.Contains("Size 6", first);
        Assert.DoesNotContain("rack_size", html);
        Assert.DoesNotContain("class code", html);
        Assert.Contains("href=\"#vessel-8\"", first);
        Assert.Contains("href=\"#vessel-9\"", first);
        CheckLinks(html);
    }

    [Fact]
    public void ConstructionAndCarrierCanShareAHeadingAcrossVesselsButCommerceIsSeparate()
    {
        Write(1, 1, 1, Parent, Station, Contribution, Parent.Replace("ID\":8", "ID\":9"),
            Supplier.Replace("Orbis", "FleetCarrier"), Sell, Station, Sell, Shutdown);
        Career career = Run().Careers.Single();
        List<PresentationGroup> groups = PresentationGroup.Create(career.Working!, out _);
        Assert.Equal([Hauling, Commerce], groups.Select(g => g.Overview.Type));
        Assert.Equal(2, groups[0].Parts.Count);
        Assert.Equal(5, Observed(career).ShipActions[8].Counts[ActionKind.Delivery].Quantity);
        Assert.Equal(6, Observed(career).ShipActions[9].Counts[ActionKind.MarketSale].Quantity);
        CheckLinks(Report.Render(career));
    }

    [Fact]
    public void GroupingCannotCrossDaysOrCareers()
    {
        Write(1, 1, 1, Parent, Contract, Shutdown);
        Write(2, 1, 1, Parent, Contract.Replace("42", "43"), Shutdown);
        Write(2, 2, 1, Parent.Replace("\"A\"", "\"B\""), Contract.Replace("42", "44"), Shutdown);
        History history = Run();
        string first = Report.Render(history.Careers[0]);
        string second = Report.Render(history.Careers[1]);
        Assert.Equal(2, Regex.Matches(first, "<summary>Missions · UTC · ").Count);
        Assert.Single(Regex.Matches(second, "<summary>Missions · UTC · "));
        Assert.Equal([42L, 43L], history.Careers[0].Missions.Keys);
        Assert.Equal([44L], history.Careers[1].Missions.Keys);
        CheckLinks(first);
        CheckLinks(second);
    }
}
