namespace CaptainLog.Chronicle;

internal sealed record CampaignDate(int Entry, DateTimeOffset? Time);

internal sealed record ConstructionCampaign(string? SystemName, CampaignDate Claim)
{
    public long? Market { get; set; }
    public string? Name { get; set; }
}

internal sealed class ProjectObservations
{
    public CampaignDate? Completed { get; set; }
    public CampaignDate? Failed { get; set; }
    public HashSet<int> DeliveryDays { get; init; } = [];
    public HashSet<long> Vessels { get; init; } = [];
}

internal sealed record GoalRewardRecord(CampaignDate Date, decimal? Amount);

internal sealed class GoalPeriod
{
    public CampaignDate? Joined { get; set; }
    public CampaignDate? Withdrawn { get; set; }
    public CampaignDate? FirstPositive { get; set; }
    public long? FirstAmount { get; set; }
    public DateTimeOffset? LastObservation { get; set; }
    public long? Latest { get; set; }
    public long? Final { get; set; }
    public long? Band { get; set; }
    public long? BestBand { get; set; }
    public long? FinalBand { get; set; }
    public HashSet<int> Changes { get; init; } = [];

    public void Observe(CampaignDate date, long? contribution, long? band, bool complete)
    {
        if (contribution is long amount)
        {
            if (amount > 0)
            {
                FirstPositive ??= date;
                FirstAmount ??= amount;
                if (Latest != amount)
                {
                    Changes.Add(date.Entry);
                }
            }
            Latest = amount;
            LastObservation = date.Time;
            if (complete)
            {
                Final = amount;
            }
        }
        if (band is long standing and <= 100)
        {
            Band = standing;
            BestBand = Math.Min(BestBand ?? standing, standing);
            if (complete)
            {
                FinalBand = standing;
            }
        }
    }
}

internal sealed class CommunityCampaign
{
    public string? Title { get; set; }
    public string? SystemName { get; set; }
    public string? Market { get; set; }
    public string? Tier { get; set; }
    public DateTimeOffset? Expiry { get; set; }
    public CampaignDate? Completed { get; set; }
    public List<GoalPeriod> Periods { get; init; } = [new()];
    public List<GoalRewardRecord> Rewards { get; init; } = [];

    public bool Qualified() => Rewards.Count > 0 || Periods.Any(p => p.FirstPositive != null);

    public void Join(CampaignDate date)
    {
        if (Periods[^1].Withdrawn != null)
        {
            Periods.Add(new());
        }
        Periods[^1].Joined ??= date;
    }

    public string Status(DateTimeOffset? horizon)
    {
        if (Periods[^1].Withdrawn != null)
        {
            return "Withdrawn";
        }
        if (Completed != null)
        {
            return "Completed";
        }
        if (Rewards.Count > 0)
        {
            return "Ended · reward collected";
        }
        return Expiry <= horizon ? "Ended by schedule · outcome unavailable" : "In progress";
    }
}
