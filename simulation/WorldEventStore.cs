namespace CrimeTime.Simulation;

public sealed record StoredWorldEvent(long GlobalSequence, WorldEvent Event)
{
    public string EventId => $"event-{GlobalSequence}";
}

public sealed class WorldEventStore
{
    private long _sequence;
    private readonly List<StoredWorldEvent> _events = new();

    public IReadOnlyList<StoredWorldEvent> Events => _events;

    public StoredWorldEvent Publish(WorldEvent worldEvent)
    {
        long sequence = ++_sequence;
        var stored = new StoredWorldEvent(sequence, worldEvent);
        _events.Add(stored);
        return new StoredWorldEvent(sequence, NormalizeForRuntime(stored));
    }

    public IEnumerable<StoredWorldEvent> Since(long globalSequence)
        => _events.Where(item => item.GlobalSequence > globalSequence);

    public IEnumerable<StoredWorldEvent> ForTarget(string targetId)
        => _events.Where(item => item.Event.TargetNpcId == targetId);

    public void Restore(IEnumerable<StoredWorldEvent> events)
    {
        _events.Clear();
        _events.AddRange(events.OrderBy(item => item.GlobalSequence));
        _sequence = _events.Select(item => item.GlobalSequence).DefaultIfEmpty().Max();
    }

    private static WorldEvent NormalizeForRuntime(StoredWorldEvent stored)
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

public sealed record NpcMemory(
    long MemoryId,
    string NpcId,
    WorldEvent Event,
    int LearnedAtMinute,
    float Reliability,
    string SourceReason);

public sealed record NpcKnowledgeArchiveSummary(
    string NpcId,
    int ArchivedMemories,
    int ArchivedFlowObservations,
    int ArchivedPaidInformation,
    int LastArchivedMinute);

public sealed class NpcKnowledgeSystem
{
    private readonly Dictionary<string, List<NpcMemory>> _memories = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NpcKnowledgeArchiveSummary> _archives = new(StringComparer.Ordinal);
    private long _memorySequence;
    private int _lastDecayMinute = int.MinValue;

    public int DecayIntervalMinutes { get; set; } = 60;
    public int ActiveMemoryCount => _memories.Values.Sum(memories => memories.Count);
    public int ArchivedMemoryCount => _archives.Values.Sum(summary => summary.ArchivedMemories);
    public IReadOnlyCollection<NpcKnowledgeArchiveSummary> ArchiveSummaries => _archives.Values;

    public IReadOnlyList<NpcMemory> For(string npcId)
        => _memories.TryGetValue(npcId, out List<NpcMemory>? memories) ? memories : Array.Empty<NpcMemory>();

    public IEnumerable<NpcMemory> ForAll()
        => _memories.Values.SelectMany(memories => memories);

    public NpcKnowledgeArchiveSummary SummaryFor(string npcId)
        => _archives.TryGetValue(npcId, out NpcKnowledgeArchiveSummary? summary)
            ? summary
            : new NpcKnowledgeArchiveSummary(npcId, 0, 0, 0, 0);

    public bool Knows(string npcId, string eventType, string? targetId)
        => For(npcId).Any(memory => memory.Event.Type == eventType && memory.Event.TargetNpcId == targetId && memory.Reliability > 0.1f);

    public void Propagate(CityWorld city, WorldEvent worldEvent, int now)
    {
        foreach (Resident resident in city.Residents.Values)
        {
            if (!CanReceive(city, resident, worldEvent)) continue;
            Learn(resident.Id, worldEvent, now, ReliabilityFor(worldEvent), ReasonFor(worldEvent));
        }
    }

    public void Learn(string npcId, WorldEvent worldEvent, int now, float reliability, string reason)
        => Add(npcId, worldEvent, now, reliability, reason);

    public void Decay(int now)
    {
        if (_lastDecayMinute != int.MinValue && now >= _lastDecayMinute && now - _lastDecayMinute < DecayIntervalMinutes) return;
        _lastDecayMinute = now;
        foreach (List<NpcMemory> memories in _memories.Values)
            for (int index = 0; index < memories.Count; index++)
            {
                NpcMemory memory = memories[index];
                float reliability = Math.Clamp(memory.Reliability - Math.Max(0, now - memory.LearnedAtMinute) * 0.002f, 0f, 1f);
                memories[index] = memory with { Reliability = reliability };
            }
    }

    /// <summary>
    /// Removes only old or redundant observations. Recent memories and
    /// long-lived facts remain available to the simulation; archived counts
    /// preserve their aggregate signal for cognition.
    /// </summary>
    public int Compact(int now, int retentionMinutes = 2 * 1440, int maxFlowMemoriesPerNpc = 24, int maxRecentMemoriesPerNpc = 128)
    {
        if (retentionMinutes < 0 || maxFlowMemoriesPerNpc <= 0 || maxRecentMemoriesPerNpc <= 0)
            throw new ArgumentOutOfRangeException(nameof(retentionMinutes));

        int removed = 0;
        foreach (KeyValuePair<string, List<NpcMemory>> entry in _memories.ToArray())
        {
            List<NpcMemory> memories = entry.Value;
            HashSet<long> removeIds = new();
            NpcMemory[] flow = memories
                .Where(IsFlowMemory)
                .OrderByDescending(memory => memory.LearnedAtMinute)
                .ThenByDescending(memory => memory.MemoryId)
                .ToArray();
            foreach (NpcMemory memory in flow.Skip(maxFlowMemoriesPerNpc)) removeIds.Add(memory.MemoryId);

            foreach (NpcMemory memory in memories)
            {
                bool old = now - memory.LearnedAtMinute > retentionMinutes;
                bool lowReliability = memory.Reliability <= 0.1f;
                if ((old || lowReliability) && !IsLongLivedFact(memory.Event)) removeIds.Add(memory.MemoryId);
            }

            NpcMemory[] recent = memories
                .Where(memory => !removeIds.Contains(memory.MemoryId) && !IsLongLivedFact(memory.Event))
                .OrderByDescending(memory => memory.LearnedAtMinute)
                .ThenByDescending(memory => memory.MemoryId)
                .ToArray();
            foreach (NpcMemory memory in recent.Skip(maxRecentMemoriesPerNpc)) removeIds.Add(memory.MemoryId);

            if (removeIds.Count == 0) continue;
            foreach (NpcMemory memory in memories.Where(memory => removeIds.Contains(memory.MemoryId))) Archive(memory, now);
            memories.RemoveAll(memory => removeIds.Contains(memory.MemoryId));
            removed += removeIds.Count;
        }
        return removed;
    }

