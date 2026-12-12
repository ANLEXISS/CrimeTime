namespace CrimeTime.Simulation;

/// <summary>
/// Converts changes of resident location into local, observable world events.
/// The system deliberately does not decide what an NPC does; it only exposes the
/// movement facts that nearby residents may perceive.
/// </summary>
public sealed class CityFlowSystem
{
    private readonly Dictionary<string, string?> _lastLocations = new(StringComparer.Ordinal);
    private long _eventSequence;

    public IReadOnlyDictionary<string, string?> LastLocations => _lastLocations;
    public List<WorldEvent> Events { get; } = new();
    public long EventSequence => _eventSequence;

    public IReadOnlyDictionary<string, int> OccupancyCounts(CityWorld city)
        => city.Residents.Values
            .Where(resident => resident.CurrentLocationId is not null)
            .GroupBy(resident => resident.CurrentLocationId!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

    public IReadOnlyList<string> OccupantsAt(CityWorld city, string locationId)
        => city.Residents.Values
            .Where(resident => string.Equals(resident.CurrentLocationId, locationId, StringComparison.Ordinal))
            .Select(resident => resident.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

    public void Initialize(CityWorld city)
    {
        _lastLocations.Clear();
        foreach (Resident resident in city.Residents.Values)
            _lastLocations[resident.Id] = resident.CurrentLocationId;
        Events.Clear();
        _eventSequence = 0;
    }

    public IReadOnlyList<WorldEvent> Tick(CityWorld city, WorldClock clock)
    {
        if (_lastLocations.Count == 0) Initialize(city);

        List<WorldEvent> newEvents = new();
        foreach (Resident resident in city.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            _lastLocations.TryGetValue(resident.Id, out string? previousLocation);
            string? currentLocation = resident.CurrentLocationId;
            if (string.Equals(previousLocation, currentLocation, StringComparison.Ordinal)) continue;

            if (previousLocation is not null)
                newEvents.Add(Record(clock, "person_left_location", resident.Id, previousLocation,
                    $"{resident.Name} quitte {previousLocation}.", previousLocation));
            if (currentLocation is not null)
                newEvents.Add(Record(clock, "person_arrived_location", resident.Id, null,
                    $"{resident.Name} arrive à {currentLocation}.", currentLocation));

            _lastLocations[resident.Id] = currentLocation;
        }

        Events.AddRange(newEvents);
        return newEvents;
    }

    public void Restore(IEnumerable<KeyValuePair<string, string?>> lastLocations, IEnumerable<WorldEvent> events, long eventSequence)
    {
        _lastLocations.Clear();
        foreach (KeyValuePair<string, string?> item in lastLocations)
            _lastLocations[item.Key] = item.Value;
        Events.Clear();
        Events.AddRange(events);
        _eventSequence = eventSequence;
    }

    private WorldEvent Record(WorldClock clock, string type, string sourceId, string? targetId, string description, string locationId)
        => new(++_eventSequence, clock.Day, clock.MinuteOfDay, type, sourceId, targetId, description, false)
        {
            LocationId = locationId
        };
}
