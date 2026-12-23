using CaptainLog.Chronicle;
using System.Text.RegularExpressions;
using static CaptainLog.Chronicle.ActivityType;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    [Fact]
    public void OrdinaryCategoriesNeedNoOptInAndDifferentCategoriesStaySeparate()
    {
        Write(1, 1, 1, Parent, RefineGold, Jump, RefineGold, Shutdown);
        Career career = Run().Careers.Single();
        PresentationGroup group = Assert.Single(PresentationGroup.Create(career.Working!, out _));
        Assert.Equal(Mining, group.Overview.Type);
        Assert.Equal(2, group.Parts.Count);
        Activity item = group.Overview.First;
        ActivityType future = (ActivityType)int.MaxValue;
        Assert.True(PresentationGroup.Compatible(new(future, item), new(future, item)));
        Assert.False(PresentationGroup.Compatible(new(future, item), new(Mining, item)));
        Assert.False(PresentationGroup.Compatible(new(Milestone, item), new(Milestone, item)));
        Assert.False(PresentationGroup.Compatible(new(Commerce, item), new(Construction, item)));
    }

    [Fact]
    public void RoutineSurveysOverStandaloneThresholdRespectMissionContinuity()
    {
        Write(1, 1, 1, Parent, Location, Contract, SurveyStart, CompleteSurvey, Jump,
            SurveyStart.Replace("12", "13").Replace("Alpha", "Beta"), CompleteSurvey.Replace("12", "13"),
            Jump.Replace("Beta", "Gamma"), SurveyStart.Replace("12", "14").Replace("Alpha", "Gamma"),
            CompleteSurvey.Replace("12", "14"), TurnIn, Shutdown);
        Career career = Run().Careers.Single();
        PresentationGroup group = Assert.Single(PresentationGroup.Create(career.Working!, out _));
        Assert.Equal(Missions, group.Overview.Type);
        Assert.Equal(2, group.Parts.Count);
        Assert.Equal(3, Observed(career).Actions.Findings[Discovery.Complete]);
        Assert.Equal(42, group.Overview.First.Work!.MissionId);
        string html = Report.Render(career);
        Assert.DoesNotContain("Mission 42", html);
        Assert.Contains("Run supplies", html);
        Assert.Single(Regex.Matches(html, "<summary>Missions · UTC"));
        CheckLinks(html);
    }

    [Fact]
    public void SameSiteCollectionCombinesResourcesAndPreservesSiteAndActivityBreaks()
    {
        const string body = """ "event":"ApproachBody","Body":"Alpha 1" """;
        Write(1, 1, 1, Parent, Location, body, Pickup, EncodedPickup, Jump, Jump.Replace("Beta", "Alpha"), body, Pickup,
            body.Replace("Alpha 1", "Alpha 2"), Pickup, Award, Jump, Pickup, Shutdown);
        Career career = Run().Careers.Single();
        List<PresentationGroup> groups = PresentationGroup.Create(career.Working!, out _);
        Assert.Equal([Gathering, Gathering, Combat, Gathering], groups.Select(g => g.Overview.Type));
        Assert.Equal(2, groups[0].Parts.Count);
        Assert.Equal(15, Observed(career).Actions.Operations.Counts[WorkKind.Gather].Quantity);
        string html = Report.Render(career);
        string first = html.Split("<summary>Material gathering · UTC")[1].Split("</details>")[0];
        Assert.Single(Regex.Matches(first, "iron · 6", RegexOptions.IgnoreCase));
        Assert.Contains("Encoded · 3", first);
        Assert.DoesNotContain("Materials Gathered", html);
        CheckLinks(html);
    }

    [Fact]
    public void ServicesAndEngineeringRespectTheirDomainBoundaries()
    {
        Write(1, 1, 1, Parent, Craft, Shutdown);
        Activity item = Run().Careers.Single().Working!.Activities.Single();
        ActivityBlock session = new(EngineeringWork, item);
        Activity another = item with { Modification = item.Modification! with { EngineerId = 99 } };
        Assert.False(PresentationGroup.Compatible(session, new(EngineeringWork, another)));
        ActivityBlock Service(WorkKind kind) => new(Services, item with { Work = new(kind) });
        Assert.True(PresentationGroup.Compatible(Service(WorkKind.Fines), Service(WorkKind.Fines)));
        Assert.False(PresentationGroup.Compatible(Service(WorkKind.Fines), Service(WorkKind.Bounties)));
    }

    [Fact]
    public void OutfittingHidesCodesButKeepsDistinctModelsAndExplicitRatings()
    {
        const string rack = """
            "event":"ModuleRetrieve","RetrievedItem":"$int_cargorack_size5_class1_name;","RetrievedItem_Localised":"Rack"
            """;
        Write(1, 1, 1, Parent, Supplier, rack, rack.Replace("class1", "class2"),
            rack.Replace("size5", "size6") + ""","RetrievedItemRating":"A" """,
            """ "event":"ModuleBuy","BuyItem":"$int_fuelscoop_size4_class5_name;" """, Shutdown);
        Career career = Run().Careers.Single();
        string html = Report.Render(career);
        Assert.DoesNotContain("class code", html);
        Assert.DoesNotContain("class1", html);
        Assert.DoesNotContain("int_cargorack", html);
        Assert.DoesNotContain("fuelscoop", html);
        Assert.Equal(2, Regex.Matches(html, "Size 5").Count);
        Assert.Contains("Size 6 · Rating A", System.Net.WebUtility.HtmlDecode(html));
        Assert.Single(Regex.Matches(html, "Rating [A-Z]"));
        Assert.Contains("class1", career.Working!.Activities[0].Module!.Models);
        CheckLinks(html);
    }
}
