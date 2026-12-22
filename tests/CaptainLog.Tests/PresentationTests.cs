using CaptainLog.Chronicle;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    [Fact]
    public void ContinuousDeliveriesAbsorbRoutineSurveysButKeepMapping()
    {
        Write(1, 1, 1, Parent, Station, Contribution, SurveyStart, CompleteSurvey,
            SurveyStart.Replace("12", "13"), CompleteSurvey.Replace("12", "13"),
            SurveyStart.Replace("12", "14"), CompleteSurvey.Replace("12", "14"),
            Supplier, Buy, Station, Contribution, World, Mapping, Station, Contribution, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal([ActivityType.Construction, ActivityType.Exploration, ActivityType.Construction],
            ActivityBlock.Consolidate(career.Working!).Select(b => b.Type));
        Assert.Equal(3, Observed(career).Actions.Findings[Discovery.Complete]);
        Assert.Equal(1, Observed(career).Actions.Findings[Discovery.FirstMapped]);
    }

    [Fact]
    public void CombatAndIndependentCommerceBreakCarrierRuns()
    {
        string carrier = Supplier.Replace("Orbis", "FleetCarrier");
        Write(1, 1, 1, Parent, Station, Buy, carrier, Sell, Award, carrier, Buy, Station, Sell, Sell, Shutdown);
        Assert.Equal([ActivityType.Carrier, ActivityType.Combat, ActivityType.Carrier, ActivityType.Commerce],
            ActivityBlock.Consolidate(Run().Careers.Single().Working!).Select(b => b.Type));
    }

    [Fact]
    public void ConfirmedGoalSurvivesDiscardWithoutInventingRewards()
    {
        Write(1, 1, 1, Identity, Enroll,
            """ "event":"CommunityGoal","CurrentGoals":[{"CGID":42,"PlayerContribution":20,"IsComplete":true,"IsSuccessful":false,"PlayerPercentileBand":25,"PlayerInTopRank":true,"TopRankSize":10}] """,
            """ "event":"CommunityGoalDiscard","CGID":42 """, """ "event":"Statistics","Bank_Account":{"Mercenary_Coins":300} """, Shutdown);
        string html = Report.Render(Run().Careers.Single());
        Assert.Contains("Top 10", html);
        Assert.Contains("Concluded", html);
        Assert.Contains("Completion observed", html);
        Assert.Contains("Recorded outcome · Unsuccessful", html);
        Assert.DoesNotContain("Reward collected", html);
    }

    [Fact]
    public void HistoricalAliasesAreIndependentOfProcessingAndBackedUp()
    {
        Write(1, 1, 1, Parent, Claim, ShipSite, Contribution, Supplier, Buy, Shutdown);
        Write(3, 1, 1, Identity, Award, Shutdown);
        Career career = Run().Careers.Single();
        Assert.NotEmpty(career.Entries);
        string path = Path.Combine(Output, "Aliases.json");
        string report = ChronicleFile.Discover(Output).Single().Path;
        string original = File.ReadAllText(report);
        byte[] history = File.ReadAllBytes(State);
        string json = """
            {"Systems":[{"SystemAddress":12,"FriendlyName":"Home & <Sea>"}],
             "Stations":[{"MarketID":4000000000,"FriendlyName":"Twin"},{"MarketID":42,"FriendlyName":"Twin"}]}
            """;
        File.WriteAllText(path, json);
        Run();
        Assert.Equal(0, _processor.NewJournals);
        Assert.Equal(history, File.ReadAllBytes(State));
        string html = File.ReadAllText(report);
        Assert.Contains("Construction — Twin", html);
        Assert.Contains("Beta (Home &amp; &lt;Sea&gt;)", html);
        Assert.Contains("Twin in Home &amp; &lt;Sea&gt;", html);
        Assert.DoesNotContain("Hub", html);
        File.WriteAllText(path, json.Replace("Twin", "Port"));
        Run();
        Assert.Contains("Construction — Port", File.ReadAllText(report));
        File.Delete(path);
        Run();
        Assert.Equal(original, File.ReadAllText(report));
        File.WriteAllText(path, json);
        Run(true);
        Assert.Equal(html, File.ReadAllText(report));
        Assert.Equal(history, File.ReadAllBytes(State));
        Assert.Equal(json, File.ReadAllText(path));
        string backup = _processor.BackupPath!;
        File.Copy(backup, State, true);
        File.Copy(Path.ChangeExtension(backup, "Aliases.json"), path, true);
        Run();
        Assert.Equal(html, File.ReadAllText(report));
    }

    [Fact]
    public void AddressOverridesExactFallbackAndDoesNotRenameUnrelatedText()
    {
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output, "Aliases.json"), """
            {"Systems":[{"SystemAddress":12,"FriendlyName":"By number"},{"JournalName":"Beta","FriendlyName":"By name"}]}
            """);
        Aliases aliases = Aliases.Load(Output);
        Write(1, 1, 1, Identity, Shutdown);
        Career career = Run().Careers.Single();
        string html = aliases.Resolve($"Beta {Aliases.SystemLabel("Beta")} {Aliases.SystemLabel("Beta", 12, true)} {Aliases.SystemLabel("beta")}", career);
        Assert.Equal("Beta Beta (By name) By number beta", html);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{"Stations":[{"MarketID":1,"FriendlyName":"A"},{"MarketID":1,"FriendlyName":"B"}]}""")]
    [InlineData("""{"Systems":[{"JournalName":"Beta","FriendlyName":" "}]}""")]
    public void InvalidAliasesPreserveReportsAndHistory(string json)
    {
        Write(1, 1, 1, Parent, Station, Contribution, Shutdown);
        Run();
        byte[] state = File.ReadAllBytes(State);
        string report = ChronicleFile.Discover(Output).Single().Path;
        byte[] before = File.ReadAllBytes(report);
        File.WriteAllText(Path.Combine(Output, "Aliases.json"), json);
        Assert.Contains("Aliases.json", Assert.Throws<InvalidDataException>(() => Run(true)).Message);
        Assert.Equal(state, File.ReadAllBytes(State));
        Assert.Equal(before, File.ReadAllBytes(report));
    }
}
