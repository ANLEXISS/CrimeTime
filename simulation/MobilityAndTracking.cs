namespace CrimeTime.Simulation;

public sealed class RoadSegment
{
    public RoadSegment(string id, string from, string to, int baseTravelMinutes)
    {
        Id = id;
        From = from;
        To = to;
        BaseTravelMinutes = baseTravelMinutes;
    }

    public string Id { get; }
    public string From { get; }
    public string To { get; }
    public int BaseTravelMinutes { get; }
    public int SpeedLimitKmh { get; set; } = 50;
    public float TrafficDensity { get; set; }
    public bool Closed { get; set; }
    public int CurrentTravelMinutes => Closed ? int.MaxValue : Math.Max(1, (int)MathF.Ceiling(BaseTravelMinutes * (1f + TrafficDensity * 2f)));
}

public sealed record RoutePlan(IReadOnlyList<string> Locations, IReadOnlyList<string> Segments, int EstimatedMinutes);

public sealed class RoadNetwork
{
    public Dictionary<string, RoadSegment> Segments { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, TrafficSign> TrafficSigns { get; } = new(StringComparer.Ordinal);

    public void Clear()
    {
        Segments.Clear();
        TrafficSigns.Clear();
    }

    public void AddBidirectional(string id, string from, string to, int baseTravelMinutes)
    {
        Segments.Add(id + ":a", new RoadSegment(id + ":a", from, to, baseTravelMinutes));
        Segments.Add(id + ":b", new RoadSegment(id + ":b", to, from, baseTravelMinutes));
    }

    public void AddTrafficSign(TrafficSign sign)
    {
        if (!Segments.ContainsKey(sign.RoadSegmentId)) throw new ArgumentException($"Segment routier inconnu : {sign.RoadSegmentId}.", nameof(sign));
        TrafficSigns.Add(sign.Id, sign);
    }

    public RoutePlan? FindRoute(string from, string to)
    {
        var distances = new Dictionary<string, int>(StringComparer.Ordinal) { [from] = 0 };
        var previous = new Dictionary<string, (string Location, string Segment)>(StringComparer.Ordinal);
        var pending = new HashSet<string>(new[] { from }, StringComparer.Ordinal);
        while (pending.Count > 0)
        {
            string current = pending.OrderBy(location => distances[location]).First();
            pending.Remove(current);
            if (current == to) break;
            foreach (RoadSegment segment in Segments.Values.Where(item => item.From == current && !item.Closed))
            {
                int candidate = distances[current] + segment.CurrentTravelMinutes;
                if (!distances.TryGetValue(segment.To, out int known) || candidate < known)
                {
                    distances[segment.To] = candidate;
                    previous[segment.To] = (current, segment.Id);
                    pending.Add(segment.To);
                }
            }
        }
        if (!distances.ContainsKey(to)) return null;
        List<string> locations = new() { to };
        List<string> routeSegments = new();
        string cursor = to;
        while (cursor != from)
        {
            (string location, string segment) step = previous[cursor];
            routeSegments.Add(step.segment);
            locations.Add(step.location);
            cursor = step.location;
        }
        locations.Reverse();
        routeSegments.Reverse();
        return new RoutePlan(locations, routeSegments, distances[to]);
    }
}

public sealed record TrafficSign(
    string Id,
    string RoadSegmentId,
    TrafficControlKind ControlKind,
    int SpeedLimitKmh,
    int CyclePeriodMinutes = 120,
    int GreenDurationMinutes = 60,
    int AmberDurationMinutes = 10,
    int OffsetMinutes = 0)
{
    public TrafficLightState StateAt(int totalMinute)
    {
        if (ControlKind != TrafficControlKind.TrafficLight) return TrafficLightState.Green;
        int cycle = Math.Max(1, CyclePeriodMinutes);
        int position = Math.Abs(totalMinute + OffsetMinutes) % cycle;
        if (position < Math.Max(0, GreenDurationMinutes)) return TrafficLightState.Green;
        if (position < Math.Max(0, GreenDurationMinutes) + Math.Max(0, AmberDurationMinutes)) return TrafficLightState.Amber;
        return TrafficLightState.Red;
    }
}

public static class TrafficRuleReader
{
    public static TrafficRuleObservation Read(RoadNetwork network, string segmentId, int totalMinute)
    {
        if (!network.Segments.TryGetValue(segmentId, out RoadSegment? segment))
            throw new ArgumentException($"Segment routier inconnu : {segmentId}.", nameof(segmentId));
        TrafficSign? sign = network.TrafficSigns.Values.FirstOrDefault(item => item.RoadSegmentId == segmentId);
        int speedLimit = sign?.SpeedLimitKmh ?? segment.SpeedLimitKmh;
        TrafficControlKind control = sign?.ControlKind ?? TrafficControlKind.None;
        TrafficLightState state = sign?.StateAt(totalMinute) ?? TrafficLightState.Green;
        return new TrafficRuleObservation(segmentId, speedLimit, control, state, sign?.Id);
    }
}

public sealed class TrafficSimulation
{
    private readonly RoadNetwork _network;
    private readonly Dictionary<string, VehicleTrip> _trips = new(StringComparer.Ordinal);
    public TrafficSimulation(RoadNetwork network) => _network = network;
    public IReadOnlyDictionary<string, VehicleTrip> Trips => _trips;

