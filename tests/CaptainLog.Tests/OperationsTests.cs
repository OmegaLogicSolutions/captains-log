using CaptainLog.Chronicle;
using static CaptainLog.Chronicle.WorkKind;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string Contract = """ "event":"MissionAccepted","MissionID":42,"Name":"Mission_Delivery","LocalisedName":"Run supplies","Faction":"Test Guild","DestinationSystem":"Alpha" """;
    private const string TurnIn = """ "event":"MissionCompleted","MissionID":42,"Reward":100,"MaterialsReward":[{"Name":"Iron","Category":"Raw","Count":3}],"CommodityReward":[{"Name":"Tea","Count":2}] """;
    private const string RefineGold = """ "event":"MiningRefined","Type":"$gold_name;" """;
    private const string SellGold = """ "event":"MarketSell","Type":"gold","Count":1,"TotalSale":80 """;
    private const string EmptyHold = """ "event":"Cargo","Vessel":"Ship","Count":0 """;

    private static Totals Observed(Career career)
    {
        Totals totals = new();
        totals.Include(career.Finalized);
        totals.Include(career.Working!.Summarize());
        CheckLinks(Report.Render(career));
        return totals;
    }

    private void VerifyReplay()
    {
        byte[] bytes = File.ReadAllBytes(State);
        Run(true);
        Assert.Equal(bytes, File.ReadAllBytes(State));
    }

    [Fact]
    public void ContractsAcrossShipsAndDaysPreserveStagesAndCommanderRewards()
    {
        Write(1, 1, 1, Parent, Contract, Contract, Shutdown);
        Run();
        Write(2, 1, 1, Parent.Replace("ShipID\":8", "ShipID\":9"),
            """ "event":"MissionRedirected","MissionID":42,"NewDestinationSystem":"Beta","NewObjective":"Return supplies" """,
            """ "event":"CargoDepot","MissionID":42,"UpdateType":"Deliver","Count":4,"ItemsDelivered":9 """,
            TurnIn, TurnIn, Shutdown);
        Career career = Run().Careers.Single();
        Mission m = career.Missions[42];
        Assert.Equal(8, m.Acceptance!.Vessel);
        Assert.Equal(9, m.Resolution!.Vessel);
        Assert.Equal("Beta", m.DestinationLocation?.SystemName);
        Assert.Equal("Return supplies", m.Objective);
        Assert.Equal(1, career.Finalized.Actions.Operations.Counts[Accepted].Count);
        Totals totals = Observed(career);
        OperationTotals ops = totals.Actions.Operations;
        Assert.Equal(1, ops.Completions["Cargo transport"]);
        Assert.Equal(100, ops.Counts[Completed].Credits);
        Assert.Equal(3, ops.Resources.Items.Single(i => i.Flow == Flow.MissionReward).Quantity);
        Assert.Equal(2, ops.Resources.Items.Single(i => i.Flow == Flow.CargoReward).Quantity);
        Assert.Equal(4, totals.ShipActions[9].Operations.Counts[DepotDelivery].Quantity);
        Assert.All(totals.ShipActions.Values, a => Assert.False(a.Operations.Counts.ContainsKey(Completed)));
        VerifyReplay();
    }

    [Fact]
    public void ListsAreObservationsAndTerminalEventsAreDistinctByIdentity()
    {
        const string list = """ "event":"Missions","Active":[{"MissionID":1},{"MissionID":2},{"MissionID":3}],"Complete":[{"MissionID":4}] """;
        const string failed = """ "event":"MissionFailed","MissionID":1 """;
        Write(1, 1, 1, Parent, list, list, """ "event":"Missions","Active":[] """, failed, failed,
            """ "event":"MissionAbandoned","MissionID":2 """, Contract, Contract.Replace("42", "43"), TurnIn,
            """ "event":"MissionCompleted","MissionID":5,"Name":"Mission_Unknown" """,
            """ "event":"MissionCompleted","Reward":900 """, Shutdown);
        Career c = Run().Careers.Single();
        var counts = Observed(c).Actions.Operations.Counts;
        Assert.Equal(2, counts[Accepted].Count);
        Assert.Equal(2, counts[Completed].Count);
        Assert.Equal(1, counts[Failed].Count);
        Assert.Equal(1, counts[Abandoned].Count);
        Assert.Equal(3, c.Missions.Values.Count(m => m.ListedActive));
        Assert.Null(c.Missions[3].Outcome);
        Assert.Null(c.Missions[4].Outcome);
        Assert.Null(c.Missions[5].Acceptance);
        Assert.DoesNotContain("Mission_Unknown", Report.Render(c));
    }

    [Fact]
    public void SameMissionNumberCannotJoinDifferentCareers()
    {
        Write(1, 1, 1, Parent, Contract, Shutdown);
        Write(2, 1, 1, Creation, TurnIn, Shutdown);
        History h = Run();
        Assert.Equal(2, h.Careers.Count);
        Assert.Null(h.Careers.First().Missions[42].Outcome);
        Assert.Null(h.Careers.Last().Missions[42].Acceptance);
    }

    [Fact]
    public void ProductionSurvivesReplayAndOnlyTraceableSalesAreMarked()
    {
        const string prospect = """ "event":"ProspectedAsteroid","Materials":[{"Name":"Silver","Proportion":45}],"Content_Localised":"High" """;
        Write(1, 1, 1, Parent, Location, prospect, prospect, EmptyHold, RefineGold,
            """ "event":"MiningRefined","Type":"Platinum" """,
            """ "event":"Cargo","Vessel":"Ship","Count":2 """, SellGold, SellGold, Shutdown);
        Run();
        Write(2, 1, 1, Parent.Replace("ShipID\":8", "ShipID\":9"), Jump, EmptyHold, RefineGold,
            """ "event":"CollectCargo","Type":"Gold" """, SellGold, Shutdown);
        Career c = Run().Careers.Single();
        Totals totals = Observed(c);
        var ops = totals.Actions.Operations;
        Assert.Equal(2, ops.Counts[Prospect].Count);
        Assert.Equal(3, ops.Counts[Refine].Quantity);
        Assert.Equal(2, ops.Resources.Items.Single(i => i.Flow == Flow.Refined && i.Name == "Gold").Quantity);
        Assert.Equal(2, totals.ShipActions[8].Operations.Counts[Refine].Quantity);
        Assert.Equal(1, totals.ShipActions[9].Operations.Counts[Refine].Quantity);
        Assert.Equal(80, ops.Counts[MinedSale].Credits);
        Assert.Equal(240, totals.Actions.Counts[ActionKind.MarketSale].Credits);
        Assert.Contains("Silver", Report.Render(c));
        VerifyReplay();
    }

    [Fact]
    public void MaterialSourcesDoNotNetConsumptionOrCountSnapshots()
    {
        const string inventory = """ "event":"Materials","Raw":[{"Name":"Iron","Count":200}] """;
        Write(1, 1, 1, Parent, inventory, inventory,
            """ "event":"MaterialCollected","Name":"Iron","Count":3,"Category":"Raw" """,
            """ "event":"MaterialCollected","Name":"Alloy","Count":2,"Category":"Manufactured" """,
            """ "event":"MaterialCollected","Name":"Data","Count":1,"Category":"Encoded" """,
            """ "event":"CollectItems","Name":"Sample","Count":2 """,
            """ "event":"MaterialCollected","Name":"Unknown" """, Shutdown);
        Run();
        Write(1, 2, 1, Parent, inventory,
            """ "event":"MaterialTrade","Paid":{"Material":"Iron","Quantity":2},"Received":{"Material":"Tin","Quantity":1} """,
            """ "event":"MaterialDiscarded","Name":"Iron","Count":1 """,
            """ "event":"EngineerCraft","Ingredients":[{"Name":"Tin","Count":2}] """,
            """ "event":"Synthesis","Materials":[{"Name":"Iron","Count":4}] """, TurnIn, TurnIn, Shutdown);
        Career c = Run().Careers.Single();
        var ops = Observed(c).Actions.Operations;
        Assert.Equal(8, ops.Counts[Gather].Quantity);
        var items = ops.Resources.Items;
        Assert.Equal(["Raw", "Manufactured", "Encoded", "Odyssey"], items.Where(i => i.Flow == Flow.Collected).Select(i => i.Category));
        Assert.Equal(2, items.Single(i => i.Flow == Flow.TradePaid).Quantity);
        Assert.Equal(1, items.Single(i => i.Flow == Flow.TradeReceived).Quantity);
        Assert.Equal(1, items.Single(i => i.Flow == Flow.Discarded).Quantity);
        Assert.Equal(2, items.Single(i => i.Flow == Flow.Engineering).Quantity);
        Assert.Equal(4, items.Single(i => i.Flow == Flow.Synthesis).Quantity);
        Assert.Equal(3, items.Single(i => i.Flow == Flow.MissionReward).Quantity);
        VerifyReplay();
    }

    [Fact]
    public void ServicesKeepPaymentsSeparateAndEmptySlotsAreNotModules()
    {
        Write(1, 1, 1, Parent,
            """ "event":"SearchAndRescue","Name":"Pod","Count":2,"Reward":10 """,
            """ "event":"PayFines","Amount":20 """,
            """ "event":"PayBounties","Amount":50 """,
            """ "event":"ModuleSwap","FromItem":"Null","ToItem":null """,
            """ "event":"ModuleSwap","FromItem":"rack","FromItem_Localised":"Cargo Rack","ToItem":"Null" """,
            """ "event":"ModuleSwap","FromItem":"Shield","ToItem":"Rack" """, Shutdown);
        Career c = Run().Careers.Single();
        var actions = Observed(c).Actions;
        Assert.Equal(2, actions.Counts[ActionKind.ModuleChange].Count);
        Assert.Equal(10, actions.Operations.Counts[Rescue].Credits);
        Assert.Equal(20, actions.Operations.Counts[Fines].Credits);
        Assert.Equal(50, actions.Operations.Counts[Bounties].Credits);
        string html = Report.Render(c);
        Assert.Contains("Moved Cargo Rack to an empty slot", html);
        Assert.Contains("Swapped Shield and Rack", html);
        Assert.DoesNotContain("and Null", html);
    }

    [Fact]
    public void ContradictoryInventoryBreaksMiningProvenance()
    {
        Write(1, 1, 1, Parent, EmptyHold, RefineGold,
            """ "event":"Cargo","Vessel":"Ship","Count":1,"Inventory":[{"Name":"Silver","Count":1}] """,
            SellGold, Shutdown);
        var actions = Observed(Run().Careers.Single()).Actions;
        Assert.False(actions.Operations.Counts.ContainsKey(MinedSale));
        Assert.Equal(1, actions.Operations.Counts[Refine].Quantity);
        Assert.Equal(1, actions.Counts[ActionKind.MarketSale].Quantity);
    }

    [Theory]
    [InlineData("PassengerVIP", "Passenger transport")]
    [InlineData("Evacuation", "Rescue and evacuation")]
    [InlineData("Research", "Exploration and research")]
    [InlineData("OnFoot", "Settlement and on-foot operations")]
    public void CategoriesCanBeObservedAtTurnIn(string family, string expected)
    {
        Write(1, 1, 1, Parent, TurnIn + $",\"Name\":\"Mission_{family}\"", Shutdown);
        Assert.Equal(1, Observed(Run().Careers.Single()).Actions.Operations.Completions[expected]);
    }

    [Fact]
    public void VersionSixNeedsExplicitReconstructionWithBackup()
    {
        Write(1, 1, 1, Parent, Contract, TurnIn, Shutdown);
        Directory.CreateDirectory(Output);
        File.WriteAllText(State, """{"Version":6}""");
        byte[] original = File.ReadAllBytes(State);
        Assert.Contains("Full Rebuild", Assert.Throws<InvalidDataException>(() => Run()).Message);
        Assert.Equal(original, File.ReadAllBytes(State));
        History rebuilt = Run(true);
        Assert.Equal(15, rebuilt.Version);
        Assert.Equal(original, File.ReadAllBytes(Directory.GetFiles(Path.Combine(Output, "backups")).Single()));
        Assert.Equal(Completed, rebuilt.Careers.Single().Missions[42].Outcome);
    }
}
