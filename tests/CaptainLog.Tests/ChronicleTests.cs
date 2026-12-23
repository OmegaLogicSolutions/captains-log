using CaptainLog.Chronicle;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory().FullName;
    private readonly Processor _processor = new(TimeZoneInfo.Utc, TextWriter.Null);
    private string Source => Directory.CreateDirectory(Path.Combine(_root, "journals")).FullName;
    private string Output => Path.Combine(_root, "out");
    private string State => Path.Combine(Output, "history.json");
    private const string Identity = "\"event\":\"Commander\",\"FID\":\"A\",\"Name\":\"Red Sky\"";
    private const string Creation = "\"event\":\"NewCommander\",\"FID\":\"A\",\"Name\":\"Red Sky\"";
    private const string Jump = "\"event\":\"FSDJump\",\"StarSystem\":\"Beta\",\"JumpDist\":12.5";
    private const string Location = "\"event\":\"Location\",\"StarSystem\":\"Alpha\"";
    private const string Shutdown = "\"event\":\"Shutdown\"";

    public void Dispose() => Directory.Delete(_root, true);

    private const string Parent = "\"event\":\"LoadGame\",\"FID\":\"A\",\"Commander\":\"Red Sky\",\"ShipID\":8,\"Ship\":\"explorer_nx\",\"Ship_Localised\":\"Caspian Explorer\",\"ShipIdent\":\"ABC\"";
    private const string Launch = "\"event\":\"LaunchVessel\",\"ID\":19,\"VesselType\":\"lander01\",\"VesselType_Localised\":\"Nomad\",\"PlayerControlled\":true";
    private const string Dock = "\"event\":\"DockSRV\",\"ID\":19,\"SRVType\":\"lander01\"";
    private const string Landing = "\"event\":\"Touchdown\",\"Body\":\"Alpha 1\",\"PlayerControlled\":true";

    [Fact]
    public void CareerFoldersUseTheSamePortableNamesAcrossPlatforms()
    {
        History history = new() { Version = 15 };
        Assert.Equal("A-B-C-D", history.Initialize("A", "A\tB/C\\D").Directory);
        Assert.Equal("a-b-c-d_2", history.Initialize("B", "a b:c?d").Directory);
        Assert.Equal("_CON", history.Initialize("C", "CON.").Directory);
    }

    [Fact]
    public void ProfilesDoNotTransferControlOrLoseLocalization()
    {
        Write(1, 1, 1, Parent, "\"event\":\"Loadout\",\"ShipID\":8,\"Ship\":\"Explorer_NX\"",
            "\"event\":\"Loadout\",\"ShipID\":9,\"Ship\":\"type8\"",
            "\"event\":\"SetUserShipName\",\"ShipID\":9,\"UserShipName\":\"Other\"", Jump, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(8, career.Control.Active);
        Assert.Equal("Caspian Explorer", career.Fleet[8].Localized);
        Assert.Equal("explorer_nx", career.Fleet[8].Type);
        Assert.Equal("ABC", career.Fleet[8].Ident);
        Assert.Equal("Other", career.Fleet[9].Name);
        Assert.Equal(1, career.Working!.Summarize().ByShip[8].Jumps);
    }

    [Fact]
    public void DeploymentSurvivesWalkingAndIncrementalResume()
    {
        Write(1, 1, 1, Parent, Location, Launch, Landing,
            "\"event\":\"Disembark\",\"ID\":19,\"SRV\":true,\"OnPlanet\":true", Shutdown);
        Career career = Run().Careers.Single();
        Assert.Null(career.Control.Active);
        Assert.True(career.Control.OnFoot);
        Assert.Equal(8, career.Control.Parent);
        Assert.Equal(19, career.Control.Deployed);
        Assert.Equal(19, career.Working!.Route.Last().Ship);
        Write(1, 2, 1, Identity, "\"event\":\"Embark\",\"ID\":19,\"SRV\":true",
            "\"event\":\"Liftoff\",\"PlayerControlled\":true", Shutdown);
        career = Run().Careers.Single();
        Assert.Equal(19, career.Control.Active);
        Assert.False(career.Control.OnFoot);
        Write(1, 3, 1, Identity, Dock, Jump, Shutdown);
        career = Run().Careers.Single();
        Assert.Equal(8, career.Control.Active);
        Assert.Null(career.Control.Deployed);
        Assert.Equal(8, career.Working!.Route.Last().Ship);
        Assert.Equal("Nomad", career.Fleet[19].Localized);
        Assert.Contains("Nomad</strong><br>Auxiliary vehicle</p>", Report.Render(career));
        byte[] expected = File.ReadAllBytes(State);
        Run(true);
        Assert.Equal(expected, File.ReadAllBytes(State));
    }

    [Fact]
    public void UncontrolledLaunchAndIndependentLandingDoNotSwitchPilot()
    {
        Write(1, 1, 1, Parent, Launch.Replace("true", "false"), Shutdown);
        Assert.Equal(8, Run().Careers.Single().Control.Active);
        Write(1, 2, 1, Identity, Launch.Replace("LaunchVessel", "LaunchSRV"),
            Landing.Replace("true", "false"), Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(19, career.Control.Active);
        Assert.Equal(8, career.Control.LastSurfaceVessel);
        Assert.False(career.OnSurface);
        Assert.Null(career.Working);
    }

    [Theory]
    [InlineData("FSDJump")]
    [InlineData("CarrierJump")]
    public void OnlyConfirmedTravelEndsProximity(string kind)
    {
        Write(1, 1, 1, Parent, Location, "\"event\":\"ApproachBody\",\"Body\":\"Alpha 1\"",
            "\"event\":\"SupercruiseEntry\"", "\"event\":\"StartJump\"", Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal("Alpha 1", career.NearbyBody);
        Assert.False(career.OnSurface);
        Write(1, 2, 1, Identity, Jump.Replace("FSDJump", kind), Shutdown);
        career = Run().Careers.Single();
        Assert.Null(career.NearbyBody);
        Assert.Equal("Alpha", career.Working!.Route.Last().Origin);
        Assert.Equal("Beta", career.SystemName);
    }

    [Fact]
    public void ItineraryIsConciseAndPreservesPrecisionAndUnknowns()
    {
        Write(1, 1, 1, Parent, Jump.Replace("12.5", "1234.567"),
            "\"event\":\"CarrierJump\",\"StarSystem\":\"Alpha\"", Landing, Jump, Shutdown);
        Career career = Run().Careers.Single();
        string html = Report.Render(career);
        Assert.Contains("2026-01-01 01:00 — Unknown origin → Beta — 1,234.57 LY", html);
        Assert.Contains("Beta → Alpha — Fleet carrier", html);
        Assert.Contains("Alpha → Beta — 12.50 LY", html);
        Assert.Equal(1247.067m, career.Working!.Summarize().Travel.Distance);
        foreach (string token in new[] { "Journal.", "FSDJump", "CarrierJump", "Touchdown", "+00:00", "explorer_nx", "(#8)" })
        {
            Assert.DoesNotContain(token, html);
        }
    }

    [Fact]
    public void RepeatedRestartsUseLatestTimeAfterAbnormalAndNormalEndings()
    {
        Write(1, 23, 1, Parent, Location);
        Write(2, 0, 1, Identity, Jump, Shutdown);
        Write(2, 1, 1, Identity, Jump, Shutdown);
        Assert.Equal(1, Run().Careers.Single().Working!.Date.Day);
        Write(2, 3, 1, Identity, Jump, Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal(2, career.Working!.Date.Day);
        Assert.Equal(2, career.Finalized.Travel.Jumps);
        Assert.Contains("2026-01-02 01:00", career.Entries.Single().Html);
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public void RebuyNeedsMatchingLoadout(int id, bool matched)
    {
        Write(1, 1, 1, Parent, "\"event\":\"Died\"", "\"event\":\"Resurrect\",\"Option\":\"rebuy\"",
            $"\"event\":\"Loadout\",\"ShipID\":{id}", Jump, Shutdown);
        Assert.Equal(matched ? 8L : (long?)null, Run().Careers.Single().Control.Active);
    }

    [Fact]
    public void OldVersionRequiresExplicitRebuild()
    {
        Write(1, 1, 1, Parent, Jump, Shutdown);
        Directory.CreateDirectory(Output);
        const string old = "{\"Version\":1}";
        File.WriteAllText(State, old);
        Assert.Contains("--rebuild", Assert.Throws<InvalidDataException>(() => Run()).Message);
        Assert.Equal(old, File.ReadAllText(State));
        Assert.Single(Run(true).Processed);
    }

    [Fact]
    public void NamedAuxiliaryShowsModelAndDockLocalizationWithoutMileage()
    {
        Write(1, 1, 1, Parent, Launch, "\"event\":\"Loadout\",\"ShipID\":19,\"ShipName\":\"Scout\",\"Ship\":\"Lander01\"",
            Landing, Dock + ",\"SRVType_Localised\":\"Nomad\"", Shutdown);
        Career career = Run().Careers.Single();
        Assert.Equal("Scout", career.Working!.Route.Single().ShipLabel);
        Assert.Contains("Scout — Nomad</strong><br>Auxiliary vehicle</p>", Report.Render(career));
    }

    [Fact]
    public void ProximityAndRoutineTransitionsAloneDoNotCreateTravel()
    {
        Write(1, 1, 1, Parent, "\"event\":\"ApproachBody\",\"Body\":\"Alpha 1\"",
            "\"event\":\"SupercruiseEntry\"", "\"event\":\"LeaveBody\",\"Body\":\"Alpha 1\"",
            "\"event\":\"Undocked\"", Shutdown);
        Career career = Run().Careers.Single();
        Assert.Null(career.Working);
        Assert.Null(career.NearbyBody);
    }

    private string Write(int day, int hour, int part, params string[] events)
    {
        string path = Path.Combine(Source, $"Journal.2026-01-{day:00}T{hour:00}0000.{part}.log");
        File.WriteAllLines(path, events.Select(e => $"{{\"timestamp\":\"2026-01-{day:00}T{hour:00}:00:00Z\",{e}}}"));
        return path;
    }

    private History Run(bool rebuild = false) => _processor.Run(Source, Output, rebuild);

    [Fact]
    public void CareersSeparateAccountsAndRepeatedResets()
    {
        Write(1, 1, 1, Identity, Creation, Jump, Creation, Location,
            Identity.Replace("\"A\"", "\"B\""), Jump, Identity, Jump, Shutdown);
        History history = Run();
        Assert.Equal(new[] { "Red-Sky", "Red-Sky_2", "Red-Sky_3" }, history.Careers.Select(c => c.Directory));
        Assert.Equal(new[] { 1, 2, 1 }, history.Careers.Select(c => c.Working!.Route.Count));
        Assert.Equal(3, Run().Careers.Count);
        byte[] expected = File.ReadAllBytes(State);
        Run(true);
        Assert.Equal(expected, File.ReadAllBytes(State));
    }

    [Fact]
    public void IncrementalMatchesBatchWithoutOpeningCompletedFiles()
    {
        string first = Write(1, 1, 1, Identity, Location, Location, Jump, Shutdown);
        Career career = Assert.Single(Run().Careers);
        Assert.Equal(2, career.Working!.Summarize().Visits);
        using (File.Open(first, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Single(Run().Processed);
            Write(1, 4, 1, Identity, Location, Jump);
            Assert.Single(Run().Processed);
            Write(1, 4, 1, Identity, Location, Jump, Shutdown);
            career = Assert.Single(Run().Careers);
            Assert.Equal(25m, career.Working!.Summarize().Travel.Distance);
            Assert.Equal(0, career.Finalized.Visits);
            Write(2, 2, 1, Identity, Jump, Shutdown);
            career = Assert.Single(Run().Careers);
            Assert.Equal(4, career.Finalized.Visits);
            Assert.Equal(2, career.Finalized.Systems.Count);
            Assert.Single(career.Entries);
            Assert.Contains("3 FSD jumps · 37.50 LY recorded · 5 visits · 2 distinct systems", Report.Render(career));
        }
        byte[] expected = File.ReadAllBytes(State);
        Run(true);
        Assert.Equal(expected, File.ReadAllBytes(State));
        File.Delete(first);
        Assert.Equal(3, Run().Processed.Count);
        Assert.Equal(2, Run(true).Processed.Count);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    public void RestartUsesInclusiveOneHourBoundary(int hour, int expectedDay)
    {
        Write(1, 23, 1, Creation, Location, Shutdown);
        Run();
        Write(2, hour, 1, Identity, Jump, Shutdown);
        Assert.Equal(expectedDay, Run().Careers.Single().Working!.Date.Day);
    }

    [Fact]
    public void MultipartMenuAndMidnightPreserveGameplayDate()
    {
        string first = Write(1, 23, 1, Identity, Location, Shutdown);
        Run();
        string second = Write(1, 23, 2, Jump, Identity, Jump, Shutdown);
        File.WriteAllText(second, File.ReadAllText(second).Replace("01-01T23", "01-02T04"));
        File.Delete(first);
        Career career = Assert.Single(Run().Careers);
        Assert.Equal(1, career.Working!.Date.Day);
        Assert.Equal(3, career.Working.Route.Count);
        Assert.Equal(4, career.LastTime!.Value.Hour);
    }

    [Fact]
    public void VesselChangesPassengerAndUnknownDistanceStayDistinct()
    {
        Write(1, 1, 1, Identity, Jump,
            Identity.Replace("Commander", "LoadGame") + ",\"ShipID\":1,\"ShipName\":\"<script>bad\"",
            Jump, "\"event\":\"ShipyardSwap\",\"ShipID\":2", Jump,
            "\"event\":\"FSDJump\",\"Taxi\":true,\"StarSystem\":\"Gamma\"",
            "\"event\":\"CarrierJump\",\"StarSystem\":\"Alpha\"",
            "\"event\":\"Docked\",\"StationName\":\"A&B\"", Shutdown);
        Career career = Assert.Single(Run().Careers);
        Totals totals = career.Working!.Summarize();
        Assert.Equal(new Mileage(4, 37.5m, 1), totals.Travel);
        Assert.Equal(5, totals.Visits);
        Assert.Equal(1, totals.ByShip[1].Jumps);
        Assert.Equal(1, totals.ByShip[2].Jumps);
        string html = Report.Render(career);
        Assert.Contains("&lt;script&gt;bad", html);
        Assert.DoesNotContain("<script>bad", html);
        Assert.Contains("A&amp;B", html);
        Assert.Contains("<details open><summary>Historical chronicle", html);
        Assert.Contains("distance unavailable", html);
    }

    [Fact]
    public void UnusableContextAndBoilerplateDoNotCreateDays()
    {
        Write(1, 1, 1, Jump, Identity, Shutdown);
        Write(2, 1, 1, "\"event\":\"Fileheader\"", Jump, Shutdown);
        Assert.Null(Assert.Single(Run().Careers).Working);
    }

    [Fact]
    public void NarrativePreservesCarrierOrderAndHistoricalNames()
    {
        Write(1, 1, 1, Identity, Identity.Replace("Commander", "LoadGame") + ",\"ShipID\":1,\"ShipName\":\"First\"", Jump,
            "\"event\":\"CarrierJump\",\"StarSystem\":\"Gamma\"",
            "\"event\":\"SetUserShipName\",\"ShipID\":1,\"UserShipName\":\"Second\"", Jump, Shutdown);
        string html = Report.Render(Run().Careers.Single());
        int first = html.IndexOf("Aboard the <a href=\"#vessel-1\"><i>First</i>", StringComparison.Ordinal);
        int carrier = html.IndexOf("fleet carrier", StringComparison.Ordinal);
        int second = html.IndexOf("Aboard the <a href=\"#vessel-1\"><i>Second</i>", StringComparison.Ordinal);
        Assert.True(first >= 0 && first < carrier && carrier < second);
    }

    [Fact]
    public void MissingTimeDoesNotBorrowPreviousExecutionDate()
    {
        Write(1, 1, 1, Identity, Location, Shutdown);
        string file = Write(2, 1, 1, Identity, Jump, Shutdown);
        File.WriteAllText(file, File.ReadAllText(file).Replace("2026-01-02T01:00:00Z", "invalid"));
        Assert.Single(Assert.Single(Run().Careers).Working!.Route);
    }

    [Fact]
    public void LocalDateStaysFixedAcrossMidnightUntilLaterExecution()
    {
        string file = Write(1, 21, 1, Identity, Jump, Shutdown);
        string[] lines = File.ReadAllLines(file);
        lines[1] = lines[1].Replace("T21", "T23");
        lines[2] = lines[2].Replace("T21", "T23");
        File.WriteAllLines(file, lines);
        TimeZoneInfo zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(2), "Test", "Test");
        Processor local = new(zone, TextWriter.Null);
        Assert.Equal(1, local.Run(Source, Output).Careers.Single().Working!.Date.Day);
        Write(2, 22, 1, Identity, Jump, Shutdown);
        Assert.Equal(3, local.Run(Source, Output).Careers.Single().Working!.Date.Day);
    }

    [Fact]
    public void RebuildRetiresMissingCareerAndIdleRunRepairsReport()
    {
        string first = Write(1, 1, 1, Identity.Replace("Red Sky", "A/B?"), Jump, Shutdown);
        Write(2, 1, 1, Creation, Jump, Shutdown);
        Run();
        string report = Path.Combine(Output, "careers", "A-B-", "chronicle.html");
        string expected = File.ReadAllText(report);
        File.WriteAllText(report, "interrupted");
        Run();
        Assert.Equal(expected, File.ReadAllText(report));
        File.Delete(first);
        Run(true);
        Assert.False(File.Exists(report));
        Assert.Equal(expected, File.ReadAllText(report + ".previous"));
    }

    [Fact]
    public void FailedReadAndFailedSaveLeavePriorCommitIntact()
    {
        Write(1, 1, 1, Identity, Jump, Shutdown);
        Run();
        byte[] original = File.ReadAllBytes(State);
        string next = Write(2, 1, 1, Identity, Jump, Shutdown);
        using (File.Open(next, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.ThrowsAny<IOException>(() => Run());
        }
        Assert.Equal(original, File.ReadAllBytes(State));
        using (File.Create(State + ".tmp"))
        {
            Assert.ThrowsAny<IOException>(() => Run());
        }
        Assert.Equal(original, File.ReadAllBytes(State));
        Assert.Equal(2, Run().Processed.Count);
    }
}
