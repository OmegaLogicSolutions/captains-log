using CaptainLog.Chronicle;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    private const string Supplier = """
        "event":"Docked","StationName":"Hub","StationType":"Orbis","MarketID":42,"StarSystem":"Beta"
        """;
    private const string Zone = """
        "event":"SupercruiseDestinationDrop","Type":"$Warzone_PointRace_High:#index=1;"
        """;
    private const string Craft = """
        "event":"EngineerCraft","Slot":"Left","Module":"laser","BlueprintName":"Efficient","BlueprintID":4,"Level":1,"Quality":1
        """;

    [Fact]
    public void HaulingContinuesThroughTravelAndStopsAtCombat()
    {
        string mixed = Contribution.Replace("5}]", """5},{"Name":"$CoPPer;","Amount":2},{"Name":"Steel","Amount":0}]""");
        Write(1, 1, 1, Parent, Supplier, Buy, Station, mixed, Jump,
            Supplier.Replace("Hub", "North").Replace("42", "43"), Buy, "\"event\":\"RefuelAll\"",
            Station.Replace("4000000000", "123").Replace("East", "West"),
            Contribution.Replace("4000000000", "123"), Zone, Award, Station, Contribution, Shutdown);
        Career career = Run().Careers.Single();
        Day day = career.Working!;
        List<ActivityBlock> blocks = ActivityBlock.Consolidate(day);
        Assert.Equal([ActivityType.Construction, ActivityType.Combat, ActivityType.Construction], blocks.Select(b => b.Type));
        Assert.Equal(2, blocks[0].Summary.Projects.Count);
        Assert.All(blocks[0].Summary.Projects.Values, p => Assert.Equal(1, p.Deliveries));
        Assert.Equal(2, blocks[0].Summary.Counts[Delivery].Count);
        Totals totals = day.Summarize();
        Assert.Equal(3, totals.Actions.Counts[Delivery].Count);
        Assert.Equal(4, totals.Actions.MaterialLines);
        Assert.Equal(17, totals.Actions.Counts[Delivery].Quantity);
        Assert.Equal(2, totals.Actions.Commodities.Tonnes["COPPER"]);
        Assert.Equal(totals.Actions.Counts[Delivery], totals.ShipActions[8].Counts[Delivery]);
        string html = Report.Render(career);
        Assert.Contains("Hub in Beta, North in Beta", html);
        Assert.DoesNotContain("Commerce", html);
        Assert.Matches("delivered 12 t.*credited enemy ship destruction.*delivered 5 t", html);
    }

    [Fact]
    public void CarrierIdentityAndOpenDaySurviveRestart()
    {
        string carrier = Supplier.Replace("Orbis", "FleetCarrier").Replace("Hub", "ABC-123");
        Write(1, 1, 1, Parent, carrier, Station, Buy, Shutdown);
        Run();
        Write(1, 2, 1, Parent, Sell + ",\"MarketID\":42", carrier, Buy, Station, Sell, Buy, Shutdown);
        Career career = Run().Careers.Single();
        List<ActivityBlock> blocks = ActivityBlock.Consolidate(career.Working!);
        Assert.Equal([ActivityType.Carrier, ActivityType.Procurement], blocks.Select(b => b.Type));
        Assert.Equal(600, blocks[0].Summary.Counts[Purchase].Credits);
        Assert.Equal(420, blocks[0].Summary.Counts[MarketSale].Credits);
        string html = Report.Render(career);
        Assert.Contains("Fleet Carrier Logistics", html);
        Assert.Contains("Purchases at fleet carrier ABC-123 in Beta → Sold at Port &lt;East&gt;", html);
        Assert.Contains("Commodity sales to fleet carriers · 3 t · gross proceeds 210 cr", html);
        Assert.Contains("Commodity sales to other markets · 3 t · gross proceeds 210 cr", html);
        byte[] state = File.ReadAllBytes(State);
        Assert.Equal(html, Report.Render(Run(true).Careers.Single()));
        Assert.Equal(state, File.ReadAllBytes(State));
    }

    [Fact]
    public void IdenticalDropsHaveDistinctEngagementsAndRedemptions()
    {
        Write(1, 1, 1, Parent, Location, Zone, Award, Award, "\"event\":\"SupercruiseEntry\"", Zone, Award,
            "\"event\":\"CapShipBond\",\"Reward\":90",
            "\"event\":\"RedeemVoucher\",\"Type\":\"CombatBond\",\"Amount\":690",
            "\"event\":\"CommunityGoalReward\",\"Reward\":500", Shutdown);
        Day day = Run().Careers.Single().Working!;
        ActivityBlock[] combat = ActivityBlock.Consolidate(day).Where(b => b.Type == ActivityType.Combat).ToArray();
        Assert.Equal(2, combat.Length);
        Assert.NotEqual(combat[0].First.Engagement, combat[1].First.Engagement);
        Assert.All(combat[0].Items, a => Assert.Equal(combat[0].First.Engagement, a.Engagement));
        Accomplishments facts = day.Summarize().Actions;
        Assert.Equal(3, facts.Counts[CreditedDestruction].Count);
        Assert.Equal(600, facts.Counts[Bond].Credits);
        Assert.Equal(90, facts.Counts[CapitalBond].Credits);
        Assert.Equal(690, facts.Counts[BondRedemption].Credits);
        Assert.Equal(500, facts.Counts[GoalReward].Credits);
    }

    [Fact]
    public void GradeCompletionTracksSlotsReplacementsBlueprintsAndEffects()
    {
        string partial = Craft.Replace("Quality\":1", "Quality\":0.5");
        string effect = ",\"ExperimentalEffect\":\"special\"";
        Write(1, 1, 1, Parent, partial, Craft, Craft + effect + ",\"ApplyExperimentalEffect\":\"special\"", Craft.Replace("Level\":1", "Level\":2") + effect,
            Craft.Replace("Left", "Right"), "\"event\":\"ModuleBuy\",\"Slot\":\"Left\",\"BuyItem_Localised\":\"Recon\"",
            Craft, Craft.Replace("Efficient", "LongRange").Replace("ID\":4", "ID\":5"), Shutdown);
        Career career = Run().Careers.Single();
        Day day = career.Working!;
        Assert.Equal(5, day.Summarize().Actions.Counts[Engineering].Count);
        Assert.Equal(1, day.Summarize().Actions.Counts[Experimental].Count);
        Assert.Equal(4, day.Activities.Where(a => a.Kind == Engineering).Select(a => a.Modification!.Instance).Distinct().Count());
        string html = Report.Render(career);
        Assert.Contains("Grade 1 → 2", html);
        Assert.Contains("purchased Recon for", html);
        Assert.Contains("Long Range", html);
    }

    [Fact]
    public void CrossDaySupplyDoesNotRewriteProcurementOrRepeatItsCost()
    {
        Write(1, 1, 1, Parent, Supplier, Buy, Shutdown);
        Career first = Run().Careers.Single();
        string entry = Report.Complete(first, first.Working!, first.Working!.Summarize()).Html;
        Assert.Contains("Procurement", entry);
        Write(2, 1, 1, Parent, Station, Contribution, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(entry, Assert.Single(career.Entries).Html);
        Activity delivery = Assert.Single(career.Working!.Activities);
        PurchaseContext source = Assert.Single(delivery.Suppliers!);
        Assert.Equal(new MarketSite(42, "Hub", "Beta", "Orbis"), source.Site);
        Assert.Equal("STEEL", source.Commodity);
        Assert.Equal(8, source.Quantity);
        Assert.Equal(300, career.Finalized.Actions.Counts[Purchase].Credits);
        Assert.DoesNotContain(Purchase, career.Working.Summarize().Actions.Counts.Keys);
    }

    [Fact]
    public void OnlyExplicitEffectApplicationCountsEvenAtFullQuality()
    {
        Write(1, 1, 1, Parent, Craft + ",\"ExperimentalEffect\":\"observed\",\"ApplyExperimentalEffect\":\"observed\"",
            Craft.Replace("Quality\":1", "Quality\":0.5") + ",\"ExperimentalEffect\":\"observed\"", Shutdown);
        Accomplishments actions = Run().Careers.Single().Working!.Summarize().Actions;
        Assert.Equal(1, actions.Counts[Experimental].Count);
        Assert.False(actions.Counts.ContainsKey(Engineering));
    }

    [Theory]
    [InlineData("The Lotus", "aboard <a")]
    [InlineData("tHE Lotus", "aboard <a")]
    [InlineData("Theseus", "aboard the <a")]
    public void HistoricalNamesLinkToFormerProfiles(string name, string prefix)
    {
        Write(1, 1, 1, Parent + $",\"ShipName\":\"{name}\"", Award, Launch, Award, Dock, Shutdown);
        Write(2, 1, 1, Parent, "\"event\":\"SetUserShipName\",\"ShipID\":8,\"UserShipName\":\"Later\"",
            "\"event\":\"ShipyardSell\",\"SellShipID\":8", Shutdown);
        Career career = Run().Careers.Single();
        string html = Report.Render(career);
        Assert.Contains($"{prefix} href=\"#vessel-8\"><i>{name}</i>", html);
        Assert.Contains("<details><summary>Former Vessels</summary><details id=\"vessel-8\">", html);
        Assert.Contains("href=\"#vessel-19\"", html);
        Assert.DoesNotContain("Nomad", career.Entries.Single().Html.Split("</small>")[0]);
        Assert.Contains("aboard <a href=\"#vessel-19\">Nomad</a>", html);
    }
}
