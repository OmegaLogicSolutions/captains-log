using System.Text.Json;
using static CaptainLog.Chronicle.WorkKind;

namespace CaptainLog.Chronicle;

internal sealed partial class ActivityInterpreter
{
    private Mission GetMission(long id)
    {
        if (!career.Missions.TryGetValue(id, out Mission? mission))
        {
            career.Missions[id] = mission = new();
        }
        return mission;
    }

    private static string Category(JsonElement data)
    {
        string template = data.Text("Name")?.ToLowerInvariant() ?? "";
        string family = template.Split('_').Skip(1).FirstOrDefault() ?? "";
        if (template.Contains("evacuat") || family.StartsWith("rescue", StringComparison.Ordinal) && data.Text("Commodity") == null)
        {
            return "Rescue and evacuation";
        }
        if (data.Flag("PassengerMission") || family.StartsWith("passenger", StringComparison.Ordinal))
        {
            return "Passenger transport";
        }
        return family switch
        {
            "delivery" or "deliverywing" or "smuggle" or "transport" => "Cargo transport",
            "collect" or "collectwing" or "source" => "Procurement",
            "assassinate" or "assassination" => "Assassination",
            "massacre" or "massacrewing" or "combat" => "Combat",
            "courier" or "data" => "Courier",
            "mining" or "miningwing" => "Mining",
            "salvage" or "recovery" or "rescue" => "Salvage and recovery",
            "exploration" or "research" or "expedition" => "Exploration and research",
            "onfoot" or "settlement" => "Settlement and on-foot operations",
            "altruism" or "altruismcredits" => "Donations",
            "scan" or "hack" or "hackmegaship" => "Scanning and infiltration",
            _ => "Other"
        };
    }

    private static string? Plain(string? text) =>
        text == null || text.StartsWith('$') || text.StartsWith("mission_", StringComparison.OrdinalIgnoreCase) ? null : text;

    private static void DescribeMission(Mission mission, JsonElement data, bool redirect)
    {
        string category = Category(data);
        if (mission.Category == "Other" || category != "Other" && !redirect && mission.Acceptance == null)
        {
            mission.Category = category;
        }
        mission.Faction ??= Plain(data.Text("Faction"));
        if (!redirect && mission.Resolution == null && mission.Acceptance == null)
        {
            mission.Target ??= Plain(data.Text("Target_Localised")) ?? Plain(data.Text("Target"));
            mission.TargetFaction ??= Plain(data.Text("TargetFaction"));
        }
        string? title = Plain(data.Text("NewObjective")) ?? Plain(data.Text("NewLocalisedName")) ?? Plain(data.Text("LocalisedName"))
            ?? Plain(data.Text("Objective"));
        if (title != null && (redirect || mission.Acceptance == null || mission.Objective == null))
        {
            mission.Objective = title;
        }
        else if (mission.Objective == null)
        {
            mission.Objective = Plain(data.Text("Target_Localised")) ?? Plain(data.Text("Commodity_Localised"));
        }
        string prefix = redirect ? "NewDestination" : "Destination";
        MissionDestination destination = new(Plain(data.Text(prefix + "System")), Plain(data.Text(prefix + "Station")),
            Plain(data.Text(prefix + "Settlement")), Fields.NonNegative(data, prefix + "SystemAddress"),
            Fields.NonNegative(data, prefix + "MarketID"));
        if (destination.SystemName != null || destination.Station != null || destination.Settlement != null)
        {
            mission.DestinationLocation = destination;
        }
    }

    private void MissionList()
    {
        foreach (string key in new[] { "Active", "Failed", "Complete" })
        {
            foreach (JsonElement row in Rows(key))
            {
                if (Fields.NonNegative(row, "MissionID") is not long id || id == 0)
                {
                    continue;
                }
                Mission mission = GetMission(id);
                mission.ListedActive |= key == "Active";
                if (mission.Category == "Other" && mission.Resolution == null)
                {
                    DescribeMission(mission, row, false);
                }
            }
        }
    }

