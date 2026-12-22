using System.Text;
using static CaptainLog.Chronicle.Report;

namespace CaptainLog.Chronicle;

internal static class CampaignReport
{
    private sealed record Profile(string Id, string Title, string Status, StringBuilder Body)
    {
        public Dictionary<int, HashSet<string>> References { get; } = [];

        public void Link(int entry, string action)
        {
            References.TryAdd(entry, []);
            References[entry].Add(action);
        }

        public void Event(string label, CampaignDate? date)
        {
            if (date != null)
            {
                Link(date.Entry, label);
                Body.Append($"<p>{label}{When(date.Time)}</p>");
            }
        }
    }

    private static string When(DateTimeOffset? date) =>
        date is DateTimeOffset time ? $" · {time.UtcDateTime:yyyy-MM-dd HH:mm} UTC" : "";

    public static Dictionary<int, StringBuilder> Render(StringBuilder html, Career career, Accomplishments totals, List<Entry> entries)
    {
        Dictionary<int, StringBuilder> links = [];
        List<Profile> profiles = [];
        foreach ((long address, ConstructionCampaign project) in career.Claims)
        {
            profiles.Add(Construction(career, totals, address, project));
        }
        foreach ((long id, CommunityCampaign goal) in career.Goals.Where(pair => pair.Value.Qualified()))
        {
            profiles.Add(Community(id, goal, career.LatestEvidence));
        }
        if (profiles.Count == 0)
        {
            return links;
        }
        html.Append("<details><summary>Campaigns</summary>");
        foreach (var group in profiles.GroupBy(p => p.Status is "In progress" or "Active").OrderByDescending(g => g.Key))
        {
            html.Append($"<details><summary>{(group.Key ? "Ongoing" : "Concluded")}</summary>");
            foreach (Profile profile in group)
            {
                html.Append($"<details id=\"{profile.Id}\"><summary>{profile.Title} · {profile.Status}</summary>{profile.Body}<ul>");
                foreach ((int index, HashSet<string> actions) in profile.References.OrderBy(pair => pair.Key))
                {
                    string label = string.Join(", ", actions);
                    html.Append($"<li><a href=\"#day-{index}\">{entries[index].Date:yyyy-MM-dd}</a> · {label}</li>");
                    links.TryAdd(index, new());
                    links[index].Append($"<p><a href=\"#{profile.Id}\">{profile.Title}</a> · {label}</p>");
                }
                html.Append("</ul></details>");
            }
            html.Append("</details>");
        }
        html.Append("</details>");
        return links;
    }

    private static Profile Construction(Career career, Accomplishments totals, long address, ConstructionCampaign project)
    {
        string title = string.IsNullOrWhiteSpace(project.Name) ? project.SystemName ?? "System claim" : project.Name;
        ProjectObservations site = project.Market is long id ? career.ConstructionSites.GetValueOrDefault(id) ?? new() : new();
        string status = site.Completed != null ? "Completed" : site.Failed != null ? "Failed" : "In progress";
        Profile profile = new($"claim-{address}", $"Construction — {(project.Market == null && project.Name == null ? Aliases.SystemLabel(title, address) : Aliases.Station(project.Market, title))}", status, new());
        StringBuilder body = profile.Body;
        body.Append($"<p>Initiated by CMDR {Encode(career.Name)} in {Aliases.SystemLabel(project.SystemName, address)}</p>");
        profile.Event("System claimed", project.Claim);
        profile.Event("Completion observed", site.Completed);
        profile.Event("Failure observed", site.Failed);
        if (project.Market is long market)
        {
            if (career.Context.Progress.TryGetValue(market, out decimal progress))
            {
                body.Append($"<p>Last observed project progress · {progress:0.##%}</p>");
            }
            if (totals.Projects.TryGetValue(market, out Materials? materials))
            {
                body.Append($"<p>Personally contributed {materials.Tonnes.Values.Sum():N0} t · " +
                    $"{ActivityReport.Deliveries(materials.Deliveries)} across {site.DeliveryDays.Count} " +
                    (site.DeliveryDays.Count == 1 ? "gameplay day</p>" : "gameplay days</p>"));
                body.Append($"<p>{ActivityReport.Manifest(materials, true)}</p>");
                foreach (long ship in site.Vessels)
                {
                    body.Append($"<p>{VesselReference(career, ship, career.Fleet.GetValueOrDefault(ship)?.Label, false)}</p>");
                }
                foreach (int entry in site.DeliveryDays)
                {
                    profile.Link(entry, "Personal deliveries");
                }
            }
            else
            {
                body.Append("<p>No personal deliveries recorded</p>");
            }
        }
        else
        {
            body.Append("<p>Construction site unconfirmed</p>");
        }
        return profile;
    }

