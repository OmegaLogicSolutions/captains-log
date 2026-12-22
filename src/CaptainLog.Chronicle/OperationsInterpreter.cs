using System.Text.Json;
using static CaptainLog.Chronicle.WorkKind;

namespace CaptainLog.Chronicle;

internal sealed partial class ActivityInterpreter
{
    private IEnumerable<JsonElement> Rows(string key)
    {
        if (Data.TryGetProperty(key, out JsonElement rows) && rows.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement row in rows.EnumerateArray())
            {
                if (row.ValueKind == JsonValueKind.Object)
                {
                    yield return row;
                }
            }
        }
    }

    private static string DisplayName(JsonElement data, string field = "Name")
    {
        string? localized = Plain(data.Text(field + "_Localised"));
        string? raw = data.Text(field);
        string? fallback = Plain(raw);
        if (raw?.StartsWith('$') == true && raw.EndsWith("_name;", StringComparison.OrdinalIgnoreCase) && raw.Length > 7)
        {
            fallback = raw[1..^6];
        }
        string name = localized ?? fallback?.Replace('_', ' ') ?? "Unidentified item";
        return name.Length == 0 ? "Unidentified item" : char.ToUpperInvariant(name[0]) + name[1..];
    }

    private static string MaterialCategory(JsonElement item)
    {
        string? category = item.Text("Category") ?? item.Text("Category_Localised");
        return category?.TrimEnd(';').Split('_').Last().ToLowerInvariant() switch
        {
            "raw" => "Raw",
            "encoded" => "Encoded",
            "manufactured" => "Manufactured",
            "data" or "item" or "component" or "consumable" => "Odyssey",
            _ => "Unclassified"
        };
    }

    private IEnumerable<Resource> Resources(string field, Flow flow, string? category = null)
    {
        foreach (JsonElement row in Rows(field))
        {
            if ((Fields.NonNegative(row, "Count") ?? Fields.NonNegative(row, "Quantity")) is long quantity && quantity > 0)
            {
                yield return new(flow, category ?? MaterialCategory(row), DisplayName(row), quantity);
            }
        }
    }

    private void Supporting(IEnumerable<Resource> items)
    {
        foreach (Resource item in items)
        {
            if (career.GameplayDate is DateOnly date)
            {
                Day day = career.Working ??= new(date, []);
                day.Support.Add(item);
            }
        }
    }

    private void ReadOperations()
    {
        if (record.EventName is "USSDrop" or "SupercruiseDestinationDrop")
        {
            Context.SignalSource = record.EventName == "USSDrop" ||
                Data.Text("Type")?.Contains("USS", StringComparison.OrdinalIgnoreCase) == true;
        }
        else if (record.EventName is "SupercruiseEntry" or "FSDJump" or "Docked" or "Location" or "Died")
        {
            Context.SignalSource = false;
        }
        ObserveHold();
        if (record.EventName is "CollectCargo" or "Bounty" or "FactionKillBond" or "CapShipBond" or "MarketBuy" or "MaterialCollected")
        {
            MissionContext();
        }
        switch (record.EventName)
        {
            case "Missions": MissionList(); break;
            case "MissionAccepted": MissionEvent(Accepted); break;
            case "MissionRedirected": MissionEvent(Redirected); break;
            case "MissionCompleted": MissionEvent(Completed); break;
            case "MissionFailed": MissionEvent(Failed); break;
            case "MissionAbandoned": MissionEvent(Abandoned); break;
            case "CargoDepot": Depot(); break;
            case "ProspectedAsteroid": ProspectAsteroid(); break;
            case "MiningRefined": Refined(); break;
            case "MaterialCollected":
            case "CollectItems":
            case "BuyMicroResources":
            case "MaterialDiscarded":
                MaterialMovement();
                break;
            case "MaterialTrade":
                MaterialExchange();
                break;
            case "EngineerCraft":
                Supporting(Resources("Ingredients", Flow.Engineering));
                break;
            case "Synthesis":
                Add(ActionKind.Operation, description: DisplayName(Data), work: new(Synthesis, Resources("Materials", Flow.Synthesis).ToArray()));
                break;
            case "TechnologyBroker":
                string[] unlocks = Rows("ItemsUnlocked").Select(r => Plain(r.Text("Name_Localised"))).OfType<string>().Distinct().ToArray();
                Add(ActionKind.Operation, description: string.Join(", ", unlocks),
                    work: new(Broker, Resources("Materials", Flow.Broker).ToArray()));
                break;
            case "EngineerContribution":
                Contribute();
                break;
            case "SearchAndRescue":
                Add(ActionKind.Operation, description: DisplayName(Data), quantity: Id("Count"), credits: Number(Data, "Reward"), work: new(Rescue));
                break;
            case "PayFines":
            case "PayBounties":
                Add(ActionKind.Operation, credits: Number(Data, "Amount"), work: new(record.EventName == "PayFines" ? Fines : Bounties));
                break;
            case "PowerplayJoin":
                Add(ActionKind.Operation, description: Plain(Data.Text("Power")), work: new(Pledge));
                break;
            case "PowerplayDeliver":
                Add(ActionKind.Operation, description: Join(Plain(Data.Text("Power")), DisplayName(Data, "Type")),
                    quantity: Id("Count"), work: new(PowerDelivery));
                break;
            case "PowerplayMerits" when Id("MeritsGained") is long merits && merits > 0:
                Supporting([new(Flow.Merits, "Powerplay", Plain(Data.Text("Power")) ?? "Unknown power", merits)]);
                break;
        }
    }

    private void MaterialMovement()
    {
        if (Id("Count") is not long count || count == 0)
        {
            return;
        }
        bool odyssey = record.EventName is "CollectItems" or "BuyMicroResources";
        string category = odyssey ? "Odyssey" : MaterialCategory(Data);
        Flow flow = record.EventName switch
        {
            "MaterialDiscarded" => Flow.Discarded,
            "BuyMicroResources" => Flow.Purchased,
            _ => Flow.Collected
        };
        Resource resource = new(flow, category, DisplayName(Data), count);
        if (flow == Flow.Collected)
        {
            Add(ActionKind.Operation, Primary, quantity: count, work: new(Gather, [resource], SignalSource: Context.SignalSource));
        }
        else
        {
            Supporting([resource]);
        }
    }

    private void MaterialExchange()
    {
        List<Resource> exchange = [];
        foreach ((string key, Flow flow) in new[] { ("Paid", Flow.TradePaid), ("Received", Flow.TradeReceived) })
        {
            if (Data.TryGetProperty(key, out JsonElement item) && item.ValueKind == JsonValueKind.Object &&
                Fields.NonNegative(item, "Quantity") is long quantity && quantity > 0)
            {
                exchange.Add(new(flow, MaterialCategory(item), DisplayName(item, "Material"), quantity));
            }
        }
        if (exchange.Count > 0)
        {
            Add(ActionKind.Operation, work: new(Trade, exchange.ToArray()));
        }
    }

    private void Contribute()
    {
        bool material = Data.Text("Type") is "Materials" or "Material";
        string name = DisplayName(Data, material ? "Material" : "Commodity");
        long? amount = Id("Quantity");
        Resource[] items = material && amount > 0 ? [new(Flow.Contribution, MaterialCategory(Data), name, amount.Value)] : [];
        Add(ActionKind.Operation, description: Join(Data.Text("Engineer"), name), quantity: amount, work: new(Contribution, items));
    }
}
