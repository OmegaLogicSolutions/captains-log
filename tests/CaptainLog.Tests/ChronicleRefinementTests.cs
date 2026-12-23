using CaptainLog.Chronicle;
using System.Text.RegularExpressions;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string Pickup = """ "event":"MaterialCollected","Name":"iron","Count":3,"Category":"Raw" """;
    private const string CompleteSurvey = """ "event":"FSSAllBodiesFound","SystemAddress":12,"Count":2 """;

    [Fact]
    public void RoutineSurveyAndInstructionsDoNotSeparateMissions()
    {
        Write(1, 1, 1, Parent, Contract, SurveyStart, CompleteSurvey,
            """ "event":"MissionRedirected","MissionID":42,"NewObjective":"New route" """,
            """ "event":"CollectCargo","MissionID":42,"Type":"tea" """, TurnIn, TurnIn,
            """ "event":"CargoDepot","MissionID":42,"UpdateType":"Deliver","Count":2 """, Shutdown);
        Career c = Run().Careers.Single();
        Day day = c.Working!;
        ActivityBlock block = Assert.Single(ActivityBlock.Consolidate(day));
        Assert.Equal(ActivityType.Missions, block.Type);
        Assert.True(block.Last.Work!.AfterResolution);
        Assert.Null(block.Last.Work.PriorAcceptance);
        Assert.Equal("Run supplies", c.Missions[42].OriginalObjective);
        Assert.Equal("New route", c.Missions[42].Objective);
        Accomplishments totals = Observed(c).Actions;
        Assert.Equal(1, totals.Findings[Discovery.Complete]);
        Assert.Equal(100, totals.Operations.Counts[WorkKind.Completed].Credits);
        Assert.Equal(2, totals.Operations.Counts[WorkKind.DepotDelivery].Quantity);
        string html = System.Net.WebUtility.HtmlDecode(Report.Render(c));
        Assert.Contains("Cargo collected · Tea", html);
        Assert.Contains("Later instructions · New route", html);
        Assert.DoesNotContain("received new instructions", html);
        Assert.DoesNotContain(">Missions completed · 1 · 100 cr</a>", html);
    }

    [Fact]
    public void DepotOnlyEvidenceKeepsItsOwnIdentity()
    {
        Write(1, 1, 1, Parent, """ "event":"CargoDepot","MissionID":90,"UpdateType":"Collect","Count":3 """, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Null(career.Missions[90].Acceptance);
        Assert.Null(career.Missions[90].Resolution);
        Assert.Equal(3, Observed(career).Actions.Operations.Counts[WorkKind.DepotCollection].Quantity);
    }

    [Fact]
    public void SurveySequenceNeedsNoLandingAndNamesEverySystem()
    {
        Write(1, 1, 1, Parent, SurveyStart, CompleteSurvey,
            SurveyStart.Replace("12", "13").Replace("Alpha", "Beta"), CompleteSurvey.Replace("12", "13"),
            SurveyStart.Replace("12", "14").Replace("Alpha", "Gamma"), CompleteSurvey.Replace("12", "14"), Shutdown);
        string html = Report.Render(Run().Careers.Single());
        Assert.Contains("fully surveyed 3 systems", html);
        foreach (string system in new[] { "Alpha", "Beta", "Gamma" })
        {
            Assert.Contains($"<h4>{system}</h4>", html);
        }
    }

    [Fact]
    public void GatheringChangesWithBodyEvenWithoutTravel()
    {
        Write(1, 1, 1, Parent, Location, """ "event":"ApproachBody","Body":"Alpha 1" """, Pickup, Pickup,
            """ "event":"ApproachBody","Body":"Alpha 2" """, Pickup, Shutdown);
        Career c = Run().Careers.Single();
        List<ActivityBlock> blocks = ActivityBlock.Consolidate(c.Working!);
        Assert.Equal(["Alpha 1", "Alpha 2"], blocks.Select(b => b.First.Place));
        Assert.Equal(9, Observed(c).Actions.Operations.Counts[WorkKind.Gather].Quantity);
        Assert.Contains("Collected at Alpha 2", Report.Render(c));
    }

    [Fact]
    public void IncidentalPickupExtendsEngagementWithoutBecomingAnAward()
    {
        string file = Write(1, 1, 1, Parent, Location, Zone,
            """ "event":"FactionKillBond","Reward":40 """, Pickup, Shutdown);
        string[] lines = File.ReadAllLines(file);
        lines[^2] = lines[^2].Replace("01:00:00Z", "01:12:00Z");
        lines[^1] = lines[^1].Replace("01:00:00Z", "01:13:00Z");
        File.WriteAllLines(file, lines);
        Career c = Run().Careers.Single();
        ActivityBlock block = Assert.Single(ActivityBlock.Consolidate(c.Working!));
        Assert.Equal(ActivityType.Combat, block.Type);
        Assert.Equal(Assert.Single(block.Supporting), block.Last);
        Assert.Equal(1, Observed(c).Actions.Counts[ActionKind.Bond].Count);
        Assert.Contains("Combat · UTC · 2026-01-01 01:00–01:12", Report.Render(c));
    }

    [Fact]
    public void CombatAssociationRequiresMoreThanFaction()
    {
        Write(1, 1, 1, Parent,
            """ "event":"MissionAccepted","MissionID":12,"Name":"Mission_Assassinate","Target":"Pilot","TargetFaction":"Group" """,
            """ "event":"Bounty","PilotName":"Other","VictimFaction":"Group","TotalReward":50 """,
            """ "event":"Bounty","PilotName":"Pilot","VictimFaction":"Group","TotalReward":60 """, Shutdown);
        Career c = Run().Careers.Single();
        Assert.Single(c.Working!.MissionNotes);
        Assert.Equal(110, Observed(c).Actions.Counts[ActionKind.Bounty].Credits);
        Assert.Null(c.Missions[12].Outcome);
    }

    [Fact]
    public void SinglePurchaseHasOneDailyDescription()
    {
        Write(1, 1, 1, Parent, Supplier, Buy, Shutdown);
        Career c = Run().Careers.Single();
        string entry = new Aliases().Resolve(Report.Complete(c, c.Working!, c.Working!.Summarize()).Html, c);
        Assert.Contains("Purchased 8 t of Steel for 300 cr at Hub in Beta", entry);
        Assert.Single(Regex.Matches(entry, "300 cr"));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(14)]
    public void OlderVersionsCannotMixFinalizedPresentations(int version)
    {
        Write(1, 1, 1, Parent, Contract, Shutdown);
        Directory.CreateDirectory(Output);
        File.WriteAllText(State, $$"""{"Version":{{version}}}""");
        byte[] old = File.ReadAllBytes(State);
        DesktopSettings settings = new(Source, Output);
        Assert.Contains("Full Rebuild", Assert.Throws<InvalidDataException>(() =>
            ChronicleWorkspace.Update(settings, false, false, TextWriter.Null)).Message);
        Assert.Equal(old, File.ReadAllBytes(State));
        UpdateResult result = ChronicleWorkspace.Update(settings, true, true, TextWriter.Null);
        Assert.Equal(old, File.ReadAllBytes(result.Backup!));
        Assert.Equal(15, Run().Version);
    }
}
