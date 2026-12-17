namespace CaptainLog.Chronicle;

internal enum Discovery
{
    Surveyed, Complete, Uncharted, MappedAll, LandedAll, WalkedAll, FirstAll,
    Discovered, Mapped, FirstMapped, FirstFootfall, Detailed, Earthlike, Water,
    Ammonia, BlackHole, WolfRayet, Analysis, Support
}

[Flags]
internal enum BodyFacts
{
    None = 0, Star = 1, Planet = 2, Landable = 4, Inaccessible = 8,
    Discovered = 16, Mapped = 32, Landed = 64, Walked = 128, FirstFootfall = 256,
    Unmapped = 512, Untouched = 1024, Noteworthy = 2048, Known = 4096, Detailed = 8192
}

[Flags]
internal enum Survey
{
    None = 0, Started = 1, Complete = 2, Uncharted = 4, Mapped = 8, Landed = 16,
    Walked = 32, FirstFootfalls = 64
}

internal sealed class SystemSurvey
{
    public string? Name { get; set; }
    public long? Population { get; set; }
    public Survey Awards { get; set; }
    public Dictionary<string, BodyFacts> Bodies { get; init; } = [];
    public Dictionary<string, string> Names { get; init; } = [];

    public void ObservePopulation(long? count)
    {
        if (count > 0)
        {
            Population = Population == null || Population == count ? count : -1;
        }
    }

    public IEnumerable<Survey> Completed()
    {
        if (Population != Bodies.Count || Bodies.Count == 0 ||
            Bodies.Values.Any(b => b.HasFlag(BodyFacts.Star) == b.HasFlag(BodyFacts.Planet)))
        {
            yield break;
        }
        if (Bodies.Values.All(b => b.HasFlag(BodyFacts.Discovered) && !b.HasFlag(BodyFacts.Known)))
        {
            yield return Survey.Uncharted;
        }
        BodyFacts[] planets = Bodies.Values.Where(b => b.HasFlag(BodyFacts.Planet)).ToArray();
        if (planets.Length > 0 && planets.All(b => b.HasFlag(BodyFacts.Mapped)))
        {
            yield return Survey.Mapped;
        }
        if (planets.Any(b => b.HasFlag(BodyFacts.Landable) == b.HasFlag(BodyFacts.Inaccessible)))
        {
            yield break;
        }
        BodyFacts[] targets = planets.Where(b => b.HasFlag(BodyFacts.Landable)).ToArray();
        if (targets.Length == 0)
        {
            yield break;
        }
        if (targets.All(b => b.HasFlag(BodyFacts.Landed)))
        {
            yield return Survey.Landed;
        }
        if (targets.All(b => b.HasFlag(BodyFacts.Walked)))
        {
            yield return Survey.Walked;
        }
        if (targets.All(b => b.HasFlag(BodyFacts.FirstFootfall)))
        {
            yield return Survey.FirstFootfalls;
        }
    }
}

internal sealed record Encounter(Discovery Category, string SystemName, string Body, CaptainLog.Journals.RecordSource Source);

internal sealed record PersonalRecord(double Value, Evidence Evidence, string? SystemName, string? Label, bool Named);

internal sealed class ExplorationLog
{
    public List<Encounter> Encounters { get; init; } = [];
    public Dictionary<string, SystemSurvey> Systems { get; init; } = [];
    public HashSet<string> Analyses { get; init; } = [];
    public HashSet<string> Species { get; init; } = [];
    public HashSet<string> Destinations { get; init; } = [];
    public Dictionary<string, PersonalRecord> Records { get; init; } = [];
    public string? CurrentAddress { get; set; }
    public int Landings { get; set; }
    public Dictionary<long, int> ShipLandings { get; init; } = [];

    // Promote only a unique fallback. Never join two numeric identities by name.
    public string? SystemKey(string? address, string? name)
    {
        if (name == null)
        {
            return address;
        }
        string fallback = "name:" + name.ToUpperInvariant();
        if (address != null && (Systems.ContainsKey(address) || !Systems.ContainsKey(fallback)))
        {
            return address;
        }
        string[] matches = Systems.Where(p => name.Equals(p.Value.Name, StringComparison.OrdinalIgnoreCase))
            .Select(p => p.Key).Take(2).ToArray();
        if (address == null)
        {
            return matches.Length switch { 0 => fallback, 1 => matches[0], _ => null };
        }
        if (matches.Length == 1 && matches[0] == fallback && Systems.Remove(fallback, out SystemSurvey? survey))
        {
            Systems[address] = survey;
            MoveAnalyses(fallback + "/", address + "/");
        }
        return address;
    }

    public string? BodyKey(SystemSurvey survey, string system, string? id, string? name)
    {
        if (name == null)
        {
            return id;
        }
        string fallback = "name:" + name.ToUpperInvariant();
        if (id == null || survey.Bodies.ContainsKey(fallback))
        {
            string[] matches = survey.Names.Where(p => name.Equals(p.Value, StringComparison.OrdinalIgnoreCase))
                .Select(p => p.Key).Take(2).ToArray();
            if (id == null)
            {
                if (matches.Length > 1)
                {
                    return null;
                }
                id = matches.SingleOrDefault() ?? fallback;
            }
            else if (matches.Length == 1 && matches[0] == fallback && !survey.Bodies.ContainsKey(id)
                && survey.Bodies.Remove(fallback, out BodyFacts facts))
            {
                survey.Bodies[id] = facts;
                survey.Names.Remove(fallback);
                MoveAnalyses($"{system}/{fallback}/", $"{system}/{id}/");
            }
        }
        survey.Names[id] = name;
        return id;
    }

    private void MoveAnalyses(string oldPrefix, string newPrefix)
    {
        foreach (string key in Analyses.Where(k => k.StartsWith(oldPrefix, StringComparison.Ordinal)).ToArray())
        {
            Analyses.Remove(key);
            Analyses.Add(newPrefix + key[oldPrefix.Length..]);
        }
    }

    public void Observe(Travel travel, double[]? position)
    {
        void Update(string key, double value, bool minimum = false)
        {
            if (!double.IsFinite(value) || Records.TryGetValue(key, out PersonalRecord? previous) &&
                (minimum ? previous.Value <= value : previous.Value >= value))
            {
                return;
            }
            Records[key] = new(value, new(travel.Source, travel.Time, travel.Ship), travel.SystemName, travel.ShipLabel, travel.Named);
        }

        if (travel.Distance is decimal distance && travel.Ship != null)
        {
            Update("Longest hyperspace jump", (double)distance);
        }
        if (position is [double x, double y, double z])
        {
            Update("Furthest from Sol", Math.Sqrt(x * x + y * y + z * z));
            if (y > 0)
            {
                Update("Highest above plane", y);
            }
            if (y < 0)
            {
                Update("Lowest below plane", y, true);
            }
        }
    }
}

internal static class Destinations
{
    public static string? System(string? name) => name?.ToUpperInvariant() switch
    {
        "SAGITTARIUS A*" or "BEAGLE POINT" or "COLONIA" or "GREAT ANNIHILATOR" => name,
        "OEVASY SG-Y D0" => "Ishum’s Reach (Oevasy SG-Y d0)",
        _ => null
    };

    public const string Anchorage = "Explorer's Anchorage";
    public const string AnchorageSystem = "Stuemeae FG-Y d7561";
}
