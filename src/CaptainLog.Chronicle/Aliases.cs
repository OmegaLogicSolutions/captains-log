using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using static CaptainLog.Chronicle.Report;

namespace CaptainLog.Chronicle;

internal sealed class Aliases
{
    private sealed record SystemAlias(long? SystemAddress, string? JournalName, string FriendlyName);
    private sealed record StationAlias(long MarketID, string FriendlyName);
    private sealed class Reference
    {
        public SystemAlias[] Systems { get; init; } = [];
        public StationAlias[] Stations { get; init; } = [];
    }

    private readonly Dictionary<long, string> systems = [];
    private readonly Dictionary<string, string> names = new(StringComparer.Ordinal);
    private readonly Dictionary<long, string> stations = [];

    public static Aliases Load(string output)
    {
        string path = Path.Combine(output, "Aliases.json");
        ChroniclePaths.CheckOutputEntry(path);
        Aliases result = new();
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (FileNotFoundException)
        {
            return result;
        }
        try
        {
            Reference? data = JsonSerializer.Deserialize<Reference>(json, new JsonSerializerOptions
            {
                AllowDuplicateProperties = false,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
            });
            if (data?.Systems == null || data.Stations == null)
            {
                throw new JsonException("Expected an object with optional Systems and Stations arrays.");
            }
            foreach (SystemAlias row in data.Systems)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.FriendlyName) ||
                    row.SystemAddress == null && row.JournalName == null ||
                    row.SystemAddress is long id && (id <= 0 || !result.systems.TryAdd(id, row.FriendlyName)) ||
                    row.JournalName is string name && (string.IsNullOrWhiteSpace(name) || !result.names.TryAdd(name, row.FriendlyName)))
                {
                    throw new JsonException("Invalid system or duplicate SystemAddress or JournalName.");
                }
            }
            foreach (StationAlias row in data.Stations)
            {
                if (row == null || row.MarketID <= 0 || string.IsNullOrWhiteSpace(row.FriendlyName) ||
                    !result.stations.TryAdd(row.MarketID, row.FriendlyName))
                {
                    throw new JsonException("Invalid station or duplicate MarketID.");
                }
            }
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Aliases.json: {error.Message}", error);
        }
        return result;
    }

    // Only the renderer emits these slots. Journal strings are escaped before insertion.
    public static string SystemLabel(string? name, long? address = null, bool narrative = false) =>
        name == null ? Encode(null) : $"<cl-{(narrative ? "story" : "system")}-{address}>{Encode(name)}</cl>";

    public static string Station(long? market, string? name) =>
        market == null ? Encode(name) : $"<cl-station-{market}>{Encode(name)}</cl>";

    public static string Location(string? system, string? place, long? market = null, bool narrative = false)
    {
        if (place == null && market == null)
        {
            return SystemLabel(system, narrative: narrative);
        }
        string site = Station(market, place ?? $"Market {market}");
        return system == null || place?.StartsWith(system, StringComparison.OrdinalIgnoreCase) == true
            ? site : $"{site} in {SystemLabel(system, narrative: narrative)}";
    }

    public string Resolve(string html, Career career) =>
        Regex.Replace(html, @"<cl-(system|story|station)-(\d*)>([^<]*)</cl>", match =>
        {
            string role = match.Groups[1].Value;
            string original = match.Groups[3].Value;
            string name = WebUtility.HtmlDecode(original);
            long? id = long.TryParse(match.Groups[2].Value, out long value) ? value : null;
            if (role == "station")
            {
                return stations.TryGetValue(value, out string? station) ? Encode(station) : original;
            }
            id ??= career.SystemAddresses.GetValueOrDefault(name);
            string? friendly = id is > 0 ? systems.GetValueOrDefault(id.Value) : names.GetValueOrDefault(name);
            return friendly == null ? original : role == "story" ? Encode(friendly) : $"{original} ({Encode(friendly)})";
        });
}
