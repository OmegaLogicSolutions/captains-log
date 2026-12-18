using System.Text.Json;

namespace CaptainLog.Chronicle;

// A bound on demonstrable provenance, never a reconstruction of inventory.
internal sealed class RefineryHold
{
    public long? Ship { get; set; }
    public Dictionary<string, long> Tonnes { get; init; } = [];

    public void Reset(long? ship = null)
    {
        Ship = ship;
        Tonnes.Clear();
    }
}

internal sealed partial class ActivityInterpreter
{
    private long? MiningShip => Pilot is long ship && career.Fleet.GetValueOrDefault(ship)?.Auxiliary == false ? ship : null;

    private void ProspectAsteroid()
    {
        List<string> minerals = Rows("Materials").Select(m => DisplayName(m)).Distinct().ToList();
        if (Data.Text("MotherlodeMaterial") != null)
        {
            minerals.Add("Motherlode · " + DisplayName(Data, "MotherlodeMaterial"));
        }
        string? content = Plain(Data.Text("Content_Localised")) ?? Plain(Data.Text("Content"));
        Add(ActionKind.Operation, MiningShip, content, work: new(WorkKind.Prospect, Minerals: minerals.ToArray()));
    }

    private void Refined()
    {
        // The journal emits one MiningRefined per unit of cargo produced.
        string name = DisplayName(Data, "Type");
        Add(ActionKind.Operation, MiningShip, name, 1,
            work: new(WorkKind.Refine, [new(Flow.Refined, "Refinery", name, 1)]));
        RefineryHold hold = career.Refinery;
        string? key = CommodityKey(Data.Text("Type"));
        if (key == null || hold.Ship == null || hold.Ship != MiningShip)
        {
            hold.Reset();
            return;
        }
        hold.Tonnes[key] = hold.Tonnes.GetValueOrDefault(key) + 1;
    }

    private bool InventoryMatches(RefineryHold hold)
    {
        if (!Data.TryGetProperty("Inventory", out JsonElement inventory))
        {
            return true;
        }
        if (inventory.ValueKind != JsonValueKind.Array)
        {
            return false;
        }
        Dictionary<string, long> remaining = new(hold.Tonnes);
        foreach (JsonElement row in inventory.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object || CommodityKey(row.Text("Name")) is not string key ||
                Fields.NonNegative(row, "Count") is not long count || count > remaining.GetValueOrDefault(key) ||
                Fields.NonNegative(row, "Stolen") > 0)
            {
                return false;
            }
            remaining[key] = remaining.GetValueOrDefault(key) - count;
        }
        return remaining.Values.All(value => value == 0);
    }

    private void ObserveHold()
    {
        RefineryHold hold = career.Refinery;
        switch (record.EventName)
        {
            case "Cargo" when Data.Text("Vessel") == "Ship":
                if (Id("Count") == 0 && (!Data.TryGetProperty("Inventory", out JsonElement inventory) ||
                    inventory.ValueKind == JsonValueKind.Array && inventory.GetArrayLength() == 0))
                {
                    hold.Reset(MiningShip);
                }
                else if (Id("Count") != hold.Tonnes.Values.Sum() || hold.Ship != MiningShip || !InventoryMatches(hold))
                {
                    hold.Reset();
                }
                break;
            case "Cargo" when Data.Text("Vessel") == null:
            case "LoadGame":
            case "Shutdown":
            case "Died":
            case "ShipyardNew":
            case "ShipyardBuy":
            case "ShipyardSwap":
            case "CargoTransfer":
            case "CollectCargo":
            case "EjectCargo":
            case "MarketBuy":
            case "CargoDepot":
            case "MissionCompleted":
            case "MissionAccepted":
            case "EngineerContribution":
            case "TechnologyBroker":
            case "ColonisationContribution":
            case "PowerplayCollect":
            case "PowerplayDeliver":
            case "SearchAndRescue":
                hold.Reset();
                break;
        }
    }

    private Work? MinedSale(string? key, long quantity)
    {
        RefineryHold hold = career.Refinery;
        if (hold.Ship == null || hold.Ship != MiningShip || key == null || hold.Tonnes.GetValueOrDefault(key) < quantity ||
            Data.Flag("StolenGoods"))
        {
            hold.Reset();
            return null;
        }
        hold.Tonnes[key] -= quantity;
        return new(WorkKind.MinedSale, [new(Flow.MinedSale, "Sales", DisplayName(Data, "Type"), quantity)]);
    }
}