    public VehicleTrip? Start(string vehicleId, string from, string to, int now)
    {
        RoutePlan? route = _network.FindRoute(from, to);
        if (route is null) return null;
        var trip = new VehicleTrip(vehicleId, route, now);
        _trips[vehicleId] = trip;
        return trip;
    }

    public void Advance(int minutes)
    {
        foreach (VehicleTrip trip in _trips.Values.Where(item => !item.Completed)) trip.Advance(minutes, _network);
    }

    public bool Cancel(string vehicleId) => _trips.Remove(vehicleId);

    public void Restore(IEnumerable<VehicleTrip> trips)
    {
        _trips.Clear();
        foreach (VehicleTrip trip in trips) _trips[trip.VehicleId] = trip;
    }
}

public sealed class VehicleTrip
{
    public VehicleTrip(string vehicleId, RoutePlan route, int startedAtMinute)
    {
        VehicleId = vehicleId;
        Route = route;
        StartedAtMinute = startedAtMinute;
        CurrentLocationId = route.Locations[0];
    }

    public string VehicleId { get; }
    public RoutePlan Route { get; }
    public int StartedAtMinute { get; }
    public int ElapsedMinutes { get; private set; }
    public string CurrentLocationId { get; private set; }
    public bool Completed { get; private set; }

    public void RestoreProgress(int elapsedMinutes, string currentLocationId, bool completed)
    {
        if (elapsedMinutes < 0) throw new ArgumentOutOfRangeException(nameof(elapsedMinutes));
        if (!Route.Locations.Contains(currentLocationId, StringComparer.Ordinal)) throw new ArgumentException($"Lieu de trajet inconnu : {currentLocationId}.", nameof(currentLocationId));
        ElapsedMinutes = elapsedMinutes;
        CurrentLocationId = currentLocationId;
        Completed = completed;
    }

    public void Advance(int minutes, RoadNetwork network)
    {
        if (Completed) return;
        ElapsedMinutes += minutes;
        int remaining = ElapsedMinutes;
        int travelled = 0;
        for (int index = 0; index < Route.Segments.Count; index++)
        {
            RoadSegment segment = network.Segments[Route.Segments[index]];
            if (remaining < travelled + segment.CurrentTravelMinutes)
            {
                CurrentLocationId = Route.Locations[index];
                return;
            }
            travelled += segment.CurrentTravelMinutes;
            CurrentLocationId = Route.Locations[index + 1];
        }
        Completed = true;
        CurrentLocationId = Route.Locations[^1];
    }
}

public sealed record LastKnownSignal(string SubjectId, string LocationId, int ReportedAtMinute, string SourceId, float Reliability);

public sealed class PoliceTrackingSystem
{
    private readonly Dictionary<string, LastKnownSignal> _signals = new(StringComparer.Ordinal);
    public IReadOnlyDictionary<string, LastKnownSignal> Signals => _signals;

    public void Report(string subjectId, string locationId, int minute, string sourceId, float reliability)
        => _signals[subjectId] = new(subjectId, locationId, minute, sourceId, Math.Clamp(reliability, 0f, 1f));

    public LastKnownSignal? Get(string subjectId, int now)
    {
        if (!_signals.TryGetValue(subjectId, out LastKnownSignal? signal)) return null;
        float reliability = Math.Clamp(signal.Reliability - (now - signal.ReportedAtMinute) * 0.03f, 0f, 1f);
        return signal with { Reliability = reliability };
    }

    public void Advance(int now)
    {
        foreach (string subjectId in _signals.Keys.ToArray())
            if (Get(subjectId, now)?.Reliability <= 0f) _signals.Remove(subjectId);
    }

