using CaptainLog.Chronicle;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string Buy = """
        "event":"MarketBuy","Type":"steel","Type_Localised":"Steel","Count":8,"TotalCost":300
        """;
    private const string Sell = """
        "event":"MarketSell","Type":"steel","Count":3,"TotalSale":210,"AvgPricePaid":0
        """;
    private const string Depot = """
        "event":"ColonisationConstructionDepot","MarketID":4000000000,"ConstructionProgress":0.72
        """;
    private const string Contribution = """
        "event":"ColonisationContribution","MarketID":4000000000,"Contributions":[{"Name":"$Steel_name;","Name_Localised":"Steel","Amount":5}]
        """;
    private const string Station = """
        "event":"Docked","MarketID":4000000000,"StationName":"Port <East>","StarSystem":"Beta"
        """;
    private const string Award = """
        "event":"FactionKillBond","Reward":200,"AwardingFaction":"A&B","VictimFaction":"<West>"
        """;
    private const string Loss = "\"event\":\"Died\"";
    private const string Recovered = "\"event\":\"Resurrect\",\"Option\":\"rebuy\",\"Cost\":70";

    [Fact]
    public void SnapshotsEstablishContextWithoutAccomplishments()
    {
        Write(1, 1, 1, Parent, Depot, """
            "event":"Rank","Trade":7,"Soldier":3,"Federation":1,"CQC":8
            """, """
            "event":"Statistics","Trading":{"Highest_Single_Transaction":87}
            """, """
            "event":"Loadout","ShipID":8,"Modules":[{"Engineering":{"Level":5}}]
            """, "\"event\":\"Cargo\",\"Count\":3", "\"event\":\"Market\"", Shutdown);
        Career career = Run().Careers.Single();
        Assert.Null(career.Working);
        Assert.Equal("Tycoon", career.Context.Ranks["Trade"]);
        Assert.Equal(87m, career.Context.HighestTransaction);
        Write(2, 2, 1, Identity, """
            "event":"Promotion","Explore":3,"Explore_Localised":"Survey <III>","Trade":8
            """, Shutdown);
        career = Run().Careers.Single();
        Assert.Equal(2, career.Working!.Summarize().Actions.Counts[Promotion].Count);
        Assert.Contains("Survey &lt;III&gt;", Report.Render(career));
        Assert.DoesNotContain("Interstellar itinerary", Report.Render(career));
    }

    [Fact]
    public void AcquisitionNamingAndEngineeringRemainOnOneProfile()
    {
        Write(1, 1, 1, Parent, """
            "event":"ShipyardBuy","ShipType":"adder"
            """, """
            "event":"ShipyardNew","NewShipID":9,"ShipType":"adder"
            """, """
            "event":"SetUserShipName","ShipID":9,"UserShipName":"Nova","UserShipId":"A-9"
            """, """
            "event":"EngineerCraft","Quality":1,"Level":3,"BlueprintName":"FSD_LongRange"
            """, """
            "event":"Loadout","ShipID":9,"Modules":[{"Engineering":{"Level":3}}]
            """, """
            "event":"ShipyardSell","SellShipID":8,"ShipPrice":900
            """, Shutdown);
        Career career = Run().Careers.Single();
        Totals totals = career.Working!.Summarize();
        Assert.Equal(2, career.Fleet.Count);
        Assert.Equal("Nova", career.Fleet[9].Name);
        Assert.Equal("A-9", career.Fleet[9].Ident);
        Assert.Equal(1, totals.Actions.Counts[Acquisition].Count);
        Assert.Equal(1, totals.ShipActions[9].Counts[Engineering].Count);
        Assert.Equal(900m, totals.ShipActions[8].Counts[Sale].Credits);
        Assert.Contains("FSD Long Range", Report.Render(career));
    }

    [Fact]
    public void AuxiliaryIsNestedOnlyUnderObservedParents()
    {
        Write(1, 1, 1, Parent, Launch, Dock, """
            "event":"ShipyardSwap","ShipID":12,"ShipType":"adder"
            """, Launch, Dock, """
            "event":"Loadout","ShipID":31,"Ship":"testbuggy","ShipName":"Unlinked"
            """, Shutdown);
        Career career = Run().Careers.Single();
        Assert.True(career.Fleet[19].Parents.SetEquals([8, 12]));
        string html = Report.Render(career);
        Assert.Equal(2, html.Split("Auxiliary vehicle").Length - 1);
        Assert.DoesNotContain("Unlinked", html);
        Assert.DoesNotContain("<summary>Nomad", html);
        Assert.Single(html.Split("id=\"vessel-19\"").Skip(1));
        Assert.Contains("href=\"#vessel-19\"", html);
    }

    [Fact]
    public void FreightCrossesFilesAndFinalizesOnceWithIdenticalRebuild()
    {
        string first = Write(1, 1, 1, Parent, Location, Buy, Shutdown);
        Run();
        using (File.Open(first, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Write(1, 3, 1, Parent, Jump, Station, Sell, Contribution, Depot, Award, Shutdown);
            Career career = Run().Careers.Single();
            Assert.Empty(career.Finalized.Actions.Counts);
            PurchaseContext supplier = Assert.Single(career.Working!.Activities.Single(a => a.Kind == MarketSale).Suppliers!);
            Assert.Equal("Alpha", supplier.Site.SystemName);
            Assert.Equal(300, supplier.Expenditure);
            string html = Report.Render(career);
            Assert.Single(html.Split("<article>").Skip(1));
            Assert.Contains("Port &lt;East&gt;", html);
            Assert.Contains("72%", html);
            Assert.DoesNotContain("profit", html);
            Assert.Contains("Alpha → Beta", html);
            Write(2, 1, 1, Parent, Station, Contribution, Depot.Replace("0.72", "0.9"), Shutdown);
            career = Run().Careers.Single();
            Assert.Equal(5, career.Finalized.Actions.Projects[4000000000].Tonnes["STEEL"]);
            Assert.Equal(300m, career.Finalized.ShipActions[8].Counts[Purchase].Credits);
            Assert.Equal(210m, career.Finalized.Actions.Counts[MarketSale].Credits);
            Assert.Equal(200m, career.Finalized.Actions.Counts[Bond].Credits);
            Write(3, 1, 1, Parent, Shutdown);
            career = Run().Careers.Single();
            Assert.Equal(10, career.Finalized.ShipActions[8].Projects[4000000000].Tonnes["STEEL"]);
            Assert.Equal(2, career.Entries.Count);
            Assert.Contains("90%", Report.Render(career));
        }
        byte[] staged = File.ReadAllBytes(State);
        Run(true);
        Assert.Equal(staged, File.ReadAllBytes(State));
    }

    [Fact]
    public void UnknownCostAndDifferentVesselsDoNotEstablishCargoProvenance()
    {
        Write(1, 1, 1, Parent, Location, Buy.Replace(",\"TotalCost\":300", ""), """
            "event":"ShipyardSwap","ShipID":2,"ShipType":"adder"
            """, Jump, Sell, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Null(career.Working!.Activities.Last().Suppliers);
        Assert.Null(career.Working.Activities.First().Credits);
        Assert.DoesNotContain("profit", Report.Render(career));
        Assert.False(career.Working.Summarize().ShipActions[2].Counts.ContainsKey(Purchase));
    }

    [Fact]
    public void AwardsRedemptionsAndConfirmedKillsAreIndependent()
    {
        Write(1, 1, 1, Parent, """
            "event":"SupercruiseDestinationDrop","Type":"$Warzone_PointRace_High:#index=1;"
            """, Award, Award, """
            "event":"Bounty","TotalReward":40,"Rewards":[{"Reward":40}]
            """, """
            "event":"RedeemVoucher","Type":"CombatBond","Amount":400
            """, """
            "event":"RedeemVoucher","Type":"bounty","Amount":40
            """, "\"event\":\"PVPKill\"", Shutdown);
        Career career = Run().Careers.Single();
        Totals totals = career.Working!.Summarize();
        Assert.Equal(1, totals.Actions.Counts[Participation].Count);
        Assert.Equal(2, totals.Actions.Counts[Bond].Count);
        Assert.Equal(1, totals.Actions.Counts[PlayerKill].Count);
        Assert.Equal(40m, totals.Actions.Counts[Bounty].Credits);
        Assert.Equal(400m, totals.Actions.Counts[BondRedemption].Credits);
        Assert.False(totals.ShipActions[8].Counts.ContainsKey(BountyRedemption));
        string html = Report.Render(career);
        Assert.Contains("A&amp;B", html);
        Assert.Contains("&lt;West&gt;", html);
        Assert.DoesNotContain("victory", html);
    }

    [Fact]
    public void WalkingAndRebuyRespectControlAndCareerBoundaries()
    {
        Write(1, 1, 1, Parent, Loss, Recovered, """
            "event":"Loadout","ShipID":8
            """, Award, """
            "event":"Disembark","ID":8
            """, Award, Loss, Shutdown);
        Write(2, 1, 1, Parent.Replace("\"A\"", "\"B\""), Buy, Shutdown);
        History history = Run();
        Totals totals = history.Careers[0].Working!.Summarize();
        Assert.Equal(2, totals.Actions.Counts[Death].Count);
        Assert.Equal(1, totals.ShipActions[8].Counts[Destruction].Count);
        Assert.Equal(70m, totals.ShipActions[8].Counts[Rebuy].Credits);
        Assert.Equal(1, totals.ShipActions[8].Counts[Bond].Count);
        Assert.Equal(2, totals.Actions.Counts[Bond].Count);
        Assert.Contains("on foot", Report.Render(history.Careers[0]));
        Assert.Single(history.Careers[1].Working!.Summarize().Actions.Counts);
    }

    [Fact]
    public void SingleFreightJourneyIsNarratedInOrderWithoutInferringIntent()
    {
        Write(1, 1, 1, Parent, Location, Buy, Jump, Station, Contribution, Depot, Shutdown);
        string html = Report.Render(Run().Careers.Single());
        Assert.Contains("Purchased 8 t of commodities for 300 cr at Alpha.", html);
        Assert.Contains("expenditure · 8 t · 300 cr", html);
        Assert.Contains("delivered 5 t of construction materials to Port &lt;East&gt; in Beta", html);
        Assert.Contains("last observed project progress 72%", html);
        Assert.DoesNotContain("Commerce", html);
        Assert.Contains("Alpha → Beta", html);
        Assert.DoesNotContain("purchased for construction", html);
    }

    [Fact]
    public void UnmatchedZoneAndTaxiDeathConferNoShipAccomplishment()
    {
        Write(1, 1, 1, Parent, """
            "event":"SupercruiseDestinationDrop","Type":"$Warzone_PointRace_Low:#index=1;"
            """, "\"event\":\"SupercruiseEntry\"", Award, Loss + ",\"Taxi\":true", Recovered, Shutdown);
        Totals totals = Run().Careers.Single().Working!.Summarize();
        Assert.False(totals.Actions.Counts.ContainsKey(Participation));
        Assert.False(totals.Actions.Counts.ContainsKey(Destruction));
        Assert.False(totals.ShipActions[8].Counts.ContainsKey(Rebuy));
        Assert.Equal(1, totals.Actions.Counts[Death].Count);
    }

    [Fact]
    public void FailedFinalizationPreservesOpenDayAndRetriesWithoutDoubleCounting()
    {
        Write(1, 1, 1, Parent, Station, Contribution, Buy, Award, Shutdown);
        Run();
        byte[] original = File.ReadAllBytes(State);
        Write(2, 1, 1, Parent, Sell, Shutdown);
        using (File.Create(State + ".tmp"))
        {
            Assert.ThrowsAny<IOException>(() => Run());
        }
        Assert.Equal(original, File.ReadAllBytes(State));
        Career career = Run().Careers.Single();
        Assert.Single(career.Entries);
        Assert.Equal(5, career.Finalized.Actions.Counts[Delivery].Quantity);
        Assert.Equal(1, career.Finalized.Actions.Counts[Purchase].Count);
        Assert.Equal(1, career.Finalized.Actions.Counts[Bond].Count);
        Assert.Equal(1, career.Working!.Summarize().Actions.Counts[MarketSale].Count);
    }
}
