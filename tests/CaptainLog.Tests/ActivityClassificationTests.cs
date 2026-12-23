using CaptainLog.Chronicle;
using static CaptainLog.Chronicle.ActivityType;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string SteelDelivery = """
        "event":"CargoDepot","MissionID":42,"UpdateType":"Deliver","CargoType":"Steel","Count":8
        """;

    [Fact]
    public void IncomeRetainsUnitsAndSharesWithoutAddingBonusesTwice()
    {
        const string maps = """
            "event":"MultiSellExplorationData","Discovered":["A","A"],"Bonus":5,"TotalEarnings":105
            """;
        const string biology = """
            "event":"SellOrganicData","BioData":[{"Value":50,"Bonus":20}]
            """;
        const string voucher = """
            "event":"RedeemVoucher","Type":"bounty","Amount":80,"BrokerPercentage":25,"Factions":[{"Faction":"Union","Amount":60},{"Faction":"Guild","Amount":20}]
            """;
        const string bond = """
            "event":"RedeemVoucher","Type":"CombatBond","Amount":90,"Faction":"League"
            """;
        Write(1, 1, 1, Parent, Supplier, maps, maps, biology, biology, voucher, voucher, bond, bond,
            bond.Replace("League", "Alliance"), Shutdown);
        Career career = Run().Careers.Single();
        List<PresentationGroup> groups = PresentationGroup.Create(career.Working!, out _);
        Assert.Equal([CartographicIncome, BiologicalIncome, BountyIncome, BondIncome], groups.Select(g => g.Overview.Type));
        string html = Report.Render(career);
        Assert.Contains("4 systems listed under discoveries · 210 cr", html);
        Assert.Contains("Discovery bonuses · 10 cr", html);
        Assert.Contains("2 specimens · 140 cr", html);
        Assert.Contains("Union · 120 cr", html);
        Assert.Contains("Guild · 40 cr", html);
        Assert.Contains("Broker percentage · 25%", html);
        Assert.Contains("League<br>180 cr", html);
        Assert.Contains("Alliance<br>90 cr", html);
        Assert.Equal(160, Observed(career).Actions.Counts[ActionKind.BountyRedemption].Credits);
    }

    [Fact]
    public void MatchedSupplyRetainsPurchaseAndContractEvidence()
    {
        Write(1, 1, 1, Parent, Contract.Replace("Mission_Delivery", "Mission_Collect"), Supplier, Buy,
            """ "event":"MaterialCollected","Category":"Encoded","Name":"data","Count":1 """,
            Jump, SteelDelivery, TurnIn, Shutdown);
        Career career = Run().Careers.Single();
        ActivityBlock block = Assert.Single(PresentationGroup.Create(career.Working!, out ActivityBlock? pickups)).Overview;
        Assert.NotNull(pickups);
        Assert.Equal(Missions, block.Type);
        Assert.Equal(8, block.Items.Single(i => i.Kind == ActionKind.Purchase).Evidence.Vessel);
        Assert.Equal(300, Observed(career).ShipActions[8].Counts[ActionKind.Purchase].Credits);
        string html = Report.Render(career);
        Assert.Contains("Possible mission supply", html);
        Assert.Contains("8 t", html);
        Assert.Contains("300 cr at Hub", html);
        Assert.Contains("Missions completed", html);
        Assert.Contains("#vessel-8", html);
        Assert.Contains("href=\"#event-", html);
    }

    [Theory]
    [InlineData(Buy)]
    [InlineData(EmptyHold)]
    [InlineData(SellGold)]
    [InlineData("\"event\":\"CargoDepot\",\"MissionID\":42,\"UpdateType\":\"Collect\",\"CargoType\":\"Steel\",\"Count\":8")]
    public void AmbiguousOrInterruptedPurchaseStaysIndependent(string interruption)
    {
        Write(1, 1, 1, Parent, Contract, Supplier, Buy, interruption, SteelDelivery, TurnIn, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Contains(PresentationGroup.Create(career.Working!, out _), g => g.Overview.Type == Procurement);
        Assert.DoesNotContain("Possible mission supply", Report.Render(career));
        CheckLinks(Report.Render(career));
    }

    [Theory]
    [InlineData("Steel", 7)]
    [InlineData("", 8)]
    public void IncompleteMatchDoesNotAttributeSupply(string cargo, int amount)
    {
        Write(1, 1, 1, Parent, Contract, Supplier, Buy,
            SteelDelivery.Replace("Steel", cargo).Replace(":8", $":{amount}"), TurnIn, Shutdown);
        Career career = Run().Careers.Single();
        Assert.DoesNotContain("Possible mission supply", Report.Render(career));
        Assert.Contains(PresentationGroup.Create(career.Working!, out _), g => g.Overview.Type == Procurement);
    }

    [Fact]
    public void RoutineActionsConsolidateWhileMilestonesAndUnrelatedCommerceSplitMissions()
    {
        const string rank = """ "event":"PowerplayRank","Rank":2,"Power":"Test" """;
        const string promotion = """ "event":"Promotion","Combat":2 """;
        Write(1, 1, 1, Parent, rank, rank, promotion, promotion, Contract, Supplier, Buy,
            SteelDelivery.Replace("Steel", "Gold"), TurnIn, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal([Routine, Milestone, Milestone, Missions, Procurement, Missions],
            PresentationGroup.Create(career.Working!, out _).Select(g => g.Overview.Type));
        Assert.DoesNotContain("Possible mission supply", Report.Render(career));
        Assert.Equal(2, Report.Render(career).Split("<summary>Promotion · UTC").Length - 1);
    }
}