    private static Profile Community(long id, CommunityCampaign goal, DateTimeOffset? horizon)
    {
        Profile profile = new($"goal-{id}", $"Community Goal — {Encode(goal.Title ?? goal.SystemName ?? "Title unavailable")}",
            goal.Status(horizon), new());
        StringBuilder body = profile.Body;
        if (goal.Market != null || goal.SystemName != null)
        {
            body.Append($"<p>{string.Join(", ", new[] { goal.Market == null ? null : Encode(goal.Market), goal.SystemName == null ? null : Aliases.SystemLabel(goal.SystemName) }.OfType<string>())}</p>");
        }
        if (horizon != null)
        {
            body.Append($"<p>Journal evidence through {horizon.Value.UtcDateTime:yyyy-MM-dd HH:mm} UTC</p>");
        }
        if (goal.Expiry is DateTimeOffset end)
        {
            body.Append($"<p>Scheduled expiry · {end.UtcDateTime:yyyy-MM-dd HH:mm} UTC</p>");
        }
        if (goal.Successful is bool successful)
        {
            body.Append($"<p>Recorded outcome · {(successful ? "Successful" : "Unsuccessful")}</p>");
        }
        if (goal.Tier != null)
        {
            body.Append($"<p>Collective tier · {Encode(goal.Tier)}</p>");
        }
        for (int index = 0; index < goal.Periods.Count; index++)
        {
            GoalPeriod period = goal.Periods[index];
            if (goal.Periods.Count > 1)
            {
                body.Append($"<h4>Participation period {index + 1}</h4>");
            }
            profile.Event("Enrolled", period.Joined);
            profile.Event($"First positive contribution observed · {period.FirstAmount:N0}", period.FirstPositive);
            foreach (int entry in period.Changes)
            {
                if (entry != period.FirstPositive?.Entry)
                {
                    profile.Link(entry, "Personal contribution updated");
                }
            }
            if (period.Latest != null)
            {
                body.Append($"<p>Last observed personal contribution · {period.Latest:N0}{When(period.LastObservation)}</p>");
            }
            if (period.Final != null)
            {
                body.Append($"<p>Final recorded contribution · {period.Final:N0}</p>");
            }
            if (period.BestTopRank != null)
            {
                body.Append($"<p>Best observed standing · Top {period.BestTopRank:N0}" +
                    (period.TopRank == null ? "" : $" · latest · Top {period.TopRank:N0}") +
                    (period.FinalTopRank == null ? "" : $" · final · Top {period.FinalTopRank:N0}") + "</p>");
            }
            if (period.Band != null && period.TopRank == null)
            {
                body.Append($"<p>Percentile band · latest {period.Band}% · best {period.BestBand}%" +
                    (period.FinalTopRank != null || period.FinalBand == null ? "" : $" · final {period.FinalBand}%") + "</p>");
            }
            profile.Event("Withdrawn", period.Withdrawn);
        }
        profile.Event("Completion observed", goal.Completed);
        foreach (GoalRewardRecord reward in goal.Rewards)
        {
            profile.Event("Reward collected" + (reward.Amount == null ? "" : $" · {reward.Amount:N0} cr"), reward.Date);
        }
        return profile;
    }
}
