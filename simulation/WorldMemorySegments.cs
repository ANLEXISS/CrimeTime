namespace CrimeTime.Simulation;

public enum WorldMemorySegmentResidency
{
    Hot,
    Cold,
    Pinned,
    Linked
}

public sealed record WorldMemorySegmentEventReference(
    long GlobalSequence,
    string EventId,
    int TotalMinute,
    string Type,
    string SourceNpcId,
    string? TargetNpcId,
    string? LocationId,
    string? ParentEventId,
    string? CausalChainId);

public sealed record WorldMemorySegmentLink(
    int FromWeekIndex,
    int ToWeekIndex,
    string Relation,
    string? FromEventId,
    string? ToEventId,
    string? CausalChainId);

public sealed record WorldMemorySegmentState(
    int WeekIndex,
    WorldMemorySegmentResidency Residency,
    StoredWorldEvent[] LoadedEvents,
    WorldMemorySegmentEventReference[] References,
    WorldMemorySegmentLink[] Links,
    string[] PinReasons);

public sealed record WorldMemorySegmentStoreState(
    int HotWindowWeeks,
    int CurrentWeekIndex,
    WorldMemorySegmentState[] Segments);

public sealed record WorldMemorySegmentView(
    int WeekIndex,
    int StartMinute,
    int EndMinute,
    WorldMemorySegmentResidency Residency,
    int EventCount,
    int LoadedEventCount,
    int ReferenceCount,
    int LinkCount,
    IReadOnlyList<string> PinReasons)
{
    public bool IsLoaded => Residency is WorldMemorySegmentResidency.Hot
        or WorldMemorySegmentResidency.Pinned
        or WorldMemorySegmentResidency.Linked;
}

/// <summary>
/// Maintains a temporal view of the world journal without changing the
/// authoritative event stream. The current week and the two previous weeks
/// are hot. Older weeks keep searchable references and links, while their
/// full payload can be released and loaded again on demand.
/// </summary>
public sealed class WorldMemorySegmentStore
{
    public const int MinutesPerWeek = 7 * 1440;

    private sealed class SegmentBucket
    {
        public SegmentBucket(int weekIndex) => WeekIndex = weekIndex;

        public int WeekIndex { get; }
        public WorldMemorySegmentResidency Residency { get; set; } = WorldMemorySegmentResidency.Hot;
        public List<StoredWorldEvent> LoadedEvents { get; } = new();
        public List<WorldMemorySegmentEventReference> References { get; } = new();
        public List<WorldMemorySegmentLink> Links { get; } = new();
        public HashSet<string> PinReasons { get; } = new(StringComparer.Ordinal);
    }

    private readonly Dictionary<int, SegmentBucket> _segments = new();
    private readonly Dictionary<string, int> _eventToWeek = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<int>> _causalChainToWeeks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<int>> _entityToWeeks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<int>> _locationToWeeks = new(StringComparer.Ordinal);
    private int _currentWeekIndex;

    public WorldMemorySegmentStore(int hotWindowWeeks = 3)
    {
        if (hotWindowWeeks < 1) throw new ArgumentOutOfRangeException(nameof(hotWindowWeeks));
        HotWindowWeeks = hotWindowWeeks;
    }

    public int HotWindowWeeks { get; }
    public int CurrentWeekIndex => _currentWeekIndex;
    public int HotSegmentCount => _segments.Values.Count(segment => segment.Residency == WorldMemorySegmentResidency.Hot);
    public int ColdSegmentCount => _segments.Values.Count(segment => segment.Residency == WorldMemorySegmentResidency.Cold);
    public int PinnedSegmentCount => _segments.Values.Count(segment => segment.Residency == WorldMemorySegmentResidency.Pinned);
    public int LoadedSegmentCount => _segments.Values.Count(segment => segment.Residency != WorldMemorySegmentResidency.Cold);
    public int LoadedEventCount => _segments.Values.Sum(segment => segment.LoadedEvents.Count);
    public int ArchivedEventCount => _segments.Values
        .Where(segment => segment.Residency == WorldMemorySegmentResidency.Cold)
        .Sum(segment => segment.References.Count);
    public long LinkedSegmentLoads { get; private set; }

    public IReadOnlyList<WorldMemorySegmentView> Segments
        => _segments.Values
            .OrderBy(segment => segment.WeekIndex)
            .Select(ToView)
            .ToArray();

