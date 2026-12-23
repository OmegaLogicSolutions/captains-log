using System.Text.Json;
using CaptainLog.Journals;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal sealed partial class ActivityInterpreter(Career career, JournalRecord record, TextWriter diagnostics)
{
    private JsonElement Data => record.Payload;
    private ActivityContext Context => career.Context;
    private bool Walking => career.Control.OnFoot || Data.Flag("OnFoot");
    private long? Pilot => Walking || Data.Flag("Taxi") || Data.Flag("Multicrew") ? null : career.Control.Active;

    public void Read(long? observed)
    {
        if (record.EventName is "LoadGame" or "Shutdown" or "Docked" or "Undocked" or "FSDJump" or "CarrierJump" or "Location")
        {
            Context.EngineeringSession = null;
        }
        switch (record.EventName)
        {
            case "Rank":
            case "Promotion":
                foreach ((string discipline, string rank) in RankNames.Read(Data))
                {
                    Context.Ranks[discipline] = rank;
                    if (record.EventName == "Promotion")
                    {
                        Add(Promotion, description: $"{discipline} — {rank}");
                    }
                }
                break;
            case "PowerplayRank" when Number(Data, "Rank") is decimal level:
                string power = Data.Text("Power") ?? "Powerplay";
                Context.Ranks[power] = $"Rank {level}";
                Add(PowerRank, description: $"{power} — rank {level}");
                break;
            case "Statistics" when Data.TryGetProperty("Trading", out JsonElement trading)
                && trading.ValueKind == JsonValueKind.Object && Number(trading, "Highest_Single_Transaction") is decimal highest:
                Context.HighestTransaction = highest;
                break;
            case "CommunityGoalReward":
                Add(GoalReward, description: Fields.Display(Data, "Name"), credits: Number(Data, "Reward"));
                break;
            case "ShipyardNew":
            case "ShipRedeemed":
                Add(Acquisition, observed, record.EventName == "ShipRedeemed" ? "Redeemed" : null);
                break;
            case "ShipyardSell":
            case "ShipyardBuy":
            case "ShipyardSwap":
                if (record.EventName == "ShipyardSell" || Id("SellShipID") != null)
                {
                    long? sold = Id("SellShipID");
                    if (sold is long former)
                    {
                        career.Fleet.TryAdd(former, new());
                        career.Fleet[former].Sold = true;
                    }
                    Add(Sale, sold, credits: Number(Data, record.EventName == "ShipyardSell" ? "ShipPrice" : "SellPrice"));
                }
                Context.Purchases.Clear();
                break;
            case "SetUserShipName" when observed is long ship:
                string? name = Data.Text("UserShipName");
                string? ident = Data.Text("UserShipId");
                if (name != null || ident != null || IsEmpty("UserShipName") || IsEmpty("UserShipId"))
                {
                    Add(Naming, ship, Join(name ?? (IsEmpty("UserShipName") ? "name cleared" : null),
                        ident ?? (IsEmpty("UserShipId") ? "registration cleared" : null)));
                }
                break;
            case "EngineerCraft":
                Craft();
                break;
            case "ModuleBuy":
            case "ModuleSell":
            case "ModuleStore":
            case "ModuleRetrieve":
            case "ModuleSwap":
            case "MassModuleStore":
                ChangeModule();
                break;
            default:
                ReadCombat();
                break;
        }
        ReadOperations();
        ReadCampaigns();
        ReadFreight();
        ReadExploration();
    }

    private sealed record Observation(Discovery Type, string? SystemName, string? Body);

    private void AddFinding(Discovery type, long? vessel, string? system, string? body = null, string? description = null) =>
        Add(Finding, vessel, description, observation: new(type, system, body));

    private void Add(ActionKind kind, long? ship = null, string? description = null, long? quantity = null,
        decimal? credits = null, long? project = null, string? commodity = null, PurchaseContext[]? suppliers = null,
        Modification? modification = null, string? support = null, string? opponent = null, Observation? observation = null,
        Work? work = null, ModuleEvidence? module = null, IncomeEvidence? income = null)
    {
        if (career.GameplayDate is not DateOnly date)
        {
            return;
        }
        if (kind is not (Engineering or Experimental))
        {
            Context.EngineeringSession = null;
        }
        Day day = career.Working ??= new Day(date, []);
        string? label = ship is long id ? career.Fleet.GetValueOrDefault(id)?.Label : null;
        MarketSite? site = kind is Purchase or MarketSale or Delivery or BountyRedemption or BondRedemption or Biology or Cartography or Outfitting or ModuleChange ? Site() : null;
        Engagement? engagement = kind is Participation or Bond or CapitalBond or Bounty or PlayerKill or Death
            || work?.Kind == WorkKind.Gather ? Context.ConflictZone : null;
        string? place = engagement?.Intensity ?? site?.Station ?? Fields.Display(Data, "StationName")
            ?? (Id("MarketID") == null ? career.Location : null);
        string? system = observation == null ? Data.Text("StarSystem") ?? career.SystemName : observation.SystemName;
        if (observation != null)
        {
            place = observation.Body;
        }
        else if (work?.Kind == WorkKind.Gather)
        {
            place = Fields.Display(Data, "StationName") ?? Data.Text("Body") ?? career.Location;
        }
        if (site == null && observation == null && engagement == null && place != null)
        {
            MarketSite dock = Site();
            if (dock.Station == place && dock.Market != null)
            {
                site = dock;
            }
        }
        if (system != null && Id("SystemAddress") is long address)
        {
            career.ObserveAddress(system, address);
        }
        int routeIndex = day.Route.Count + (kind == Destination && record.EventName is "FSDJump" or "CarrierJump" ? 1 : 0);
        day.Activities.Add(new(new(record.Source, record.Timestamp, ship), routeIndex, kind, label,
            system, place,
            description, quantity, credits, project, commodity, suppliers, kind is not (Finding or Destination or Biology or Cartography) && Walking,
            ship is long key && career.Fleet.GetValueOrDefault(key)?.Name != null, site, engagement, modification, support, opponent, observation?.Type, work, module, income));
    }

    private bool IsEmpty(string key) =>
        Data.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.String && value.ValueEquals("");

    private long? Id(string key) => Fields.NonNegative(Data, key);

    private static decimal? Number(JsonElement data, string key) =>
        data.TryGetProperty(key, out JsonElement field) && field.ValueKind == JsonValueKind.Number &&
        field.TryGetDecimal(out decimal value) && value >= 0 ? value : null;

    private static string? CommodityKey(string? token)
    {
        string? key = token?.Trim().TrimStart('$').TrimEnd(';').ToUpperInvariant();
        if (key?.EndsWith("_NAME", StringComparison.Ordinal) == true)
        {
            key = key[..^5];
        }
        return string.IsNullOrEmpty(key) ? null : key;
    }

    private static string Join(params string?[] parts) => string.Join(" · ", parts.OfType<string>());
}
