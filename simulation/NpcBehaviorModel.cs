namespace CrimeTime.Simulation;

public sealed class NpcBehaviorProfile
{
    public float RoutineCompliance { get; set; } = 0.9f;
    public float Punctuality { get; set; } = 0.8f;
    public float PurchaseReliability { get; set; } = 0.9f;
    public float Adaptability { get; set; } = 0.5f;
    public float StressSensitivity { get; set; } = 0.5f;
    public int MaximumDepartureDelayMinutes { get; set; } = 5;

    public void Clamp()
    {
        RoutineCompliance = Math.Clamp(RoutineCompliance, 0f, 1f);
        Punctuality = Math.Clamp(Punctuality, 0f, 1f);
        PurchaseReliability = Math.Clamp(PurchaseReliability, 0f, 1f);
        Adaptability = Math.Clamp(Adaptability, 0f, 1f);
        StressSensitivity = Math.Clamp(StressSensitivity, 0f, 1f);
        MaximumDepartureDelayMinutes = Math.Clamp(MaximumDepartureDelayMinutes, 0, 120);
    }
}

public sealed class NpcAdaptationState
{
    public int MissedActivities { get; private set; }
    public int DelayedDepartures { get; private set; }
    public int PlanAdjustments { get; private set; }
    public int Disruptions { get; private set; }
    public int LastAdaptationMinute { get; private set; } = -1;
    public float DisruptionLevel { get; private set; }
    public string? LastReason { get; private set; }

    public void RecordMissed(int minute, string reason)
    {
        MissedActivities++;
        LastAdaptationMinute = minute;
        LastReason = reason;
        DisruptionLevel = Math.Clamp(DisruptionLevel + 0.08f, 0f, 1f);
    }

    public void RecordDelay(int minute, string reason)
    {
        DelayedDepartures++;
        LastAdaptationMinute = minute;
        LastReason = reason;
        DisruptionLevel = Math.Clamp(DisruptionLevel + 0.04f, 0f, 1f);
    }

    public void RecordPlanAdjustment(int minute, string reason)
    {
        PlanAdjustments++;
        LastAdaptationMinute = minute;
        LastReason = reason;
        DisruptionLevel = Math.Clamp(DisruptionLevel + 0.05f, 0f, 1f);
    }

    public void RecordDisruption(int minute, string reason)
    {
        Disruptions++;
        LastAdaptationMinute = minute;
        LastReason = reason;
        DisruptionLevel = Math.Clamp(DisruptionLevel + 0.15f, 0f, 1f);
    }

    public void Recover(int minute, float adaptability)
    {
        if (LastAdaptationMinute < 0 || minute <= LastAdaptationMinute) return;
        DisruptionLevel = Math.Clamp(DisruptionLevel - Math.Clamp(adaptability, 0f, 1f) * 0.01f, 0f, 1f);
    }

    public void Restore(int missedActivities, int delayedDepartures, int planAdjustments, int disruptions, int lastAdaptationMinute, float disruptionLevel, string? lastReason)
    {
        MissedActivities = Math.Max(0, missedActivities);
        DelayedDepartures = Math.Max(0, delayedDepartures);
        PlanAdjustments = Math.Max(0, planAdjustments);
        Disruptions = Math.Max(0, disruptions);
        LastAdaptationMinute = lastAdaptationMinute;
        DisruptionLevel = Math.Clamp(disruptionLevel, 0f, 1f);
        LastReason = lastReason;
    }
}

/// <summary>
/// Provides uncertainty without a mutable random stream. The same seed, resident,
/// activity and minute always produce the same result, which keeps replays stable.
/// </summary>
public sealed class NpcVariabilityModel
{
    public NpcVariabilityModel(int seed = 1337, bool enabled = false)
    {
        Seed = seed;
        Enabled = enabled;
    }

    public int Seed { get; private set; }
    public bool Enabled { get; private set; }

    public void RestoreConfiguration(int seed, bool enabled)
    {
        Seed = seed;
        Enabled = enabled;
    }

    public bool ShouldSkip(Resident resident, ScheduleEntry activity, int totalMinute)
    {
        if (!Enabled || !IsOptional(activity.Activity)) return false;
        resident.Behavior.Clamp();
        if (resident.Behavior.RoutineCompliance <= 0f) return true;
        if (resident.Behavior.RoutineCompliance >= 1f) return false;
        float probability = (1f - resident.Behavior.RoutineCompliance) * 0.35f;
        return Roll(resident.Id, $"skip:{activity.Activity}:{activity.LocationId}", totalMinute) < probability;
    }

    public int DepartureDelay(Resident resident, ScheduleEntry activity, int totalMinute)
    {
        if (!Enabled || activity.Activity != ActivityKind.Commute) return 0;
        resident.Behavior.Clamp();
        if (resident.Behavior.Punctuality >= 1f) return 0;
        if (resident.Behavior.Punctuality <= 0f) return resident.Behavior.MaximumDepartureDelayMinutes;
        int maximum = resident.Behavior.MaximumDepartureDelayMinutes;
        return (int)MathF.Floor((1f - resident.Behavior.Punctuality) * maximum * (float)Roll(resident.Id, $"delay:{activity.LocationId}", totalMinute));
    }

    public bool ShouldPurchase(Resident resident, ScheduleEntry activity, int totalMinute)
    {
        if (!Enabled || activity.Activity is not (ActivityKind.GroceryShopping or ActivityKind.Lunch or ActivityKind.RestaurantMeal)) return true;
        resident.Behavior.Clamp();
        if (resident.Behavior.PurchaseReliability <= 0f) return false;
        if (resident.Behavior.PurchaseReliability >= 1f) return true;
        return Roll(resident.Id, $"purchase:{activity.Activity}:{activity.LocationId}", totalMinute) < resident.Behavior.PurchaseReliability;
    }

    public double Roll(string residentId, string purpose, int totalMinute)
    {
        unchecked
        {
            uint hash = 2166136261u;
            hash = (hash ^ (uint)Seed) * 16777619u;
            foreach (char character in residentId + "|" + purpose + "|" + totalMinute)
                hash = (hash ^ character) * 16777619u;
            return hash / (double)uint.MaxValue;
        }
    }

    private static bool IsOptional(ActivityKind activity)
        => activity is ActivityKind.GroceryShopping or ActivityKind.RestaurantMeal or ActivityKind.Recreation or ActivityKind.FreeTime or ActivityKind.Errand;
}
