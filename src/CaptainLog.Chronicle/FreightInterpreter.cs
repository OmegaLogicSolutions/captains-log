using System.Text.Json;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal sealed partial class ActivityInterpreter
{
    private void ReadFreight()
    {
        long? market = Id("MarketID");
        switch (record.EventName)
        {
            case "Location":
            case "Docked":
            case "Market":
            case "CarrierJump":
                MarketSite observed = Site(useDock: record.EventName == "Market");
                Context.Dock = observed;
                if (observed.Market is long id)
                {
                    Context.Markets[id] = observed;
                }
                break;
            case "FSDJump":
            case "Undocked":
                Context.Dock = null;
                break;
            case "Cargo" when Data.Text("Vessel") == "Ship" && Id("Count") == 0:
            case "Died":
            case "ShipyardNew":
            case "CargoTransfer":
            case "EjectCargo":
                Context.Purchases.Clear();
                break;
            case "MarketBuy":
            case "MarketSell":
                Transaction();
                break;
            case "ColonisationConstructionDepot" when market is long project &&
                Number(Data, "ConstructionProgress") is decimal progress and <= 1:
                Context.Progress[project] = progress;
                break;
            case "ColonisationContribution":
                Deliver(market);
                break;
        }
    }

    private void Transaction()
    {
        if (Id("Count") is not long quantity || quantity == 0)
        {
            career.Refinery.Reset();
            diagnostics.WriteLine($"{record.Source}: unavailable transaction quantity.");
            return;
        }
        bool buy = record.EventName == "MarketBuy";
        decimal? value = Number(Data, buy ? "TotalCost" : "TotalSale");
        if (value == null && Id(buy ? "BuyPrice" : "SellPrice") is long unit && unit <= decimal.MaxValue / quantity)
        {
            value = (decimal)unit * quantity;
        }
        string? key = CommodityKey(Data.Text("Type"));
        if (buy && key != null && Pilot is long ship)
        {
            Context.Purchases.TryAdd(key, []);
            Context.Purchases[key].Add(new(record.Source, ship, Site(), key, quantity, value));
        }
        Add(buy ? Purchase : MarketSale, Pilot, DisplayName(Data, "Type"), quantity, value,
            commodity: key, suppliers: buy ? null : Suppliers(key), work: buy ? null : MinedSale(key, quantity));
    }

    private void Deliver(long? market)
    {
        if (!Data.TryGetProperty("Contributions", out JsonElement rows) || rows.ValueKind != JsonValueKind.Array)
        {
            diagnostics.WriteLine($"{record.Source}: unavailable contributions.");
            return;
        }
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object || Fields.NonNegative(row, "Amount") is not long quantity || quantity == 0)
            {
                diagnostics.WriteLine($"{record.Source}: unavailable delivery quantity.");
                continue;
            }
            if (market is long id)
            {
                ProjectObservations project = Observations(id);
                project.DeliveryDays.Add(career.Entries.Count);
                if (Pilot is long ship)
                {
                    project.Vessels.Add(ship);
                }
            }
            string? key = CommodityKey(row.Text("Name"));
            Add(Delivery, Pilot, Fields.Display(row, "Name"), quantity, project: market,
                commodity: key ?? "?", suppliers: Suppliers(key));
        }
    }

    private MarketSite Site(bool useDock = true)
    {
        long? market = Id("MarketID") ?? (useDock ? Context.Dock?.Market : null);
        MarketSite? known = market is long id ? Context.Markets.GetValueOrDefault(id) : useDock ? Context.Dock : null;
        return new(market, Fields.Display(Data, "StationName") ?? known?.Station,
            Data.Text("StarSystem") ?? career.SystemName ?? known?.SystemName, Data.Text("StationType") ?? known?.Type);
    }

    // Consume hints once. The journal does not identify the provenance of individual units.
    private PurchaseContext[]? Suppliers(string? key)
    {
        if (key == null || !Context.Purchases.Remove(key, out List<PurchaseContext>? purchases))
        {
            return null;
        }
        return purchases.Where(p => p.Ship == Pilot).ToArray();
    }
}
