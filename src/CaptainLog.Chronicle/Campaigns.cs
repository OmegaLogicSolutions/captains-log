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
    public long? TopRank { get; set; }
    public long? FinalTopRank { get; set; }
    public bool CompletionObserved { get; set; }
    public long? BestTopRank { get; set; }
    public long? Band { get; set; }
    public long? BestBand { get; set; }
    public long? FinalBand { get; set; }
    public HashSet<int> Changes { get; init; } = [];

    public void Observe(CampaignDate date, long? contribution, long? band, bool complete, long? topRank)
    {
        TopRank = topRank;
        if (complete)
        {
            CompletionObserved = true;
            FinalTopRank ??= topRank;
        }
        if (topRank is long size)
        {
            BestTopRank = Math.Min(BestTopRank ?? size, size);
        }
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
    public bool? Successful { get; set; }
    public DateTimeOffset? Expiry { get; set; }
    public CampaignDate? Completed { get; set; }
    public List<GoalPeriod> Periods { get; init; } = [new()];
    public List<GoalRewardRecord> Rewards { get; init; } = [];

    public bool Qualified() => Rewards.Count > 0 || Periods.Any(p => p.CompletionObserved && p.FirstPositive != null) ||
        (Periods[^1].Withdrawn == null && Periods[^1].FirstPositive != null);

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
        return Completed != null || Rewards.Count > 0 || Expiry <= horizon ? "Concluded" : "Active";
    }
}