    public void AdvanceTo(int totalMinute)
    {
        if (totalMinute < 0) throw new ArgumentOutOfRangeException(nameof(totalMinute));
        _currentWeekIndex = Math.Max(_currentWeekIndex, WeekIndexFor(totalMinute));
        RefreshResidency();
    }

    public void Record(StoredWorldEvent stored, int totalMinute)
    {
        if (totalMinute < 0) throw new ArgumentOutOfRangeException(nameof(totalMinute));
        AdvanceTo(totalMinute);
        int weekIndex = WeekIndexFor(totalMinute);
        SegmentBucket segment = GetOrCreate(weekIndex);
        WorldEvent worldEvent = NormalizeEvent(stored);
        string eventId = worldEvent.EventId;
        if (_eventToWeek.ContainsKey(eventId)) return;

        StoredWorldEvent normalized = new(stored.GlobalSequence, worldEvent);
        segment.LoadedEvents.Add(normalized);
        segment.References.Add(ToReference(normalized, totalMinute));
        _eventToWeek[eventId] = weekIndex;
        AddIndex(_causalChainToWeeks, worldEvent.CausalChainId, weekIndex);
        AddIndex(_entityToWeeks, worldEvent.SourceNpcId, weekIndex);
        AddIndex(_entityToWeeks, worldEvent.TargetNpcId, weekIndex);
        AddIndex(_locationToWeeks, worldEvent.LocationId, weekIndex);
        AddLinksFor(segment, normalized);
        RefreshResidency();
    }

    public bool TryGetLoadedEvent(string eventId, out StoredWorldEvent stored)
    {
        foreach (SegmentBucket segment in _segments.Values)
        {
            StoredWorldEvent? match = segment.LoadedEvents.FirstOrDefault(item => NormalizeEvent(item).EventId == eventId);
            if (match is not null)
            {
                stored = match;
                return true;
            }
        }

        stored = null!;
        return false;
    }

    public bool TryGetReference(string eventId, out WorldMemorySegmentEventReference reference)
    {
        foreach (SegmentBucket segment in _segments.Values)
        {
            WorldMemorySegmentEventReference? match = segment.References.FirstOrDefault(item => item.EventId == eventId);
            if (match is not null)
            {
                reference = match;
                return true;
            }
        }

        reference = null!;
        return false;
    }

    public IReadOnlyList<WorldMemorySegmentEventReference> FindByEntity(string entityId)
        => FindReferences(_entityToWeeks, entityId);

    public IReadOnlyList<WorldMemorySegmentEventReference> FindByLocation(string locationId)
        => FindReferences(_locationToWeeks, locationId);

    public IReadOnlyList<WorldMemorySegmentLink> Links
        => _segments.Values.SelectMany(segment => segment.Links).Distinct().ToArray();

