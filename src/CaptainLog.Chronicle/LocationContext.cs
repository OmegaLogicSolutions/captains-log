using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal static class LocationContext
{
    public static void Observe(Career career, JournalRecord record, TextWriter diagnostics)
    {
        string kind = record.EventName;
        JsonElement data = record.Payload;
        string? body = data.Text("Body");
        if (kind == "LeaveBody")
        {
            if (body == null || body == career.NearbyBody)
            {
                career.NearbyBody = null;
                career.OnSurface = false;
                career.Location = null;
            }
            return;
        }
        if (kind == "ApproachBody")
        {
            career.NearbyBody = body;
            career.OnSurface = false;
            career.Location = body;
            return;
        }
        if (kind is "SupercruiseEntry" or "Undocked")
        {
            career.OnSurface = false;
            career.Location = career.NearbyBody;
            return;
        }
        if (kind is "Touchdown" or "Liftoff" && !data.Flag("PlayerControlled"))
        {
            return;
        }
        if (kind is not ("Location" or "FSDJump" or "CarrierJump" or "Docked" or "SupercruiseExit"
            or "Touchdown" or "Liftoff" or "Embark" or "Disembark"))
        {
            return;
        }

        string? origin = career.SystemName;
        string? system = data.Text("StarSystem");
        if (system != null && Fields.NonNegative(data, "SystemAddress") is long address)
        {
            career.ObserveAddress(system, address);
        }
        bool changed = system != null && !system.Equals(origin, StringComparison.OrdinalIgnoreCase);
        bool jump = kind is "FSDJump" or "CarrierJump";
        if (jump || changed || kind == "Location")
        {
            career.NearbyBody = null;
            career.OnSurface = false;
            career.Control.LastSurfaceVessel = null;
            career.Location = null;
        }
        if (jump || system != null)
        {
            career.SystemName = system;
        }
        if (system == null && (jump || kind == "Location"))
        {
            diagnostics.WriteLine($"{record.Source}: missing system.");
        }

        if (!jump && (data.Flag("OnPlanet") || data.Text("BodyType") == "Planet" || kind is "Touchdown" or "Liftoff"))
        {
            career.NearbyBody = body ?? career.NearbyBody;
            career.OnSurface = kind == "Touchdown" || data.Flag("Landed") ||
                (kind is "Disembark" or "Embark" && data.Flag("OnPlanet"));
        }
        career.Location = Fields.Display(data, "StationName") ?? body ?? career.Location;
        if (changed || jump || kind == "Location")
        {
            career.Exploration.CurrentAddress = Fields.NonNegative(data, "SystemAddress")?.ToString();
        }
        if (changed || jump || kind == "Location" && data.TryGetProperty("StarPos", out _) || kind is "Docked" or "Touchdown" or "Liftoff")
        {
            TravelInterpreter.Record(career, record, origin, changed || jump, diagnostics);
        }
    }
}
