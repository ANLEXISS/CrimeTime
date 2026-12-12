namespace CrimeTime.Simulation;

public sealed record WorldCausalChainTrace(
    string ChainId,
    IReadOnlyList<StoredWorldEvent> Events,
    IReadOnlyList<StoredWorldEvent> TerminalEvents,
    IReadOnlyList<ScheduledCausalEvent> PendingCauses,
    IReadOnlyList<InstitutionRequest> OpenInstitutionRequests)
{
    public bool IsSettled => PendingCauses.Count == 0 && OpenInstitutionRequests.Count == 0;
    public int FirstMinute => Events.Count == 0 ? 0 : Events.Min(item => AbsoluteMinute(item.Event));
    public int LastMinute => Events.Count == 0 ? 0 : Events.Max(item => AbsoluteMinute(item.Event));

    private static int AbsoluteMinute(WorldEvent worldEvent)
        => Math.Max(0, (worldEvent.Day - 1) * 1440 + worldEvent.MinuteOfDay);
}

/// <summary>
/// Indexes the authoritative event stream by causal chain and parent event.
/// It does not decide consequences; it makes the complete path observable,
/// including delayed causes and still-open institutional work.
/// </summary>
public sealed class WorldCausalLedger
{
    private readonly Dictionary<string, StoredWorldEvent> _eventsById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<StoredWorldEvent>> _eventsByChain = new(StringComparer.Ordinal);

    public int EventCount => _eventsById.Count;
    public int ChainCount => _eventsByChain.Count;
    public IReadOnlyCollection<string> ChainIds => _eventsByChain.Keys;

    public void Record(StoredWorldEvent stored)
    {
        WorldEvent worldEvent = Normalize(stored);
        string eventId = worldEvent.EventId;
        if (_eventsById.ContainsKey(eventId)) return;

        StoredWorldEvent normalized = new(stored.GlobalSequence, worldEvent);
        _eventsById[eventId] = normalized;
        string chainId = worldEvent.CausalChainId ?? eventId;
        if (!_eventsByChain.TryGetValue(chainId, out List<StoredWorldEvent>? chain))
            _eventsByChain[chainId] = chain = new List<StoredWorldEvent>();
        chain.Add(normalized);
        chain.Sort((left, right) => left.GlobalSequence.CompareTo(right.GlobalSequence));
    }

    public void Rebuild(IEnumerable<StoredWorldEvent> events)
    {
        _eventsById.Clear();
        _eventsByChain.Clear();
        foreach (StoredWorldEvent stored in events.OrderBy(item => item.GlobalSequence)) Record(stored);
    }

    public bool TryGet(string eventId, out StoredWorldEvent stored)
        => _eventsById.TryGetValue(eventId, out stored!);

    public string? ChainForEvent(string eventId)
        => _eventsById.TryGetValue(eventId, out StoredWorldEvent? stored)
            ? stored.Event.CausalChainId ?? stored.Event.EventId
            : _eventsByChain.ContainsKey(eventId) ? eventId : null;

    public WorldCausalChainTrace Trace(
        string eventOrChainId,
        IEnumerable<ScheduledCausalEvent> pendingCauses,
        IEnumerable<InstitutionRequest> institutionRequests)
    {
        string? chainId = ChainForEvent(eventOrChainId);
        if (chainId is null)
            return new WorldCausalChainTrace(eventOrChainId, Array.Empty<StoredWorldEvent>(), Array.Empty<StoredWorldEvent>(), Array.Empty<ScheduledCausalEvent>(), Array.Empty<InstitutionRequest>());

        StoredWorldEvent[] events = _eventsByChain[chainId].OrderBy(item => item.GlobalSequence).ToArray();
        HashSet<string> parentIds = events
            .Select(item => item.Event.ParentEventId)
            .Where(parentId => !string.IsNullOrWhiteSpace(parentId))
            .Cast<string>()
            .ToHashSet(StringComparer.Ordinal);
        StoredWorldEvent[] terminal = events.Where(item => !parentIds.Contains(item.Event.EventId)).ToArray();
        ScheduledCausalEvent[] pending = pendingCauses.Where(item => item.CausalChainId == chainId).OrderBy(item => item.ExecuteAtMinute).ToArray();
        InstitutionRequest[] openRequests = institutionRequests
            .Where(item => item.CausalChainId == chainId && item.State is not InstitutionRequestState.Resolved and not InstitutionRequestState.Cancelled)
            .OrderBy(item => item.ReportedAtMinute)
            .ToArray();
        return new WorldCausalChainTrace(chainId, events, terminal, pending, openRequests);
    }

    private static WorldEvent Normalize(StoredWorldEvent stored)
    {
        string eventId = stored.Event.EventId;
        if (string.IsNullOrWhiteSpace(eventId)) eventId = stored.EventId;
        return stored.Event with
        {
            EventId = eventId,
            CausalChainId = stored.Event.CausalChainId ?? eventId
        };
    }
}
