namespace CrimeTime.Simulation;

public enum NpcActionKind
{
    Wait,
    CallPerson,
    OccupyLocation,
    Investigate,
    ReportAbsence
}

public enum ActionResolution
{
    Accepted,
    Delayed,
    Refused,
    Transformed
}

public sealed record ProposedAction(
    NpcActionKind Kind,
    string? TargetNpcId = null,
    string? TargetLocationId = null,
    string Reason = "");

public sealed record WorldEvent(
    long Sequence,
    int Day,
    int MinuteOfDay,
    string Type,
    string SourceNpcId,
    string? TargetNpcId,
    string Description,
    bool PublicInformation = true)
{
    public string? LocationId { get; init; }
    public string EventId { get; init; } = string.Empty;
    public string? ParentEventId { get; init; }
    public string? CausalChainId { get; init; }
    /// <summary>
    /// Identifies an event that came from an intention proposed by an agent.
    /// The proposal is only a fact in the event stream; it is not a state
    /// mutation. World rules decide later whether it has an effect.
    /// </summary>
    public string? ActionType { get; init; }
    public IReadOnlyDictionary<string, string> ActionParameters { get; init; }
        = new Dictionary<string, string>(StringComparer.Ordinal);
    public string? ObservationSignature { get; init; }
}

public sealed record DecisionResult(
    ProposedAction Action,
    IReadOnlyDictionary<NpcActionKind, double> Scores,
    double Confidence,
    string Justification,
    int CreatedAtMinute,
    int ValidUntilMinute,
    string ContextSignature);

public sealed record ConflictResult(
    ActionResolution Resolution,
    ProposedAction Action,
    string Explanation);
