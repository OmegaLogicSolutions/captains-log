using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal static class VesselProfiles
{
    public static long? Observe(Career career, JournalRecord record)
    {
        JsonElement data = record.Payload;
        string kind = record.EventName;
        if (kind == "StoredShips")
        {
            UpdateStored(career, data, "ShipsHere");
            UpdateStored(career, data, "ShipsRemote");
            return null;
        }
        string? key = kind switch
        {
            "LoadGame" or "Loadout" or "ShipyardSwap" or "SetUserShipName" => "ShipID",
            "ShipyardNew" => "NewShipID",
            "LaunchVessel" or "LaunchSRV" or "DockSRV" or "Embark" or "Disembark" => "ID",
            _ => null
        };
        if (key == null || data.Flag("Taxi") || data.Flag("Multicrew") ||
            data.Text("Ship")?.Contains("suit", StringComparison.OrdinalIgnoreCase) == true ||
            ReadId(data, key) is not long id)
        {
            return null;
        }

        if (!career.Fleet.TryGetValue(id, out Vessel? vessel))
        {
            vessel = new Vessel();
            career.Fleet.Add(id, vessel);
        }
        Update(vessel, data);
        vessel.Auxiliary |= kind is "LaunchVessel" or "LaunchSRV" or "DockSRV" || data.Flag("SRV")
            || vessel.Type?.ToLowerInvariant() is "lander01" or "testbuggy";
        return id;
    }

    private static long? ReadId(JsonElement data, string key) =>
        data.TryGetProperty(key, out JsonElement field) && field.ValueKind == JsonValueKind.Number &&
        field.TryGetInt64(out long id) && id >= 0 ? id : null;

    private static void UpdateStored(Career career, JsonElement data, string key)
    {
        if (!data.TryGetProperty(key, out JsonElement array) || array.ValueKind != JsonValueKind.Array)
        {
            return;
        }
        foreach (JsonElement item in array.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object && ReadId(item, "ShipID") is long id &&
                career.Fleet.TryGetValue(id, out Vessel? vessel))
            {
                Update(vessel, item);
            }
        }
    }

    private static void Update(Vessel vessel, JsonElement data)
    {
        string? type = data.Text("Ship") ?? data.Text("ShipType") ?? data.Text("VesselType") ?? data.Text("SRVType");
        string? localized = data.Text("Ship_Localised") ?? data.Text("ShipType_Localised")
            ?? data.Text("VesselType_Localised") ?? data.Text("SRVType_Localised");
        if (type != null && !type.Equals(vessel.Type, StringComparison.OrdinalIgnoreCase))
        {
            vessel.Type = type;
            vessel.Localized = null;
        }
        if (localized != null && !localized.StartsWith('$'))
        {
            vessel.Localized = localized;
        }
        vessel.Name = data.Text("UserShipName") ?? data.Text("ShipName") ?? vessel.Name;
        vessel.Ident = data.Text("UserShipId") ?? data.Text("ShipIdent") ?? vessel.Ident;
    }
}