    public void Restore(IEnumerable<NpcMemory> memories)
        => Restore(memories, Array.Empty<NpcKnowledgeArchiveSummary>());

    public void Restore(IEnumerable<NpcMemory> memories, IEnumerable<NpcKnowledgeArchiveSummary> archives)
    {
        NpcMemory[] restored = memories.ToArray();
        _memories.Clear();
        _archives.Clear();
        foreach (NpcMemory memory in restored)
        {
            if (!_memories.TryGetValue(memory.NpcId, out List<NpcMemory>? npcMemories))
                _memories[memory.NpcId] = npcMemories = new List<NpcMemory>();
            npcMemories.Add(memory);
        }
        _memorySequence = restored.Select(memory => memory.MemoryId).DefaultIfEmpty().Max();
        foreach (NpcKnowledgeArchiveSummary archive in archives)
            _archives[archive.NpcId] = archive;
        _lastDecayMinute = int.MinValue;
    }

    private void Add(string npcId, WorldEvent worldEvent, int now, float reliability, string reason)
    {
        List<NpcMemory> memories = _memories.TryGetValue(npcId, out List<NpcMemory>? existing)
            ? existing
            : (_memories[npcId] = new List<NpcMemory>());
        if (memories.Any(memory => memory.Event.Type == worldEvent.Type
            && memory.Event.SourceNpcId == worldEvent.SourceNpcId
            && memory.Event.TargetNpcId == worldEvent.TargetNpcId
            && memory.Event.LocationId == worldEvent.LocationId
            && memory.Event.MinuteOfDay == worldEvent.MinuteOfDay)) return;
        memories.Add(new NpcMemory(++_memorySequence, npcId, worldEvent, now, reliability, reason));
    }

    private void Archive(NpcMemory memory, int now)
    {
        NpcKnowledgeArchiveSummary current = SummaryFor(memory.NpcId);
        _archives[memory.NpcId] = current with
        {
            ArchivedMemories = current.ArchivedMemories + 1,
            ArchivedFlowObservations = current.ArchivedFlowObservations + (IsFlowMemory(memory) ? 1 : 0),
            ArchivedPaidInformation = current.ArchivedPaidInformation + (memory.Event.Type == "paid_information" ? 1 : 0),
            LastArchivedMinute = Math.Max(current.LastArchivedMinute, Math.Max(now, memory.LearnedAtMinute))
        };
    }

    private static bool IsFlowMemory(NpcMemory memory)
        => memory.Event.Type is "person_arrived_location" or "person_left_location";

    private static bool IsLongLivedFact(WorldEvent worldEvent)
        => worldEvent.Type is "absence_detected"
            or "incident_reported"
            or "police_requested"
            or "npc_intent_RequestWelfareCheck"
            or "paid_information"
            or "employment_ended";

    private static bool CanReceive(CityWorld city, Resident resident, WorldEvent worldEvent)
    {
        if (worldEvent.PublicInformation) return true;
        if (worldEvent.Type == "paid_information") return worldEvent.SourceNpcId == resident.Id;
        if (worldEvent.SourceNpcId == resident.Id || worldEvent.TargetNpcId == resident.Id) return true;
        if (worldEvent.Type is "person_arrived_location" or "person_left_location"
            && worldEvent.LocationId is not null
            && worldEvent.SourceNpcId != resident.Id
            && resident.CurrentLocationId == worldEvent.LocationId)
            return true;
        if (worldEvent.Type == "absence_detected" && worldEvent.TargetNpcId is not null && city.Residents.TryGetValue(worldEvent.TargetNpcId, out Resident? absent))
        {
            if (absent.WorkplaceBuildingId == resident.WorkplaceBuildingId) return true;
            if (absent.EmployerOrganizationId is not null && city.Organizations.TryGetValue(absent.EmployerOrganizationId, out Organization? organization) && organization.ManagerResidentId == resident.Id) return true;
        }
        return false;
    }

    private static float ReliabilityFor(WorldEvent worldEvent)
        => worldEvent.Type switch
        {
            "absence_detected" => 0.85f,
            "npc_intent_AttemptContact" => 0.9f,
            "npc_intent_RequestWelfareCheck" => 0.95f,
            "person_arrived_location" or "person_left_location" => 0.55f,
            "paid_information" => 0.75f,
            _ => 0.7f
        };

    private static string ReasonFor(WorldEvent worldEvent)
        => worldEvent.PublicInformation ? "information publique"
            : worldEvent.Type is "person_arrived_location" or "person_left_location" ? "observation du flux"
            : worldEvent.Type == "absence_detected" ? "observation professionnelle" : "source directe";
}
