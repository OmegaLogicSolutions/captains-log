using CaptainLog.Chronicle;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string Claim = """ "event":"ColonisationSystemClaim","StarSystem":"Beta","SystemAddress":12 """;
    private const string ShipSite = """
        "event":"Docked","StarSystem":"Beta","SystemAddress":12,"MarketID":4000000000,"StationName":"$EXT_PANEL_ColonisationShip; Anchor"
        """;
    private const string Enroll = """ "event":"CommunityGoalJoin","CGID":42,"Name":"Relief" """;
    private const string GoalSnapshot = """
        "event":"CommunityGoal","CurrentGoals":[
        {"CGID":42,"PlayerContribution":17,"PlayerPercentileBand":25,"CurrentTotal":999,"Expiry":"2026-01-04T00:00:00Z"},
        {"CGID":43,"Title":"Escort","PlayerContribution":7},{"CGID":44,"PlayerContribution":0,"CurrentTotal":500}]
        """;

    private static string ConcurrentGoals => GoalSnapshot.ReplaceLineEndings("");

    [Fact]
    public void ClaimDoesNotRequireDeliveriesAndOtherSitesRemainIndependent()
    {
        Write(1, 1, 1, Parent, Claim, Claim.Replace("12", "13").Replace("Beta", "Gamma"),
            Station, Contribution, Depot, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(2, career.Claims.Count);
        Assert.All(career.Claims.Values, project => Assert.Null(project.Market));
        Assert.DoesNotContain("Personally contributed", Report.Render(career));
        Write(2, 1, 1, Parent, ShipSite.Replace("4000000000", "99"),
            """ "event":"ColonisationConstructionDepot","MarketID":99,"ConstructionComplete":true """, Shutdown);
        career = Run().Careers.Single();
        Assert.NotNull(career.ConstructionSites[99].Completed);
        Assert.Null(career.Claims[13].Market);
        string html = Report.Render(career);
        Assert.Contains("No personal deliveries recorded", html);
        Assert.Contains("<summary>Ongoing", html);
        Assert.Contains("<summary>Concluded", html);
        Assert.Equal(5, Observed(career).Actions.Counts[ActionKind.Delivery].Quantity);
    }

    [Fact]
    public void OnlyClaimedColonisationShipLinksPersonalFreight()
    {
        Write(1, 1, 1, Parent, Claim, Contribution, Depot, ShipSite, Shutdown);
        Run();
        Write(2, 1, 1, Parent, ShipSite.Replace("Anchor", "Haven"), Contribution, Shutdown);
        Career career = Run().Careers.Single();
        string html = Report.Render(career);
        Assert.Contains("Construction — Haven", html);
        Assert.Contains("Personally contributed 10 t", html);
        Assert.Contains("2 deliveries across 2 gameplay days", html);
        Assert.Contains("Last observed project progress · 72%", html);
        Assert.Null(career.ConstructionSites[4000000000].Completed);
        Assert.Contains(8L, career.ConstructionSites[4000000000].Vessels);
        Assert.Equal(10, Observed(career).Actions.Projects[4000000000].Tonnes.Values.Sum());
    }

    [Fact]
    public void LaterQualificationLinksFrozenEnrollmentAndPreservesCumulativeSnapshots()
    {
        Write(1, 1, 1, Identity, Enroll, Shutdown);
        Assert.DoesNotContain("<summary>Campaigns", Report.Render(Run().Careers.Single()));
        Write(2, 1, 1, Identity, Jump, Shutdown);
        Run();
        Write(3, 1, 1, Identity, ConcurrentGoals, ConcurrentGoals, Shutdown);
        Career career = Run().Careers.Single();
        string html = Report.Render(career);
        Assert.Contains("href=\"#day-0\"", html);
        Assert.Contains("id=\"day-0\"", html);
        Assert.Contains("href=\"#goal-42\"", html);
        Assert.Contains("id=\"goal-43\"", html);
        Assert.DoesNotContain("goal-44", html);
        GoalPeriod period = Assert.Single(career.Goals[42].Periods);
        Assert.Single(period.Changes);
        Assert.Equal(17, period.Latest);
        Assert.Null(period.Final);
        Assert.Equal("In progress", career.Goals[42].Status(career.LastTime));
        Write(5, 1, 1, Identity, Shutdown);
        career = Run().Careers.Single();
        Assert.Contains("Ended by schedule", Report.Render(career));
        Assert.Null(career.Goals[42].Completed);
        byte[] state = File.ReadAllBytes(State);
        Assert.Equal(Report.Render(career), Report.Render(Run().Careers.Single()));
        Assert.Equal(Report.Render(career), Report.Render(Run(true).Careers.Single()));
        Assert.Equal(state, File.ReadAllBytes(State));
    }

    [Fact]
    public void RejoinSeparatesPeriodsAndEarlyCompletionPreservesFinalEvidence()
    {
        Write(1, 1, 1, Identity, Enroll, ConcurrentGoals,
            """ "event":"CommunityGoalDiscard","CGID":42 """, Shutdown);
        Assert.Contains("Withdrawn", Report.Render(Run().Careers.Single()));
        Write(2, 1, 1, Identity, Enroll, ConcurrentGoals,
            """ "event":"CommunityGoal","CurrentGoals":[{"CGID":42,"PlayerContribution":21,"IsComplete":true,"PlayerPercentileBand":50}] """, Shutdown);
        CommunityCampaign goal = Run().Careers.Single().Goals[42];
        Assert.Equal(2, goal.Periods.Count);
        Assert.NotNull(goal.Periods[0].Withdrawn);
        Assert.Equal(17, goal.Periods[0].Latest);
        Assert.Equal(21, goal.Periods[1].Final);
        Assert.Equal(25, goal.Periods[1].BestBand);
        Assert.Equal(50, goal.Periods[1].FinalBand);
        Assert.True(goal.Completed!.Time < goal.Expiry);
    }

    [Fact]
    public void RewardAloneQualifiesOnlyItsOwnCareerAndPaysOnce()
    {
        Write(1, 1, 1, Identity, """ "event":"CommunityGoalReward","CGID":42,"Reward":123 """, Shutdown);
        Write(2, 1, 1, Identity.Replace("\"A\"", "\"B\""), Enroll, Shutdown);
        Write(3, 1, 1, Creation, Enroll, Shutdown);
        History history = Run();
        Assert.Equal(3, history.Careers.Count);
        Career first = history.Careers[0];
        Assert.Equal(123, Observed(first).Actions.Counts[ActionKind.GoalReward].Credits);
        Assert.Single(first.Goals[42].Rewards);
        Assert.Null(first.Goals[42].Periods[0].Latest);
        Assert.Contains("Reward collected", Report.Render(first));
        Assert.All(history.Careers.Skip(1), c => Assert.DoesNotContain("goal-42", Report.Render(c)));
    }
}
