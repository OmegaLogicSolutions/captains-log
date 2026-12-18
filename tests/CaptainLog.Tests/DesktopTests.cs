using CaptainLog.Chronicle;

namespace CaptainLog.Tests;

public sealed partial class ChronicleTests
{
    [Fact]
    public void PreferencesFollowResolvedFoldersAndRemainSeparate()
    {
        DesktopSettings defaults = DesktopSettings.Defaults(Path.Combine(_root, "Redirected"), _root);
        Assert.Equal(Path.Combine(_root, "Redirected", "Frontier Developments", "Elite Dangerous"), defaults.Journals);
        Assert.Equal(Path.Combine(_root, "Captain's Log"), defaults.Output);
        string file = Path.Combine(_root, "prefs", "settings.json");
        Assert.Equal(defaults, DesktopSettings.Load(file, defaults));
        DesktopSettings configured = new(Source, Output, DateTimeOffset.UnixEpoch);
        configured.Save(file);
        Assert.Equal(configured, DesktopSettings.Load(file, defaults));
        Assert.False(File.Exists(State));
    }

    [Fact]
    public void InvalidDirectoriesCannotCreateOutputInJournals()
    {
        string nested = Path.Combine(Source, "nested");
        Assert.Throws<ArgumentException>(() => _processor.Run(Source, nested));
        Assert.Throws<ArgumentException>(() => _processor.Run(Source, Source));
        Assert.Throws<DirectoryNotFoundException>(() => _processor.Run(nested, Output));
        Assert.False(Directory.Exists(nested));
        string file = Write(1, 1, 1, Parent, Shutdown);
        Assert.Throws<ArgumentException>(() => _processor.Run(Source, file));
    }

    [Fact]
    public void RebuildRequiresConfirmationAndBacksUpIncompatibleBytes()
    {
        Write(1, 1, 1, Parent, Jump, Shutdown);
        Directory.CreateDirectory(Output);
        File.WriteAllText(State, "{\"Version\":2}");
        byte[] previous = File.ReadAllBytes(State);
        DesktopSettings settings = new(Source, Output);
        Assert.Throws<InvalidOperationException>(() => ChronicleWorkspace.Update(settings, true, false, TextWriter.Null));
        Assert.Throws<InvalidDataException>(() => ChronicleWorkspace.Update(settings, false, true, TextWriter.Null));
        Assert.Equal(previous, File.ReadAllBytes(State));
        UpdateResult result = ChronicleWorkspace.Update(settings, true, true, TextWriter.Null);
        Assert.Equal(previous, File.ReadAllBytes(result.Backup!));
        Assert.Equal(1, result.Processed);
        Assert.Equal(0, ChronicleWorkspace.Update(settings, false, false, TextWriter.Null).Processed);
    }

    [Fact]
    public void FailedRebuildAndCompetingUpdatesPreserveState()
    {
        string file = Write(1, 1, 1, Parent, Jump, Shutdown);
        Run();
        byte[] previous = File.ReadAllBytes(State);
        using (File.Open(Path.Combine(Output, ".lock"), FileMode.Open, FileAccess.Write, FileShare.None))
        {
            Assert.Throws<IOException>(() => Run());
        }
        File.WriteAllText(Path.Combine(Output, "backups"), "blocked");
        Assert.Contains("Backup failed", Assert.Throws<IOException>(() => Run(true)).Message);
        Assert.Equal(previous, File.ReadAllBytes(State));
        File.Delete(file);
        Assert.Throws<InvalidDataException>(() => Run(true));
        Assert.Equal(previous, File.ReadAllBytes(State));
    }

    [Fact]
    public void DiscoverySeparatesResetsAndExcludesUnrelatedHtml()
    {
        Write(1, 1, 1, Identity, Jump, Creation, Jump, Shutdown);
        Run();
        string extra = Directory.CreateDirectory(Path.Combine(Output, "careers", "other")).FullName;
        File.WriteAllText(Path.Combine(extra, "chronicle.html"), "<p>unrelated</p>");
        Assert.Equal(["Red-Sky", "Red-Sky_2"], ChronicleFile.Discover(Output).Select(c => c.Career));
    }

    [Fact]
    public void ServiceTargetsAndBothEmblemsAreSelfContainedAcrossRollover()
    {
        Write(1, 1, 1, Parent, Craft, "\"event\":\"ModuleBuy\",\"ShipID\":8,\"BuyItem_Localised\":\"Recon\"",
            Loss, Recovered, Shutdown);
        Write(2, 1, 1, Parent, Jump, Shutdown);
        Career career = Run().Careers.Single();
        string html = Report.Render(career);
        Assert.Contains(Branding.DataUri(Branding.Product), html);
        Assert.Contains(Branding.DataUri(Branding.Developer), html);
        Assert.Contains("margin-inline-start", html);
        foreach (ServiceRecord item in career.Finalized.ShipActions[8].Service)
        {
            Assert.Contains($"href=\"#{Report.Anchor(item.Source)}\"", html);
        }
        CheckLinks(html);
        // Earlier days already have loss anchors. Retain the one from that version.
        ServiceRecord loss = career.Finalized.ShipActions[8].Service.Single(s => s.Kind == ActionKind.Destruction);
        career.Entries[0] = career.Entries[0] with { Html = $"<article id=\"{Report.Anchor(loss.Source)}\">Earlier day</article>" };
        CheckLinks(Report.Render(career));
    }
}
