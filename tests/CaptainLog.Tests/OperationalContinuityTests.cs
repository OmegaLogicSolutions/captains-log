using CaptainLog.Chronicle;
using static CaptainLog.Chronicle.ActivityType;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string FinePayment = """ "event":"PayFines","Amount":100 """;
    private const string TradeAdvance = """ "event":"Promotion","Trade":5 """;

    [Fact]
    public void MixedLoadsAndPartialDeliveriesRetainIndividualContractsAndPayments()
    {
        string gold = Buy.Replace("steel", "gold").Replace("Steel", "Gold");
        string delivery = SteelDelivery.Replace("42", "43").Replace("Steel", "Gold");
        Write(1, 1, 1, Parent, Supplier, Buy, gold, Station, Contract, SteelDelivery.Replace(":8", ":3"),
            TradeAdvance, Contract.Replace("42", "43"), delivery.Replace(":8", ":10"),
            Supplier, Buy, FinePayment, Station, SteelDelivery.Replace(":8", ":13"),
            TurnIn, TurnIn.Replace("42", "43"), Shutdown);

        Career career = Run().Careers.Single();
        PresentationGroup group = Assert.Single(PresentationGroup.Create(career.Working!, out _));
        Assert.Equal(Missions, group.Overview.Type);
        Assert.Equal(career.Working!.Activities, group.Timeline.SelectMany(p => p.Items));
        Assert.Equal(3, group.Overview.Items.Count(a => a.Kind == ActionKind.Purchase));
        Assert.Equal(2, group.Overview.Summary.Operations.Counts[WorkKind.Completed].Count);
        Totals totals = Observed(career);
        Assert.Equal(900, totals.ShipActions[8].Counts[ActionKind.Purchase].Credits);
        Assert.Equal(24, totals.Actions.Counts[ActionKind.Purchase].Quantity);
        Assert.Equal(26, totals.Actions.Operations.Counts[WorkKind.DepotDelivery].Quantity);
        Assert.Equal(100, totals.Actions.Operations.Counts[WorkKind.Fines].Credits);
        Assert.Equal(1, totals.Actions.Counts[ActionKind.Promotion].Count);
        string html = Report.Render(career);
        string details = html.Split("<summary>Missions · UTC · ")[1].Split("</details>")[0];
        Assert.Equal(3, details.Split("Possible mission supply").Length - 1);
        Assert.Contains("300 cr at Hub", details);
        Assert.Contains("Gold", details);
        Assert.Contains("Accepted", details);
        Assert.Contains("href=\"#event-", details);
        Assert.Contains("#vessel-8", details);
        Assert.Contains("Promotion", details);
        Assert.Contains("Fines paid · 100 cr", details);
        Assert.True(details.IndexOf("Promotion", StringComparison.Ordinal) < details.IndexOf("Fines paid", StringComparison.Ordinal));
        Assert.DoesNotContain("<summary>Promotion · UTC", html);
        Assert.DoesNotContain("<summary>Fines paid · UTC", html);
    }

    [Fact]
    public void PartialDeliveriesAndCombinedLoadsDoNotRequireAnExactTransaction()
    {
        Write(1, 1, 1, Parent, Contract, Supplier, Buy, Station,
            SteelDelivery.Replace(":8", ":2"), SteelDelivery.Replace(":8", ":6"),
            SellGold, Supplier, Buy, Buy, Station, SteelDelivery.Replace(":8", ":16"), TurnIn, Shutdown);
        Career career = Run().Careers.Single();
        List<PresentationGroup> groups = PresentationGroup.Create(career.Working!, out _);
        Assert.Equal([Missions, Commerce, Missions], groups.Select(g => g.Overview.Type));
        Assert.Equal(3, Report.Render(career).Split("Possible mission supply").Length - 1);
        Assert.Equal(80, Observed(career).Actions.Counts[ActionKind.MarketSale].Credits);
    }

    [Fact]
    public void ObservationsBridgeHaulingButDoNotHideStandaloneEventsOrLosses()
    {
        Write(1, 1, 1, Parent, TradeAdvance, Station, Contribution, FinePayment, TradeAdvance, Contribution,
            Contract, """ "event":"Died" """, TurnIn, FinePayment, Shutdown);
        Career career = Run().Careers.Single();
        List<PresentationGroup> groups = PresentationGroup.Create(career.Working!, out _);
        Assert.Equal([Milestone, Construction, Missions, Milestone, Milestone, Missions, Services],
            groups.Select(g => g.Overview.Type));
        Assert.Equal(4, groups[1].Timeline.Count);
        string html = Report.Render(career);
        Assert.Contains("<summary>Promotion · UTC", html);
        Assert.Contains("<summary>Fines paid · UTC", html);
        string hauling = html.Split("<summary>Construction · UTC · ")[1].Split("</details>")[0];
        Assert.Contains("Fines paid · 100 cr", hauling);
        Assert.Contains("Promotion", hauling);
        Assert.Contains("UTC", hauling);
        Assert.Equal(200, Observed(career).Actions.Operations.Counts[WorkKind.Fines].Credits);
    }

    [Fact]
    public void IndependentWorkPreventsSpeculativePurchaseAssociation()
    {
        Write(1, 1, 1, Parent, Contract, Supplier, Buy, FinePayment, SellGold,
            SteelDelivery, Station, Contribution, SteelDelivery, SurveyStart, World, TurnIn, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal([Missions, Procurement, Services, Commerce, Missions, Construction, Missions, Exploration, Missions],
            PresentationGroup.Create(career.Working!, out _).Select(g => g.Overview.Type));
        Assert.DoesNotContain("Possible mission supply", Report.Render(career));
        CheckLinks(Report.Render(career));
    }
}