    public void Restore(IEnumerable<LastKnownSignal> signals)
    {
        _signals.Clear();
        foreach (LastKnownSignal signal in signals) _signals[signal.SubjectId] = signal;
    }
}

public static class RoadNetworkBuilder
{
    public static void Build(CityWorld city, RoadNetwork network)
    {
        network.Clear();
        CityBuilding[] buildings = city.Buildings.Values.ToArray();
        const float adjacencyDistance = 9f;
        var linked = new HashSet<string>(StringComparer.Ordinal);
        foreach (CityBuilding building in buildings)
        {
            CityBuilding? nearest = buildings
                .Where(other => other.Id != building.Id)
                .OrderBy(building.DistanceTo)
                .FirstOrDefault();
            if (nearest is not null) AddGeometryRoad(network, building, nearest, linked);
            foreach (CityBuilding other in buildings.Where(other => string.CompareOrdinal(building.Id, other.Id) < 0))
                if (building.DistanceTo(other) <= adjacencyDistance) AddGeometryRoad(network, building, other, linked);
        }
        ConnectComponents(buildings, network, linked);
        AddTrafficSigns(network);
    }

    private static void ConnectComponents(CityBuilding[] buildings, RoadNetwork network, HashSet<string> linked)
    {
        while (true)
        {
            List<HashSet<string>> components = FindComponents(buildings, network);
            if (components.Count <= 1) return;
            (CityBuilding First, CityBuilding Second) closest = components
                .SelectMany((first, firstIndex) => components.Skip(firstIndex + 1).SelectMany(second =>
                    from firstId in first
                    from secondId in second
                    let firstBuilding = buildings.First(building => building.Id == firstId)
                    let secondBuilding = buildings.First(building => building.Id == secondId)
                    select (First: firstBuilding, Second: secondBuilding)))
                .OrderBy(pair => pair.First.DistanceTo(pair.Second))
                .First();
            AddGeometryRoad(network, closest.First, closest.Second, linked);
        }
    }

    private static List<HashSet<string>> FindComponents(CityBuilding[] buildings, RoadNetwork network)
    {
        Dictionary<string, List<string>> neighbours = buildings.ToDictionary(building => building.Id, _ => new List<string>(), StringComparer.Ordinal);
        foreach (RoadSegment segment in network.Segments.Values)
        {
            neighbours[segment.From].Add(segment.To);
            neighbours[segment.To].Add(segment.From);
        }

        var components = new List<HashSet<string>>();
        var visited = new HashSet<string>(StringComparer.Ordinal);
        foreach (CityBuilding building in buildings)
        {
            if (!visited.Add(building.Id)) continue;
            var component = new HashSet<string>(StringComparer.Ordinal) { building.Id };
            var pending = new Queue<string>(new[] { building.Id });
            while (pending.Count > 0)
            {
                string current = pending.Dequeue();
                foreach (string neighbour in neighbours[current])
                    if (visited.Add(neighbour))
                    {
                        component.Add(neighbour);
                        pending.Enqueue(neighbour);
                    }
            }
            components.Add(component);
        }
        return components;
    }

    private static void AddTrafficSigns(RoadNetwork network)
    {
        RoadSegment[] segments = network.Segments.Values.OrderBy(segment => segment.Id, StringComparer.Ordinal).ToArray();
        for (int index = 0; index < segments.Length; index++)
        {
            RoadSegment segment = segments[index];
            segment.SpeedLimitKmh = index % 5 == 0 ? 30 : index % 3 == 0 ? 40 : 50;
            TrafficControlKind control = index % 11 == 0
                ? TrafficControlKind.TrafficLight
                : index % 7 == 0
                    ? TrafficControlKind.Stop
                    : index % 5 == 0
                        ? TrafficControlKind.Yield
                        : TrafficControlKind.None;
            if (control == TrafficControlKind.None) continue;
            network.AddTrafficSign(new TrafficSign(
                $"sign:{segment.Id}",
                segment.Id,
                control,
                segment.SpeedLimitKmh,
                CyclePeriodMinutes: 120,
                GreenDurationMinutes: 45,
                AmberDurationMinutes: 10,
                OffsetMinutes: index * 7));
        }
    }

    private static void AddGeometryRoad(RoadNetwork network, CityBuilding from, CityBuilding to, HashSet<string> linked)
    {
        string key = string.CompareOrdinal(from.Id, to.Id) < 0 ? $"{from.Id}|{to.Id}" : $"{to.Id}|{from.Id}";
        if (!linked.Add(key)) return;
        int minutes = Math.Max(1, (int)MathF.Ceiling(from.DistanceTo(to) / 2f));
        string id = $"road:{from.Id}:{to.Id}";
        network.AddBidirectional(id, from.Id, to.Id, minutes);
    }
}