    public bool PinEvent(string eventId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || !_eventToWeek.TryGetValue(eventId, out int weekIndex)) return false;
        SegmentBucket segment = GetOrCreate(weekIndex);
        segment.PinReasons.Add(reason);
        RefreshResidency();
        return true;
    }

    public int PinCausalChain(string causalChainId, string reason)
    {
        if (string.IsNullOrWhiteSpace(causalChainId) || string.IsNullOrWhiteSpace(reason)) return 0;
        int pinned = 0;
        IEnumerable<int> chainWeeks = _causalChainToWeeks.TryGetValue(causalChainId, out HashSet<int>? weeks)
            ? weeks
            : Array.Empty<int>();
        foreach (int weekIndex in chainWeeks)
        {
            SegmentBucket segment = GetOrCreate(weekIndex);
            if (segment.PinReasons.Add(reason)) pinned++;
        }
        RefreshResidency();
        return pinned;
    }

    public bool ReleasePin(int weekIndex, string reason)
    {
        if (!_segments.TryGetValue(weekIndex, out SegmentBucket? segment)) return false;
        bool removed = segment.PinReasons.Remove(reason);
        RefreshResidency();
        return removed;
    }

    /// <summary>
    /// Rehydrates one cold segment supplied by a disk/archive provider. The
    /// provider is deliberately outside this class so the simulation can use
    /// JSON, a database or a streamed file later without changing cognition.
    /// </summary>
    public bool LoadLinkedSegment(int weekIndex, IEnumerable<StoredWorldEvent> events)
    {
        if (!_segments.TryGetValue(weekIndex, out SegmentBucket? segment)) return false;
        StoredWorldEvent[] loaded = events.Select(item => new StoredWorldEvent(item.GlobalSequence, NormalizeEvent(item))).ToArray();
        if (loaded.Any(item => WeekIndexFor(item.Event.Day, item.Event.MinuteOfDay) != weekIndex))
            throw new InvalidDataException($"Un événement ne correspond pas au segment hebdomadaire {weekIndex}.");

        segment.LoadedEvents.Clear();
        segment.LoadedEvents.AddRange(loaded);
        segment.Residency = segment.PinReasons.Count > 0
            ? WorldMemorySegmentResidency.Pinned
            : WorldMemorySegmentResidency.Linked;
        LinkedSegmentLoads++;
        return true;
    }

    public bool ReleaseLinkedSegment(int weekIndex)
    {
        if (!_segments.TryGetValue(weekIndex, out SegmentBucket? segment)
            || segment.Residency != WorldMemorySegmentResidency.Linked)
            return false;
        segment.LoadedEvents.Clear();
        segment.Residency = WorldMemorySegmentResidency.Cold;
        return true;
    }

    public WorldMemorySegmentStoreState CaptureState()
        => new(
            HotWindowWeeks,
            _currentWeekIndex,
            _segments.Values
                .OrderBy(segment => segment.WeekIndex)
                .Select(segment => new WorldMemorySegmentState(
                    segment.WeekIndex,
                    segment.Residency,
                    segment.LoadedEvents.ToArray(),
                    segment.References.ToArray(),
                    segment.Links.ToArray(),
                    segment.PinReasons.OrderBy(reason => reason, StringComparer.Ordinal).ToArray()))
                .ToArray());

    public void Restore(WorldMemorySegmentStoreState state)
    {
        if (state.HotWindowWeeks != HotWindowWeeks) throw new InvalidDataException("La fenêtre mémoire hebdomadaire ne correspond pas.");
        _segments.Clear();
        _eventToWeek.Clear();
        _causalChainToWeeks.Clear();
        _entityToWeeks.Clear();
        _locationToWeeks.Clear();
        _currentWeekIndex = state.CurrentWeekIndex;
        foreach (WorldMemorySegmentState saved in state.Segments)
        {
            SegmentBucket segment = GetOrCreate(saved.WeekIndex);
            segment.Residency = saved.Residency;
            segment.LoadedEvents.AddRange(saved.LoadedEvents.Select(item => new StoredWorldEvent(item.GlobalSequence, NormalizeEvent(item))));
            segment.References.AddRange(saved.References);
            segment.Links.AddRange(saved.Links);
            foreach (string reason in saved.PinReasons) segment.PinReasons.Add(reason);
            foreach (WorldMemorySegmentEventReference reference in saved.References)
            {
                _eventToWeek[reference.EventId] = saved.WeekIndex;
                AddIndex(_causalChainToWeeks, reference.CausalChainId, saved.WeekIndex);
                AddIndex(_entityToWeeks, reference.SourceNpcId, saved.WeekIndex);
                AddIndex(_entityToWeeks, reference.TargetNpcId, saved.WeekIndex);
                AddIndex(_locationToWeeks, reference.LocationId, saved.WeekIndex);
            }
        }
        LinkedSegmentLoads = 0;
        RefreshResidency();
    }

    public void Rebuild(IEnumerable<StoredWorldEvent> events, int totalMinute)
    {
        _segments.Clear();
        _eventToWeek.Clear();
        _causalChainToWeeks.Clear();
        _entityToWeeks.Clear();
        _locationToWeeks.Clear();
        _currentWeekIndex = 0;
        foreach (StoredWorldEvent stored in events.OrderBy(item => item.GlobalSequence))
        {
            int minute = Math.Max(0, (stored.Event.Day - 1) * 1440 + stored.Event.MinuteOfDay);
            Record(stored, minute);
        }
        AdvanceTo(totalMinute);
    }

    public static int WeekIndexFor(int totalMinute)
    {
        if (totalMinute < 0) throw new ArgumentOutOfRangeException(nameof(totalMinute));
        return totalMinute / MinutesPerWeek;
    }

    private static int WeekIndexFor(int day, int minuteOfDay)
        => WeekIndexFor(Math.Max(0, (day - 1) * 1440 + minuteOfDay));

    private SegmentBucket GetOrCreate(int weekIndex)
        => _segments.TryGetValue(weekIndex, out SegmentBucket? segment)
            ? segment
            : (_segments[weekIndex] = new SegmentBucket(weekIndex));

    private void RefreshResidency()
    {
        int firstHotWeek = Math.Max(0, _currentWeekIndex - HotWindowWeeks + 1);
        foreach (SegmentBucket segment in _segments.Values)
        {
            if (segment.PinReasons.Count > 0)
            {
                segment.Residency = WorldMemorySegmentResidency.Pinned;
                continue;
            }

            if (segment.Residency == WorldMemorySegmentResidency.Linked && segment.WeekIndex >= firstHotWeek)
                segment.Residency = WorldMemorySegmentResidency.Hot;
            else if (segment.WeekIndex >= firstHotWeek)
                segment.Residency = WorldMemorySegmentResidency.Hot;
            else
            {
                segment.Residency = WorldMemorySegmentResidency.Cold;
                segment.LoadedEvents.Clear();
            }
        }
    }

    private void AddLinksFor(SegmentBucket segment, StoredWorldEvent stored)
    {
        WorldEvent worldEvent = NormalizeEvent(stored);
        if (worldEvent.ParentEventId is not null && _eventToWeek.TryGetValue(worldEvent.ParentEventId, out int parentWeek) && parentWeek != segment.WeekIndex)
            AddLink(segment, new WorldMemorySegmentLink(segment.WeekIndex, parentWeek, "parent", worldEvent.EventId, worldEvent.ParentEventId, worldEvent.CausalChainId));

        if (worldEvent.CausalChainId is not null && _causalChainToWeeks.TryGetValue(worldEvent.CausalChainId, out HashSet<int>? chainWeeks))
            foreach (int chainWeek in chainWeeks.Where(week => week != segment.WeekIndex))
                AddLink(segment, new WorldMemorySegmentLink(segment.WeekIndex, chainWeek, "causal-chain", worldEvent.EventId, null, worldEvent.CausalChainId));
    }

    private static void AddLink(SegmentBucket segment, WorldMemorySegmentLink link)
    {
        if (!segment.Links.Contains(link)) segment.Links.Add(link);
    }

    private IReadOnlyList<WorldMemorySegmentEventReference> FindReferences(Dictionary<string, HashSet<int>> index, string key)
    {
        if (!index.TryGetValue(key, out HashSet<int>? weeks)) return Array.Empty<WorldMemorySegmentEventReference>();
        return weeks.SelectMany(week => _segments[week].References).Where(reference =>
                reference.SourceNpcId == key || reference.TargetNpcId == key || reference.LocationId == key)
            .OrderBy(reference => reference.GlobalSequence)
            .ToArray();
    }

    private static WorldEvent NormalizeEvent(StoredWorldEvent stored)
    {
        string eventId = stored.Event.EventId;
        if (string.IsNullOrWhiteSpace(eventId)) eventId = stored.EventId;
        return stored.Event with
        {
            EventId = eventId,
            CausalChainId = stored.Event.CausalChainId ?? eventId
        };
    }

    private static WorldMemorySegmentEventReference ToReference(StoredWorldEvent stored, int totalMinute)
    {
        WorldEvent worldEvent = NormalizeEvent(stored);
        return new WorldMemorySegmentEventReference(
            stored.GlobalSequence,
            worldEvent.EventId,
            totalMinute,
            worldEvent.Type,
            worldEvent.SourceNpcId,
            worldEvent.TargetNpcId,
            worldEvent.LocationId,
            worldEvent.ParentEventId,
            worldEvent.CausalChainId);
    }

    private static void AddIndex(Dictionary<string, HashSet<int>> index, string? key, int weekIndex)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        if (!index.TryGetValue(key, out HashSet<int>? weeks)) index[key] = weeks = new HashSet<int>();
        weeks.Add(weekIndex);
    }

    private static WorldMemorySegmentView ToView(SegmentBucket segment)
        => new(
            segment.WeekIndex,
            segment.WeekIndex * MinutesPerWeek,
            ((segment.WeekIndex + 1) * MinutesPerWeek) - 1,
            segment.Residency,
            segment.References.Count,
            segment.LoadedEvents.Count,
            segment.References.Count,
            segment.Links.Count,
            segment.PinReasons.OrderBy(reason => reason, StringComparer.Ordinal).ToArray());
}
