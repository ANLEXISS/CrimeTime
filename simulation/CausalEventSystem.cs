namespace CrimeTime.Simulation;

public enum CausalActorReference
{
    System,
    EventSource,
    EventTarget
}

public sealed record CausalRule(
    string TriggerType,
    int DelayMinutes,
    string ConsequenceType,
    CausalActorReference SourceReference,
    CausalActorReference TargetReference,
    string Description,
    bool PublicInformation);

public sealed record ScheduledCausalEvent(
    string Id,
    int ExecuteAtMinute,
    string ParentEventId,
    string CausalChainId,
    string Type,
    string SourceNpcId,
    string? TargetNpcId,
    string Description,
    bool PublicInformation,
    string? LocationId);

/// <summary>
/// Turns published facts into delayed consequences. It is intentionally
/// independent from absence, economy, police and social systems: those systems
/// publish facts, while this component handles timing, ancestry and deduplication.
/// </summary>
public sealed class CausalEventSystem
{
    private readonly Dictionary<string, CausalRule> _rules;

    private readonly HashSet<string> _observedEventIds = new(StringComparer.Ordinal);
    private readonly List<ScheduledCausalEvent> _pending = new();
    private long _eventSequence;
    private long _scheduleSequence;

    public CausalEventSystem(IReadOnlyDictionary<string, CausalRule>? rules = null)
    {
        _rules = rules is null
            ? new Dictionary<string, CausalRule>(DefaultRules(), StringComparer.Ordinal)
            : new Dictionary<string, CausalRule>(rules, StringComparer.Ordinal);
    }

    public IReadOnlyDictionary<string, CausalRule> Rules => _rules;
    public IReadOnlyList<ScheduledCausalEvent> Pending => _pending;
    public List<WorldEvent> Events { get; } = new();
    public IReadOnlyCollection<string> ObservedEventIds => _observedEventIds;
    public long EventSequence => _eventSequence;
    public long ScheduleSequence => _scheduleSequence;

    public static IReadOnlyDictionary<string, CausalRule> DefaultRules()
        => new Dictionary<string, CausalRule>(StringComparer.Ordinal)
        {
            ["food_shortage"] = new("food_shortage", 60, "economic_stress", CausalActorReference.EventSource, CausalActorReference.EventSource,
                "La pénurie commence à peser sur la situation personnelle.", false),
            ["rent_missed"] = new("rent_missed", 1440, "rent_notice_due", CausalActorReference.System, CausalActorReference.EventSource,
                "Un rappel de loyer devient exigible si l'arriéré persiste.", false),
            ["traffic_accident"] = new("traffic_accident", 2, "emergency_dispatch_requested", CausalActorReference.System, CausalActorReference.EventSource,
                "Un accident non résolu déclenche une demande de secours.", true),
            ["pickpocket_attempt"] = new("pickpocket_attempt", 1, "victim_alerted", CausalActorReference.System, CausalActorReference.EventTarget,
                "La victime prend conscience d'une menace possible dans son environnement.", false),
            ["territory_attack"] = new("territory_attack", 30, "territory_heat_increased", CausalActorReference.EventSource, CausalActorReference.EventTarget,
                "L'affrontement augmente la pression sur le secteur criminel.", false)
        };

    public void Observe(WorldEvent worldEvent, int now)
    {
        string observationKey = string.IsNullOrWhiteSpace(worldEvent.EventId)
            ? $"{worldEvent.Day}:{worldEvent.MinuteOfDay}:{worldEvent.Type}:{worldEvent.SourceNpcId}:{worldEvent.TargetNpcId}:{worldEvent.Description}"
            : worldEvent.EventId;
        if (!_observedEventIds.Add(observationKey)) return;
        if (!_rules.TryGetValue(worldEvent.Type, out CausalRule? rule)) return;

        string parentEventId = string.IsNullOrWhiteSpace(worldEvent.EventId) ? observationKey : worldEvent.EventId;
        string chainId = worldEvent.CausalChainId ?? parentEventId;
        _pending.Add(new ScheduledCausalEvent(
            $"causal-{++_scheduleSequence}",
            now + Math.Max(0, rule.DelayMinutes),
            parentEventId,
            chainId,
            rule.ConsequenceType,
            ActorFor(rule.SourceReference, worldEvent),
            TargetFor(rule.TargetReference, worldEvent),
            rule.Description,
            rule.PublicInformation,
            worldEvent.LocationId));
    }

    public IReadOnlyList<WorldEvent> Advance(WorldClock clock)
    {
        ScheduledCausalEvent[] due = _pending
            .Where(item => item.ExecuteAtMinute <= clock.TotalMinutes)
            .OrderBy(item => item.ExecuteAtMinute)
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .ToArray();
        if (due.Length == 0) return Array.Empty<WorldEvent>();

        foreach (ScheduledCausalEvent scheduled in due) _pending.Remove(scheduled);
        List<WorldEvent> generated = new();
        foreach (ScheduledCausalEvent scheduled in due)
        {
            WorldEvent worldEvent = new(++_eventSequence, clock.Day, clock.MinuteOfDay, scheduled.Type, scheduled.SourceNpcId,
                scheduled.TargetNpcId, scheduled.Description, scheduled.PublicInformation)
            {
                EventId = scheduled.Id,
                LocationId = scheduled.LocationId,
                ParentEventId = scheduled.ParentEventId,
                CausalChainId = scheduled.CausalChainId
            };
            generated.Add(worldEvent);
        }
        Events.AddRange(generated);
        return generated;
    }

    public void Restore(
        IEnumerable<ScheduledCausalEvent> pending,
        IEnumerable<WorldEvent> events,
        IEnumerable<string> observedEventIds,
        long eventSequence,
        long scheduleSequence)
    {
        _pending.Clear();
        _pending.AddRange(pending);
        Events.Clear();
        Events.AddRange(events);
        _observedEventIds.Clear();
        foreach (string eventId in observedEventIds) _observedEventIds.Add(eventId);
        _eventSequence = eventSequence;
        _scheduleSequence = scheduleSequence;
    }

    private static string ActorFor(CausalActorReference reference, WorldEvent worldEvent)
        => reference switch
        {
            CausalActorReference.EventSource => worldEvent.SourceNpcId,
            CausalActorReference.EventTarget => worldEvent.TargetNpcId ?? "causality-system",
            _ => "causality-system"
        };

    private static string? TargetFor(CausalActorReference reference, WorldEvent worldEvent)
        => reference switch
        {
            CausalActorReference.EventSource => worldEvent.SourceNpcId,
            CausalActorReference.EventTarget => worldEvent.TargetNpcId,
            _ => null
        };
}
