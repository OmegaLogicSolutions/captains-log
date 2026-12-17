using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal sealed class Occupancy
{
    public long? Active { get; set; }
    public long? Parent { get; set; }
    public long? Deployed { get; set; }
    public long? LostShip { get; set; }
    public bool AwaitingRebuyLoadout { get; set; }
    public bool OnFoot { get; set; }
    public long? LastSurfaceVessel { get; set; }

    public void Apply(JournalRecord record, long? id, Dictionary<long, Vessel> fleet)
    {
        JsonElement data = record.Payload;
        if (record.EventName is "LoadGame" or "ShipyardSwap" or "ShipyardNew" or "Embark" or "Disembark" or "ShipyardBuy" or "JoinACrew")
        {
            LostShip = null;
            AwaitingRebuyLoadout = false;
        }
        switch (record.EventName)
        {
            case "LoadGame" when data.Text("Ship")?.Contains("suit", StringComparison.OrdinalIgnoreCase) == true:
            case "Disembark":
                if (data.Flag("SRV") && id.HasValue)
                {
                    Deployed = id;
                }
                Active = null;
                OnFoot = true;
                break;
            case "LoadGame":
            case "Embark":
            case "ShipyardSwap":
            case "ShipyardNew":
                Active = id;
                OnFoot = false;
                if (id is long selected && fleet[selected].Auxiliary)
                {
                    Deployed = selected;
                }
                else if (id.HasValue)
                {
                    Parent = id;
                    Deployed = null;
                }
                break;
            case "LaunchFighter":
            case "LaunchSRV":
            case "LaunchVessel":
                Deployed = id;
                if (data.Flag("PlayerControlled"))
                {
                    Active = id;
                    OnFoot = false;
                }
                break;
            case "FighterDestroyed":
            case "SRVDestroyed":
                if (Active == Deployed)
                {
                    Active = null;
                }
                Deployed = null;
                break;
            case "DockFighter" when id != null && id == Deployed:
            case "DockSRV" when id != null && id == Deployed:
                if (Active == id)
                {
                    Active = Parent;
                }
                Deployed = null;
                break;
            case "Touchdown":
            case "Liftoff":
                // A recalled mothership can land while its pilot remains in an SRV.
                LastSurfaceVessel = SurfaceVessel(data);
                break;
            case "Died":
                LostShip = Active == Parent && !data.Flag("OnFoot") && !data.Flag("Taxi") && !data.Flag("Multicrew") ? Active : null;
                AwaitingRebuyLoadout = false;
                Active = Parent = Deployed = null;
                OnFoot = false;
                break;
            case "Resurrect":
                AwaitingRebuyLoadout = LostShip.HasValue && data.Text("Option") == "rebuy";
                break;
            case "Loadout" when AwaitingRebuyLoadout:
                // Require both the explicit rebuy decision and a matching individual ship.
                if (id == LostShip)
                {
                    Active = Parent = id;
                }
                AwaitingRebuyLoadout = false;
                LostShip = null;
                break;
            case "ShipyardBuy":
            case "JoinACrew":
                Active = Parent = Deployed = null;
                OnFoot = false;
                break;
        }
    }

    private long? SurfaceVessel(JsonElement data)
    {
        if (data.Flag("Taxi") || data.Flag("Multicrew") || !data.TryGetProperty("PlayerControlled", out JsonElement flag))
        {
            return null;
        }
        return flag.ValueKind switch
        {
            JsonValueKind.True => Active,
            JsonValueKind.False when Deployed != null && Active != Parent => Parent,
            _ => null
        };
    }
}
