using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal static class TravelInterpreter
{
    public static void Record(Career career, JournalRecord record, string? origin, bool visit, TextWriter diagnostics)
    {
        if (career.GameplayDate is not DateOnly date)
        {
            diagnostics.WriteLine($"{record.Source}: no usable gameplay date.");
            return;
        }
        JsonElement data = record.Payload;
        string kind = record.EventName;
        decimal? distance = null;
        if (kind == "FSDJump")
        {
            if (data.TryGetProperty("JumpDist", out JsonElement field) && field.ValueKind == JsonValueKind.Number
                && field.TryGetDecimal(out decimal value) && value >= 0)
            {
                distance = value;
            }
            else
            {
                diagnostics.WriteLine($"{record.Source}: unavailable jump distance.");
            }
        }

        long? ship = kind is "Touchdown" or "Liftoff" ? career.Control.LastSurfaceVessel : career.Control.Active;
        if (data.Flag("Taxi") || data.Flag("Multicrew") || data.Flag("OnFoot") || kind == "CarrierJump" ||
            (kind == "FSDJump" && ship is long active && career.Fleet[active].Auxiliary))
        {
            ship = null;
        }
        if (kind == "FSDJump" && ship == null)
        {
            diagnostics.WriteLine($"{record.Source}: no confirmed personal vessel for jump.");
        }
        career.Working ??= new Day(date, []);
        Travel travel = new(record.Source, record.Timestamp, kind, origin, career.SystemName,
            career.Location, ship, ship is long id ? career.Fleet[id].Label : null, distance, visit, ship is long key && career.Fleet[key].Name != null,
            Fields.NonNegative(data, "SystemAddress"));
        career.Working.Route.Add(travel);
        double[]? coordinates = null;
        if (kind is "Location" or "CarrierJump" or "FSDJump" &&
            data.TryGetProperty("StarPos", out JsonElement position) && position.ValueKind == JsonValueKind.Array &&
            position.GetArrayLength() == 3 && position.EnumerateArray().All(v => v.ValueKind == JsonValueKind.Number && double.IsFinite(v.GetDouble())))
        {
            coordinates = position.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        }
        career.Exploration.Observe(travel, coordinates);
    }
}
