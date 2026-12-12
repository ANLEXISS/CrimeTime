namespace CrimeTime.Simulation;

public enum OperationPhase
{
    Preparation,
    Infiltration,
    Inside,
    ObjectiveSecured,
    Extraction,
    Completed,
    Failed
}

public enum ExtractionMethod
{
    PublicExit,
    Vehicle,
    ServiceRoute,
    HiddenRoute,
    EmergencyRoute
}

public sealed record OperationPlan(
    string Id,
    string TargetBuildingId,
    string ObjectiveId,
    AccessMethod EntryMethod,
    string ExtractionBuildingId,
    ExtractionMethod ExtractionMethod,
    int PlannedStartMinute,
    IReadOnlyList<string> ParticipantIds);

public sealed record OperationResult(
    bool Success,
    OperationPhase Phase,
    bool AlarmRaised,
    bool EvidenceCreated,
    string Description);

public sealed class OperationRun
{
    private long _sequence;

    public OperationRun(OperationPlan plan, int day, int startMinute, PlayerCapabilities capabilities)
    {
        Plan = plan;
        Day = day;
        StartMinute = startMinute;
        Capabilities = capabilities;
        Phase = OperationPhase.Preparation;
    }

    public OperationPlan Plan { get; }
    public PlayerCapabilities Capabilities { get; }
    public int Day { get; }
    public int StartMinute { get; }
    public OperationPhase Phase { get; private set; }
    public bool AlarmRaised { get; private set; }
    public bool EvidenceCreated { get; private set; }
    public IReadOnlyList<WorldEvent> Events => _events;
    private readonly List<WorldEvent> _events = new();

    public OperationResult Enter(CityWorld city, int minuteOfDay)
    {
        if (Phase != OperationPhase.Preparation)
            return Reject("L'opération n'est pas dans sa phase de préparation.");
        if (!city.Buildings.ContainsKey(Plan.TargetBuildingId))
            return Fail("Le bâtiment cible n'existe pas.");

        Phase = OperationPhase.Infiltration;
        var access = GameplayRules.EvaluateAccess(city, Plan.TargetBuildingId, Plan.EntryMethod, minuteOfDay, Capabilities);
        AlarmRaised |= access.AlarmRaised;
        EvidenceCreated |= access.EvidenceCreated;
        if (!access.Allowed) return Fail(access.Explanation);

        Phase = OperationPhase.Inside;
        Record("operation_entered", Plan.TargetBuildingId, access.Explanation);
        return Success(access.Explanation);
    }

    public OperationResult SecureObjective(CityWorld city, int minuteOfDay)
    {
        if (Phase != OperationPhase.Inside)
            return Reject("L'équipe n'est pas à l'intérieur de la cible.");
        if (!city.Objects.TryGetValue(Plan.ObjectiveId, out var objective))
            return Fail("L'objectif n'existe pas.");
        if (objective.LocationId != Plan.TargetBuildingId)
            return Fail("L'objectif n'est pas dans le bâtiment ciblé.");
        if (objective.Stolen)
            return Reject("L'objectif a déjà été pris.");

        objective.Stolen = true;
        objective.CarrierId = Plan.Id;
        Phase = OperationPhase.ObjectiveSecured;
        Record("objective_secured", objective.Id, $"Objectif sécurisé à {minuteOfDay / 60:00}:{minuteOfDay % 60:00}.");
        return Success("Objectif sécurisé.");
    }

    public OperationResult Extract(CityWorld city, int minuteOfDay)
    {
        if (Phase != OperationPhase.ObjectiveSecured)
            return Reject("L'objectif doit être sécurisé avant l'extraction.");
        if (!city.Buildings.ContainsKey(Plan.ExtractionBuildingId))
            return Fail("Le lieu d'extraction n'existe pas.");

        if (Plan.ExtractionMethod == ExtractionMethod.Vehicle &&
            !city.Vehicles.Values.Any(vehicle => Plan.ParticipantIds.Contains(vehicle.OwnerId) && vehicle.Available))
            return Fail("Aucun véhicule disponible pour l'extraction.");

        Phase = OperationPhase.Extraction;
        Record("extraction_started", Plan.ExtractionBuildingId, $"Extraction par {Plan.ExtractionMethod}.");
        Phase = OperationPhase.Completed;
        Record("operation_completed", Plan.Id, $"Opération terminée à {minuteOfDay / 60:00}:{minuteOfDay % 60:00}.");
        return Success("Équipe extraite avec l'objectif.");
    }

    private OperationResult Success(string description)
        => new(true, Phase, AlarmRaised, EvidenceCreated, description);

    private OperationResult Reject(string description)
        => new(false, Phase, AlarmRaised, EvidenceCreated, description);

    private OperationResult Fail(string description)
    {
        Phase = OperationPhase.Failed;
        Record("operation_failed", Plan.Id, description);
        return new(false, Phase, AlarmRaised, EvidenceCreated, description);
    }

    private void Record(string type, string targetId, string description)
        => _events.Add(new WorldEvent(++_sequence, Day, StartMinute, type, Plan.Id, targetId, description, true));
}
