using System.Text.Json;
using CaptainLog.Journals;

namespace CaptainLog.Chronicle;

internal sealed partial class ActivityInterpreter
{
    private CampaignDate CampaignEvidence()
    {
        career.Working ??= new Day(career.GameplayDate!.Value, []);
        return new(career.Entries.Count, record.Timestamp);
    }

    private void ReadCampaigns()
    {
        switch (record.EventName)
        {
            case "ColonisationSystemClaim" when Id("SystemAddress") is long address:
                if (Data.Text("StarSystem") is string claimed)
                {
                    career.ObserveAddress(claimed, address);
                }
                career.Claims.TryAdd(address, new(Data.Text("StarSystem"), CampaignEvidence()));
                break;
            case "Docked":
            case "Location":
                IdentifyProject();
                break;
            case "ColonisationConstructionDepot" when Id("MarketID") is long market:
                if (Data.Flag("ConstructionComplete"))
                {
                    Observations(market).Completed ??= CampaignEvidence();
                }
                if (Data.Flag("ConstructionFailed"))
                {
                    Observations(market).Failed ??= CampaignEvidence();
                }
                break;
            case "CommunityGoal" when Data.TryGetProperty("CurrentGoals", out JsonElement goals)
                && goals.ValueKind == JsonValueKind.Array:
                foreach (JsonElement goal in goals.EnumerateArray())
                {
                    if (goal.ValueKind == JsonValueKind.Object && Fields.NonNegative(goal, "CGID") is long key)
                    {
                        Snapshot(Goal(key), goal);
                    }
                }
                break;
            case "CommunityGoalJoin" or "CommunityGoalReward" or "CommunityGoalDiscard" when Id("CGID") is long id:
                CommunityCampaign campaign = Goal(id);
                campaign.Title ??= Fields.Display(Data, "Name");
                campaign.SystemName ??= Data.Text("System");
                if (record.EventName == "CommunityGoalJoin")
                {
                    campaign.Join(CampaignEvidence());
                }
                else if (record.EventName == "CommunityGoalDiscard")
                {
                    campaign.Periods[^1].Withdrawn ??= CampaignEvidence();
                }
                else
                {
                    campaign.Rewards.Add(new(CampaignEvidence(), Number(Data, "Reward")));
                }
                break;
        }
    }

    private ProjectObservations Observations(long market) =>
        career.ConstructionSites.TryGetValue(market, out ProjectObservations? site)
            ? site : career.ConstructionSites[market] = new();

    private void IdentifyProject()
    {
        const string token = "$EXT_PANEL_ColonisationShip;";
        if (Id("SystemAddress") is long address && career.Claims.TryGetValue(address, out ConstructionCampaign? claim)
            && Data.Text("StationName") is string station && station.StartsWith(token, StringComparison.Ordinal)
            && Id("MarketID") is long market && (claim.Market == market || claim.Market == null && !career.Claims.Values.Any(c => c.Market == market)))
        {
            claim.Market = market;
            claim.Name = station[token.Length..].Trim();
        }
    }

    private CommunityCampaign Goal(long id) => career.Goals.TryGetValue(id, out CommunityCampaign? goal)
        ? goal : career.Goals[id] = new();

    private void Snapshot(CommunityCampaign goal, JsonElement row)
    {
        goal.Title = row.Text("Title") ?? goal.Title;
        goal.SystemName = row.Text("SystemName") ?? goal.SystemName;
        goal.Market = row.Text("MarketName") ?? goal.Market;
        goal.Tier = row.Text("TierReached") ?? goal.Tier;
        if (row.TryGetProperty("Expiry", out JsonElement expiry) && expiry.ValueKind == JsonValueKind.String
            && expiry.TryGetDateTimeOffset(out DateTimeOffset end))
        {
            goal.Expiry = end;
        }
        bool complete = row.Flag("IsComplete");
        CampaignDate date = new(career.Entries.Count, record.Timestamp);
        if (complete && goal.Completed == null && goal.Periods[^1].Withdrawn == null)
        {
            goal.Completed = CampaignEvidence();
        }
        if (complete && goal.Completed != null && row.TryGetProperty("IsSuccessful", out JsonElement outcome)
            && outcome.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            goal.Successful = outcome.GetBoolean();
        }
        GoalPeriod period = goal.Periods[^1];
        if (period.Withdrawn == null)
        {
            long? amount = Fields.NonNegative(row, "PlayerContribution");
            if (amount > 0 && amount != period.Latest)
            {
                date = CampaignEvidence();
            }
            period.Observe(date, amount, Fields.NonNegative(row, "PlayerPercentileBand"), complete,
                row.Flag("PlayerInTopRank") && Fields.NonNegative(row, "TopRankSize") is long size and > 0 ? size : null);
        }
    }
}
