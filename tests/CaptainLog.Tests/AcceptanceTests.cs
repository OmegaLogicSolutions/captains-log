using CaptainLog.Chronicle;
using System.Text.RegularExpressions;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string EncodedPickup = """ "event":"MaterialCollected","Name":"scan","Count":3,"Category":"Encoded" """;

    [Fact]
    public void FreightPickupsAreCountedOnceAndDoNotSplitDeliveries()
    {
        Write(1, 1, 1, Parent, Station, Contribution, EncodedPickup, Supplier, Buy, EncodedPickup,
            Station, Contribution, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(ActivityType.Construction, Assert.Single(ActivityBlock.Consolidate(career.Working!)).Type);
        string day = Report.Render(career).Split("<article>").Last();
        Assert.Single(Regex.Matches(day, "Materials Gathered"));
        Assert.Single(Regex.Matches(day, "scan · 6", RegexOptions.IgnoreCase));
        Assert.DoesNotContain("Material gathering", day);
        Assert.DoesNotContain("Commander collected", day);
        Assert.Equal(6, Observed(career).Actions.Operations.Counts[WorkKind.Gather].Quantity);
    }

    [Fact]
    public void PlanetaryAndSignalSourceCollectionRetainDedicatedDetails()
    {
        Write(1, 1, 1, Parent, Station, Contribution, """ "event":"ApproachBody","Body":"Beta 1" """,
            Pickup, Pickup, Pickup, Station, Contribution, """ "event":"USSDrop" """, EncodedPickup, Station, Contribution, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal([ActivityType.Construction, ActivityType.Gathering, ActivityType.Construction,
            ActivityType.Gathering, ActivityType.Construction], ActivityBlock.Consolidate(career.Working!).Select(b => b.Type));
        Assert.DoesNotContain("Materials Gathered", Report.Render(career));
    }

    [Fact]
    public void MixedHaulingKeepsCombatBoundaryAndSeparateMeasures()
    {
        string carrier = Supplier.Replace("Orbis", "FleetCarrier");
        Write(1, 1, 1, Parent, Station, Contribution, EncodedPickup, CompleteSurvey, Station, Buy, carrier,
            Sell, carrier, Buy, Station, Sell, Contribution, Award, carrier, Sell, Shutdown);
        Career career = Run().Careers.Single();
        List<ActivityBlock> blocks = ActivityBlock.Consolidate(career.Working!);
        Assert.Equal([ActivityType.Hauling, ActivityType.Combat, ActivityType.Carrier], blocks.Select(b => b.Type));
        Assert.Equal(10, blocks[0].Summary.Counts[ActionKind.Delivery].Quantity);
        Assert.Equal(600, blocks[0].Summary.Counts[ActionKind.Purchase].Credits);
        Assert.Equal(420, blocks[0].Summary.Counts[ActionKind.MarketSale].Credits);
        Assert.Contains("Construction and Fleet Carrier Logistics", Report.Render(career));
    }

    [Fact]
    public void MissionAliasesUseDestinationKeysOnly()
    {
        Write(1, 1, 1, Parent, Contract.Replace("Run supplies", "Visit Alpha and Hub") +
            ""","DestinationStation":"Hub","DestinationSystemAddress":12,"DestinationMarketID":42 """,
            Contract.Replace("42", "43") + ""","DestinationStation":"Hub","MarketID":42 """, Shutdown);
        Write(3, 1, 1, Identity, Award, Shutdown);
        Run();
        File.WriteAllText(Path.Combine(Output, "Aliases.json"), """
            {"Systems":[{"SystemAddress":12,"FriendlyName":"Home"}],"Stations":[{"MarketID":42,"FriendlyName":"Dock & Co"}]}
            """);
        Run();
        string html = File.ReadAllText(ChronicleFile.Discover(Output).Single().Path);
        Assert.Contains("Visit Alpha and Hub", html);
        Assert.Contains("Alpha (Home) · Dock &amp; Co", html);
        Assert.Contains("Alpha · Hub", html);
    }

    [Fact]
    public void LaterObservationCannotEraseFinalTopStanding()
    {
        string observation = """ "event":"CommunityGoal","CurrentGoals":[{"CGID":42,"PlayerContribution":5,"PlayerInTopRank":true,"TopRankSize":10,"IsComplete":false}] """;
        Write(1, 1, 1, Parent, Enroll, observation, observation.Replace("10", "20").Replace("false", "true"), Shutdown);
        Run();
        Write(2, 1, 1, Identity, observation.Replace("10", "30"), Shutdown);
        Career career = Run().Careers.Single();
        GoalPeriod period = career.Goals[42].Periods.Single();
        Assert.Equal(10, period.BestTopRank);
        Assert.Equal(20, period.FinalTopRank);
        Assert.Equal(30, period.TopRank);
        Assert.Contains("final · Top 20", Report.Render(career));
    }

    [Fact]
    public void EmptyCompletedReenrollmentCannotQualifyFromWithdrawnPeriod()
    {
        Write(1, 1, 1, Parent, Enroll, ConcurrentGoals, """ "event":"CommunityGoalDiscard","CGID":42 """,
            Enroll, """ "event":"CommunityGoal","CurrentGoals":[{"CGID":42,"PlayerContribution":0,"IsComplete":true}] """, Shutdown);
        Career career = Run().Careers.Single();
        Assert.False(career.Goals[42].Qualified());
        Assert.Equal(17, career.Goals[42].Periods[0].Latest);
    }
}
