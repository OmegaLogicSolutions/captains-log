using System.Text.Json;
using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal sealed partial class ActivityInterpreter
{
    private VoucherShare[]? VoucherShares() =>
        Data.TryGetProperty("Factions", out JsonElement rows) && rows.ValueKind == JsonValueKind.Array
            ? rows.EnumerateArray().Where(row => row.ValueKind == JsonValueKind.Object)
                .Select(row => new VoucherShare(Fields.Display(row, "Faction"), Number(row, "Amount"))).ToArray()
            : null;

    private void ReadCombat()
    {
        if (Context.ConflictZone != null && !Context.Participated &&
            record.EventName is "FactionKillBond" or "CapShipBond" or "Bounty" or "PVPKill")
        {
            Context.Participated = true;
            Add(Participation, Pilot);
        }
        switch (record.EventName)
        {
            case "SupercruiseDestinationDrop":
                Context.Participated = false;
                string? intensity = Data.Text("Type")?.Split(':')[0] switch
                {
                    "$Warzone_PointRace_Low" => "Low intensity conflict zone",
                    "$Warzone_PointRace_Med" => "Medium intensity conflict zone",
                    "$Warzone_PointRace_High" => "High intensity conflict zone",
                    "$Operations_ExtremeCZ_BodySite_Name" => "Extreme conflict zone",
                    _ => null
                };
                Context.ConflictZone = intensity == null ? null : new(record.Source, intensity);
                break;
            case "SupercruiseEntry":
            case "Shutdown":
            case "Location":
            case "Docked":
            case "LoadGame":
            case "FSDJump":
            case "CarrierJump":
                Context.ConflictZone = null;
                break;
            case "FactionKillBond":
            case "CapShipBond":
                string? issuer = Fields.Display(Data, "AwardingFaction");
                string? victim = Fields.Display(Data, "VictimFaction");
                Add(record.EventName == "CapShipBond" ? CapitalBond : Bond, Pilot,
                    Join(issuer, victim == null ? null : $"against {victim}"), credits: Number(Data, "Reward"), support: issuer, opponent: victim);
                break;
            case "Bounty":
                Add(Bounty, Pilot, Join(Data.Text("Target_Localised"), Fields.Display(Data, "VictimFaction")),
                    credits: Number(Data, "TotalReward") ?? Number(Data, "Reward"));
                break;
            case "RedeemVoucher" when Data.Text("Type")?.ToLowerInvariant() is "combatbond" or "bounty":
                Add(Data.Text("Type")!.Equals("bounty", StringComparison.OrdinalIgnoreCase) ? BountyRedemption : BondRedemption,
                    description: Fields.Display(Data, "Faction"), credits: Number(Data, "Amount"),
                    income: new(null, null, null, VoucherShares(), Number(Data, "BrokerPercentage")));
                break;
            case "PVPKill":
                Add(PlayerKill, Pilot);
                break;
            case "Died":
                Add(Death);
                Context.ConflictZone = null;
                if (Pilot is long id && id == career.Control.Parent && !career.Fleet[id].Auxiliary)
                {
                    Add(Destruction, id);
                }
                break;
            case "Resurrect" when Data.Text("Option") == "rebuy":
                Add(Rebuy, career.Control.LostShip, credits: Number(Data, "Cost"));
                break;
            case "FighterDestroyed":
            case "SRVDestroyed":
                Add(record.EventName == "FighterDestroyed" ? FighterLoss : SrvLoss, Id("ID"));
                break;
        }
    }
}
