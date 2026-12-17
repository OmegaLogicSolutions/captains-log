using System.Text.Json;

namespace CaptainLog.Chronicle;

internal static class RankNames
{
    // Numeric journal indices, see the rank appendix linked in Architecture.md.
    private static readonly Dictionary<string, (string Label, string[] Titles)> _ranks = new()
    {
        ["Combat"] = ("Combat", ["Harmless", "Mostly Harmless", "Novice", "Competent", "Expert", "Master", "Dangerous", "Deadly", "Elite"]),
        ["Trade"] = ("Trade", ["Penniless", "Mostly Penniless", "Peddler", "Dealer", "Merchant", "Broker", "Entrepreneur", "Tycoon", "Elite"]),
        ["Explore"] = ("Exploration", ["Aimless", "Mostly Aimless", "Scout", "Surveyor", "Explorer", "Pathfinder", "Ranger", "Pioneer", "Elite"]),
        ["Exobiologist"] = ("Exobiology", ["Directionless", "Mostly Directionless", "Compiler", "Collector", "Cataloguer", "Taxonomist", "Ecologist", "Geneticist", "Elite"]),
        ["Soldier"] = ("On-foot combat", ["Defenceless", "Mostly Defenceless", "Rookie", "Soldier", "Gunslinger", "Warrior", "Gladiator", "Deadeye", "Elite"]),
        ["CQC"] = ("CQC", ["Helpless", "Mostly Helpless", "Amateur", "Semi Professional", "Professional", "Champion", "Hero", "Legend", "Elite"]),
        ["Federation"] = ("Federal Navy", ["None", "Recruit", "Cadet", "Midshipman", "Petty Officer", "Chief Petty Officer", "Warrant Officer", "Ensign", "Lieutenant", "Lt. Commander", "Post Commander", "Post Captain", "Rear Admiral", "Vice Admiral", "Admiral"]),
        ["Empire"] = ("Imperial Navy", ["None", "Outsider", "Serf", "Master", "Squire", "Knight", "Lord", "Baron", "Viscount", "Count", "Earl", "Marquis", "Duke", "Prince", "King"])
    };

    public static IEnumerable<(string, string)> Read(JsonElement data)
    {
        foreach ((string key, (string label, string[] titles)) in _ranks)
        {
            if (Fields.NonNegative(data, key) is long index)
            {
                yield return (label, data.Text(key + "_Localised") ?? (index < titles.Length ? titles[index] : $"rank {index}"));
            }
        }
    }
}
