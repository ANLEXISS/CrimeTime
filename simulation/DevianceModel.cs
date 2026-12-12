namespace CrimeTime.Simulation;

public enum NpcArchetype
{
    Civilian,
    DeviantDriver,
    Dealer,
    Pickpocket,
    GangMember,
    GangLeader
}

public enum CrimePointKind
{
    DrugMarket,
    PickpocketZone,
    GangTerritory
}

public enum TrafficControlKind
{
    None,
    Stop,
    Yield,
    TrafficLight
}

public enum TrafficLightState
{
    Green,
    Amber,
    Red
}

public sealed class NpcDevianceProfile
{
    // The Probability suffix is kept for save/console compatibility. The
    // current resolver treats these values as deterministic activation
    // intensities and never samples them as random action chances.
    public float SpeedingProbability { get; set; }
    public float SignalViolationProbability { get; set; }
    public float AccidentProbability { get; set; }
    public float CrimeActivityProbability { get; set; }
    public float AggressionProbability { get; set; }

    public void Clamp()
    {
        SpeedingProbability = Math.Clamp(SpeedingProbability, 0f, 1f);
        SignalViolationProbability = Math.Clamp(SignalViolationProbability, 0f, 1f);
        AccidentProbability = Math.Clamp(AccidentProbability, 0f, 1f);
        CrimeActivityProbability = Math.Clamp(CrimeActivityProbability, 0f, 1f);
        AggressionProbability = Math.Clamp(AggressionProbability, 0f, 1f);
    }
}

public sealed class CriminalGroup
{
    public CriminalGroup(string id, string name, float aggression)
    {
        Id = id;
        Name = name;
        Aggression = aggression;
        Clamp();
    }

    public string Id { get; }
    public string Name { get; }
    public List<string> MemberIds { get; } = new();
    public List<string> OwnedBuildingIds { get; } = new();
    public float Aggression { get; set; }
    public decimal Cash { get; set; }

    public void Clamp() => Aggression = Math.Clamp(Aggression, 0f, 1f);
}

public sealed class CrimePoint
{
    public CrimePoint(string id, string buildingId, CrimePointKind kind, string ownerGroupId)
    {
        Id = id;
        BuildingId = buildingId;
        Kind = kind;
        OwnerGroupId = ownerGroupId;
    }

    public string Id { get; }
    public string BuildingId { get; }
    public CrimePointKind Kind { get; }
    public string OwnerGroupId { get; set; }
    public List<string> SellerIds { get; } = new();
    public bool Active { get; set; } = true;
    public float Heat { get; set; }
    public string ProductId { get; set; } = "drug-dose";
    public int Stock { get; set; } = 40;
    public int RestockBatch { get; set; } = 20;
    public int RestockThreshold { get; set; } = 8;
    public decimal UnitPrice { get; set; } = 45m;
    public decimal WholesaleUnitCost { get; set; } = 18m;
    public int LastStockoutDay { get; set; } = -1;

    public void Clamp()
    {
        Heat = Math.Clamp(Heat, 0f, 1f);
        Stock = Math.Max(0, Stock);
        RestockBatch = Math.Max(1, RestockBatch);
        RestockThreshold = Math.Clamp(RestockThreshold, 0, Stock + RestockBatch);
        UnitPrice = Math.Max(0m, UnitPrice);
        WholesaleUnitCost = Math.Max(0m, WholesaleUnitCost);
    }
}

public sealed record TrafficRuleObservation(
    string SegmentId,
    int SpeedLimitKmh,
    TrafficControlKind ControlKind,
    TrafficLightState LightState,
    string? SignId)
{
    public bool RequiresStop => ControlKind == TrafficControlKind.Stop;
    public bool RequiresYield => ControlKind == TrafficControlKind.Yield;
    public bool IsRedLight => ControlKind == TrafficControlKind.TrafficLight && LightState == TrafficLightState.Red;
}
