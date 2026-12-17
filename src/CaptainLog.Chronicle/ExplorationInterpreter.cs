using System.Text.Json;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal sealed partial class ActivityInterpreter
{
    private ExplorationLog Log => career.Exploration;
    private long? Primary => !Data.Flag("Taxi") && !Data.Flag("Multicrew") &&
        career.Control.Parent is long id && career.Fleet.GetValueOrDefault(id)?.Auxiliary == false ? id : null;

    private void ReadExploration()
    {
        string kind = record.EventName;
        switch (kind)
        {
            case "Location":
            case "FSDJump":
            case "CarrierJump":
            case "Docked":
                Visit(kind);
                return;
            case "SellOrganicData":
            case "SellExplorationData":
            case "MultiSellExplorationData":
                Redeem(kind);
                return;
            case "Touchdown":
                if (!Data.Flag("PlayerControlled") || Data.Flag("Taxi") || Data.Flag("Multicrew"))
                {
                    return;
                }
                Log.Landings++;
                if (Primary is long vessel)
                {
                    Log.ShipLandings[vessel] = Log.ShipLandings.GetValueOrDefault(vessel) + 1;
                }
                break;
            case "Disembark" when Data.Flag("OnPlanet") && !Data.Flag("OnStation"):
            case "ScanOrganic" when Data.Text("ScanType") == "Analyse":
            case "SAAScanComplete":
            case "FSSAllBodiesFound":
            case "FSSDiscoveryScan":
            case "Scan" when Data.Text("PlanetClass") != null || Data.Text("StarType") != null:
                break;
            default:
                return;
        }

        string? name = Data.Text("StarSystem") ?? Data.Text("SystemName");
        bool local = name == null || name.Equals(career.SystemName, StringComparison.OrdinalIgnoreCase);
        string? address = Id("SystemAddress")?.ToString() ?? (local ? Log.CurrentAddress : null);
        if (local && (address == null || address == Log.CurrentAddress || Log.CurrentAddress == null))
        {
            name ??= career.SystemName;
        }
        string? key = Log.SystemKey(address, name);
        if (local && address != null && Log.CurrentAddress == null && name != null)
        {
            Log.CurrentAddress = address;
        }
        if (key == null)
        {
            if (kind == "ScanOrganic")
            {
                Analyse(null, null, null);
            }
            return;
        }
        if (!Log.Systems.TryGetValue(key, out SystemSurvey? survey))
        {
            Log.Systems[key] = survey = new();
        }
        if (survey.Name == null || survey.Name == $"System {address}")
        {
            survey.Name = name ?? $"System {address}";
        }
        if (kind == "FSSDiscoveryScan")
        {
            survey.ObservePopulation(Id("BodyCount"));
        }
        else if (kind == "FSSAllBodiesFound")
        {
            survey.ObservePopulation(Id("Count"));
            Award(survey, Survey.Started);
            Award(survey, Survey.Complete);
        }
        else
        {
            ObserveBody(kind, key, survey);
        }
        foreach (Survey award in survey.Completed())
        {
            Award(survey, award);
        }
    }

    private void Award(SystemSurvey survey, Survey award)
    {
        if (survey.Awards.HasFlag(award))
        {
            return;
        }
        survey.Awards |= award;
        Discovery type = award switch
        {
            Survey.Started => Discovery.Surveyed,
            Survey.Complete => Discovery.Complete,
            Survey.Uncharted => Discovery.Uncharted,
            Survey.Mapped => Discovery.MappedAll,
            Survey.Landed => Discovery.LandedAll,
            Survey.Walked => Discovery.WalkedAll,
            Survey.FirstFootfalls => Discovery.FirstAll,
            _ => throw new ArgumentOutOfRangeException(nameof(award))
        };
        Add(Finding, Primary, system: survey.Name, finding: type);
    }

    private void ObserveBody(string kind, string system, SystemSurvey survey)
    {
        string? name = Data.Text("BodyName") ?? Data.Text("Body");
        string? id = Log.BodyKey(survey, system, (Id("BodyID") ?? Id("Body"))?.ToString(), name);
        if (id == null)
        {
            if (kind == "ScanOrganic")
            {
                Analyse(null, survey.Name, null);
            }
            return;
        }
        BodyFacts facts = survey.Bodies.GetValueOrDefault(id);
        name ??= survey.Names.GetValueOrDefault(id) ?? $"Body {id}";
        void ReportBody(Discovery type)
        {
            Add(Finding, Primary, system: survey.Name, body: name, finding: type);
        }
        switch (kind)
        {
            case "Scan":
                facts = Scan(survey, name, facts);
                break;
            case "SAAScanComplete" when !facts.HasFlag(BodyFacts.Mapped):
                facts |= BodyFacts.Mapped;
                ReportBody(facts.HasFlag(BodyFacts.Unmapped) ? Discovery.FirstMapped : Discovery.Mapped);
                break;
            case "Touchdown":
                facts |= BodyFacts.Landed;
                break;
            case "Disembark" when !facts.HasFlag(BodyFacts.Walked):
                facts |= BodyFacts.Walked;
                if (facts.HasFlag(BodyFacts.Untouched) && facts.HasFlag(BodyFacts.Planet) && !facts.HasFlag(BodyFacts.Inaccessible))
                {
                    facts |= BodyFacts.FirstFootfall;
                    ReportBody(Discovery.FirstFootfall);
                }
                break;
            case "ScanOrganic":
                Analyse($"{system}/{id}", survey.Name, name);
                break;
        }
        survey.Bodies[id] = facts;
    }

    private BodyFacts Scan(SystemSurvey survey, string name, BodyFacts facts)
    {
        bool planet = Data.Text("PlanetClass") != null;
        facts |= planet ? BodyFacts.Planet : BodyFacts.Star;
        if (planet && Data.Flag("Landable"))
        {
            facts |= BodyFacts.Landable;
        }
        if (planet && Negative("Landable"))
        {
            facts |= BodyFacts.Inaccessible;
        }
        // These describe the observed state before an action, never the Commander's own work.
        facts = Negative("WasMapped") ? facts | BodyFacts.Unmapped : facts & ~BodyFacts.Unmapped;
        facts = planet && Negative("WasFootfalled") ? facts | BodyFacts.Untouched : facts & ~BodyFacts.Untouched;
        if (Data.Flag("WasDiscovered") && !facts.HasFlag(BodyFacts.Discovered))
        {
            facts |= BodyFacts.Known;
        }
        if (Data.Text("ScanType") == "NavBeaconDetail")
        {
            return facts;
        }
        if (Negative("WasDiscovered") && (facts & (BodyFacts.Known | BodyFacts.Discovered)) == 0)
        {
            facts |= BodyFacts.Discovered;
            Add(Finding, Primary, system: survey.Name, finding: Discovery.Discovered);
        }
        if (Data.Text("ScanType") == "Detailed" && !facts.HasFlag(BodyFacts.Detailed))
        {
            facts |= BodyFacts.Detailed;
            Award(survey, Survey.Started);
            Add(Finding, Primary, system: survey.Name, finding: Discovery.Detailed);
        }
        if (!facts.HasFlag(BodyFacts.Noteworthy) && Noteworthy() is Discovery category)
        {
            facts |= BodyFacts.Noteworthy;
            Log.Encounters.Add(new(category, survey.Name!, name, record.Source));
            Add(Finding, Primary, system: survey.Name, body: name, finding: category);
        }
        return facts;
    }

    private bool Negative(string key) => Data.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.False;

    private Discovery? Noteworthy() => (Data.Text("PlanetClass") ?? Data.Text("StarType")) switch
    {
        "Earthlike body" or "Earth-like world" => Discovery.Earthlike,
        "Water world" => Discovery.Water,
        "Ammonia world" => Discovery.Ammonia,
        "H" => Discovery.BlackHole,
        "W" or "WN" or "WNC" or "WC" or "WO" => Discovery.WolfRayet,
        _ => null
    };

    private void Analyse(string? location, string? system, string? body)
    {
        string? species = Data.Text("Species") ?? Data.Text("Species_Localised");
        string? variant = Data.Text("Variant") ?? Data.Text("Variant_Localised");
        string? identity = variant ?? species;
        if (location != null && identity != null && !Log.Analyses.Add($"{location}/{identity}"))
        {
            return;
        }
        if (species != null)
        {
            Log.Species.Add(species);
        }
        string specimen = SpecimenName();
        Add(Finding, Primary, specimen, system: system, body: body, finding: Discovery.Analysis);
        if (career.Control.Deployed is long id && career.Fleet.TryGetValue(id, out Vessel? auxiliary) &&
            Primary is long parent && auxiliary.Parents.Contains(parent))
        {
            Add(Finding, parent, auxiliary.Label, system: system, body: body, finding: Discovery.Support);
        }
    }

    private string SpecimenName()
    {
        // A localized variant usually contains the entire name, including genus and colour.
        string? name = Fields.Display(Data, "Variant");
        foreach (string field in new[] { "Species", "Genus" })
        {
            string? component = Data.Text(field + "_Localised") ?? (name == null ? Fields.Display(Data, field) : null);
            if (component != null && name?.Contains(component, StringComparison.OrdinalIgnoreCase) != true)
            {
                name = Join(component, name);
            }
        }
        string? colour = Fields.Display(Data, "Colour") ?? Fields.Display(Data, "Color");
        return colour != null && name?.Contains(colour, StringComparison.OrdinalIgnoreCase) != true
            ? Join(name, colour) : name ?? "Unidentified specimen";
    }

    private void Visit(string kind)
    {
        string? system = Data.Text("StarSystem") ?? (kind == "Docked" ? career.SystemName : null);
        void Recognize(string? destination)
        {
            if (destination != null && Log.Destinations.Add(destination.ToUpperInvariant()))
            {
                Add(Destination, kind == "CarrierJump" || Walking ? null : Primary, destination);
            }
        }
        Recognize(Destinations.System(system));
        if (string.Equals(system, Destinations.AnchorageSystem, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(Fields.Display(Data, "StationName"), Destinations.Anchorage, StringComparison.OrdinalIgnoreCase))
        {
            Recognize(Destinations.Anchorage);
        }
    }

    private void Redeem(string kind)
    {
        bool organic = kind == "SellOrganicData";
        decimal? bonus = Number(Data, "Bonus");
        decimal? total = Number(Data, "TotalEarnings");
        string? count = null;
        if (organic && Data.TryGetProperty("BioData", out JsonElement rows) && rows.ValueKind == JsonValueKind.Array)
        {
            decimal? values = 0;
            bonus = 0;
            foreach (JsonElement row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object)
                {
                    values = bonus = null;
                    break;
                }
                values += Number(row, "Value");
                bonus += Number(row, "Bonus");
            }
            total ??= values + bonus;
            count = $"{rows.GetArrayLength()} specimens";
        }
        else if (!organic)
        {
            total ??= Number(Data, "BaseValue") + bonus;
            if (Data.TryGetProperty("Systems", out JsonElement systems) && systems.ValueKind == JsonValueKind.Array)
            {
                count = $"{systems.GetArrayLength()} systems";
            }
            else if (Data.TryGetProperty("Discovered", out JsonElement discoveries) && discoveries.ValueKind == JsonValueKind.Array && kind == "MultiSellExplorationData")
            {
                count = $"{discoveries.GetArrayLength()} systems listed under discoveries";
            }
        }
        Add(organic ? Biology : Cartography, description: Join(count, bonus == null ? null : $"bonus {bonus:N0} cr"), credits: total);
    }
}