    private void MissionEvent(WorkKind kind)
    {
        if (Id("MissionID") is not long id || id == 0)
        {
            diagnostics.WriteLine($"{record.Source}: mission identity unavailable.");
            return;
        }
        Mission mission = GetMission(id);
        if (mission.Resolution != null || kind == Accepted && mission.Acceptance != null)
        {
            return;
        }
        DescribeMission(mission, Data, kind == Redirected);
        Evidence evidence = new(record.Source, record.Timestamp, Pilot);
        if (kind == Accepted)
        {
            mission.Acceptance = evidence;
            mission.OriginalObjective = mission.Objective;
        }
        if (kind is Completed or Abandoned or Failed)
        {
            mission.Outcome = kind;
            mission.Resolution = evidence;
        }

        List<Resource> awards = [];
        if (kind == Completed)
        {
            awards.AddRange(Resources("MaterialsReward", Flow.MissionReward));
            awards.AddRange(Resources("CommodityReward", Flow.CargoReward, "Cargo"));
        }
        Add(ActionKind.Operation, Pilot, mission.Objective, credits: kind == Completed ? Number(Data, "Reward") : null,
            work: new(kind, awards.ToArray(), id, mission.Category, mission.Faction, mission.DestinationLocation,
                PriorAcceptance: kind == Accepted ? null : mission.Acceptance, OriginalObjective: mission.OriginalObjective));
    }

    private void MissionContext()
    {
        if (career.GameplayDate is not DateOnly date)
        {
            return;
        }
        Mission? mission;
        string activity;
        if (Id("MissionID") is long id && id > 0)
        {
            mission = career.Missions.GetValueOrDefault(id);
            activity = record.EventName switch
            {
                "CollectCargo" => $"Cargo collected · {DisplayName(Data, "Type")}",
                "MaterialCollected" => $"Material collected · {DisplayName(Data)}",
                "MarketBuy" => $"Purchase · {DisplayName(Data, "Type")}",
                _ => "Combat award"
            };
        }
        else if (record.EventName == "Bounty" && Plain(Data.Text("PilotName_Localised") ?? Data.Text("PilotName")) is string pilot &&
            Plain(Data.Text("VictimFaction")) is string faction)
        {
            Mission[] matches = career.Missions.Values.Where(m => m.Acceptance != null && m.Resolution == null &&
                m.Category == "Assassination" && m.Target == pilot && m.TargetFaction == faction).Take(2).ToArray();
            mission = matches.Length == 1 ? matches[0] : null;
            activity = "Bounty matching mission target and faction";
        }
        else
        {
            return;
        }
        if (mission == null || mission.Resolution != null)
        {
            return;
        }
        Day day = career.Working ??= new(date, []);
        string title = mission.OriginalObjective ?? mission.Objective ?? mission.Category;
        day.MissionNotes.Add(new(activity, title, mission.Acceptance));
    }

    private void Depot()
    {
        if (Id("MissionID") is not long id || id == 0 || Id("Count") is not long amount || amount == 0 ||
            Data.Text("UpdateType") is not ("Collect" or "Deliver"))
        {
            return;
        }
        Mission? mission = GetMission(id);
        bool closed = mission?.Resolution != null;
        if (closed)
        {
            // The personal transfer is evidence even though it cannot advance this mission.
            mission = null;
        }
        WorkKind kind = Data.Text("UpdateType") == "Collect" ? DepotCollection : DepotDelivery;
        string? commodity = CommodityKey(Data.Text("CargoType"));
        // A collection introduces another possible source. Any transfer retires the hint.
        PurchaseContext[]? candidates = Suppliers(commodity);
        bool eligible = kind == DepotDelivery && !closed && Id("StartMarketID") is null or 0;
        Add(ActionKind.Operation, Pilot, DisplayName(Data, "CargoType"), amount,
            commodity: commodity, suppliers: eligible ? candidates : null,
            work: new(kind, MissionId: id, Category: mission?.Category, Faction: mission?.Faction, DestinationLocation: mission?.DestinationLocation,
                PriorAcceptance: mission?.Acceptance, OriginalObjective: mission?.OriginalObjective, AfterResolution: closed));
    }
}
