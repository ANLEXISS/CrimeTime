namespace CrimeTime.Simulation;

public enum InstitutionServiceKind
{
    Police,
    Fire,
    Medical,
    Municipal
}

public enum InstitutionSeverity
{
    Routine = 1,
    Elevated = 2,
    Urgent = 3,
    Critical = 4
}

public enum InstitutionUnitState
{
    Available,
    Patrolling,
    EnRoute,
    OnScene,
    Returning,
    Offline
}

public enum InstitutionResponseTier
{
    Patrol = 1,
    Standard = 2,
    Specialized = 3
}

public enum InstitutionRequestState
{
    Queued,
    Dispatched,
    OnScene,
    Resolved,
    Cancelled
}

public sealed class InstitutionUnit
{
    public InstitutionUnit(
        string id,
        InstitutionServiceKind service,
        string homeBuildingId,
        string? vehicleId,
        IEnumerable<string> staffIds,
        IEnumerable<string>? patrolLocationIds = null,
        InstitutionResponseTier responseTier = InstitutionResponseTier.Standard,
        InstitutionSeverity minimumSeverity = InstitutionSeverity.Routine)
    {
        Id = id;
        Service = service;
        HomeBuildingId = homeBuildingId;
        VehicleId = vehicleId;
        StaffIds = staffIds.ToList();
        PatrolLocationIds = patrolLocationIds?.ToList() ?? new List<string>();
        CurrentLocationId = homeBuildingId;
        ResponseTier = responseTier;
        MinimumSeverity = minimumSeverity;
    }

    public string Id { get; }
    public InstitutionServiceKind Service { get; }
    public string HomeBuildingId { get; }
    public string? VehicleId { get; }
    public List<string> StaffIds { get; }
    public List<string> PatrolLocationIds { get; }
    public string CurrentLocationId { get; set; }
    public InstitutionUnitState State { get; set; } = InstitutionUnitState.Available;
    public string? AssignedRequestId { get; set; }
    public int? AvailableAtMinute { get; set; }
    public int PatrolIndex { get; set; }
    public int LastPatrolMinute { get; set; } = -1;
    public InstitutionResponseTier ResponseTier { get; }
    public InstitutionSeverity MinimumSeverity { get; }

    public bool IsBusy => State is InstitutionUnitState.EnRoute or InstitutionUnitState.OnScene or InstitutionUnitState.Returning;
}

public sealed class InstitutionRequest
{
    public InstitutionRequest(
        string id,
        InstitutionServiceKind service,
        InstitutionSeverity severity,
        string sourceEventId,
        string locationId,
        string? targetId,
        string description,
        int reportedAtMinute,
        string? causalChainId = null)
    {
        Id = id;
        Service = service;
        Severity = severity;
        SourceEventId = sourceEventId;
        LocationId = locationId;
        TargetId = targetId;
        Description = description;
        ReportedAtMinute = reportedAtMinute;
        CausalChainId = causalChainId ?? sourceEventId;
    }

    public string Id { get; }
    public InstitutionServiceKind Service { get; }
    public InstitutionSeverity Severity { get; set; }
    public string SourceEventId { get; }
    public string LocationId { get; }
    public string? TargetId { get; }
    public string Description { get; }
    public int ReportedAtMinute { get; }
    public string CausalChainId { get; }
    public string? ReportedEventId { get; set; }
    public string? LastEventId { get; set; }
    public InstitutionRequestState State { get; set; } = InstitutionRequestState.Queued;
    public string? AssignedUnitId { get; set; }
    public int? ExpectedArrivalMinute { get; set; }
    public int? ArrivedAtMinute { get; set; }
    public int? ResolvedAtMinute { get; set; }
    public string? RouteSignature { get; set; }

    public int TreatmentMinutes => Severity switch
    {
        InstitutionSeverity.Critical => 20,
        InstitutionSeverity.Urgent => 15,
        InstitutionSeverity.Elevated => 10,
        _ => 5
    };
}

/// <summary>
/// Turns observable facts into institutional work without encoding a complete
/// scenario for each incident. The event type selects a service family, while
/// severity and resources determine the rest of the response.
/// </summary>
public sealed class InstitutionalResponseSystem
{
    private readonly HashSet<string> _observedEventKeys = new(StringComparer.Ordinal);
    private readonly List<InstitutionUnit> _units = new();
    private readonly List<InstitutionRequest> _requests = new();
    private long _eventSequence;
    private long _requestSequence;

    public IReadOnlyList<InstitutionUnit> Units => _units;
    public IReadOnlyList<InstitutionRequest> Requests => _requests;
    public List<WorldEvent> Events { get; } = new();
    public IReadOnlyCollection<string> ObservedEventKeys => _observedEventKeys;
    public long EventSequence => _eventSequence;
    public long RequestSequence => _requestSequence;

    public static InstitutionalResponseSystem CreateFromCity(CityWorld city)
    {
        var response = new InstitutionalResponseSystem();
        response.RegisterDefaultUnits(city);
        return response;
    }

    public void RegisterUnit(InstitutionUnit unit)
    {
        if (_units.Any(existing => existing.Id == unit.Id)) throw new ArgumentException($"Unité institutionnelle déjà enregistrée : {unit.Id}.", nameof(unit));
        _units.Add(unit);
    }

    public InstitutionRequest? Report(
        CityWorld city,
        InstitutionServiceKind service,
        InstitutionSeverity severity,
        string locationId,
        string sourceEventId,
        string? targetId,
        string description,
        int now,
        bool publicInformation = true,
        string? parentEventId = null,
        string? causalChainId = null)
    {
        string resolvedLocation = ResolveLocation(city, locationId, targetId);
        string requestKey = $"{sourceEventId}|{service}";
        InstitutionRequest? existing = _requests.FirstOrDefault(request => request.SourceEventId == sourceEventId && request.Service == service && request.State != InstitutionRequestState.Cancelled);
        if (existing is not null) return existing;
        existing = _requests
            .Where(request => request.Service == service
                && request.LocationId == resolvedLocation
                && request.State is InstitutionRequestState.Queued or InstitutionRequestState.Dispatched or InstitutionRequestState.OnScene
                && now - request.ReportedAtMinute is >= 0 and <= 10)
            .OrderByDescending(request => request.Severity)
            .ThenBy(request => request.ReportedAtMinute)
            .FirstOrDefault();
        if (existing is not null)
        {
            if (severity > existing.Severity) existing.Severity = severity;
            return existing;
        }

        string requestChainId = causalChainId ?? sourceEventId;
        var request = new InstitutionRequest($"institution-request-{++_requestSequence}", service, severity, sourceEventId,
            resolvedLocation, targetId, description, now, requestChainId);
        request.ReportedEventId = requestKey;
        request.LastEventId = requestKey;
        _requests.Add(request);
        Events.Add(new WorldEvent(++_eventSequence, now / 1440 + 1, now % 1440, "institution_request_reported",
            "institutional-system", targetId, $"Demande {request.Id} pour {service} ({severity}) à {resolvedLocation} : {description}.", publicInformation)
        {
            EventId = requestKey,
            LocationId = resolvedLocation,
            ParentEventId = parentEventId,
            CausalChainId = requestChainId
        });
        return request;
    }

    public IReadOnlyList<InstitutionRequest> ObserveWorldEvent(CityWorld city, WorldEvent worldEvent, int now)
    {
        if (IsInstitutionalEvent(worldEvent.Type)) return Array.Empty<InstitutionRequest>();
        string eventKey = EventKey(worldEvent);
        if (!_observedEventKeys.Add(eventKey)) return Array.Empty<InstitutionRequest>();

        InstitutionSeverity severity = EvaluateSeverity(worldEvent);
        InstitutionServiceKind[] services = ServicesFor(worldEvent, severity);
        if (services.Length == 0) return Array.Empty<InstitutionRequest>();

        string location = ResolveLocation(city, worldEvent.LocationId, worldEvent.TargetNpcId ?? worldEvent.SourceNpcId);
        List<InstitutionRequest> created = new();
        foreach (InstitutionServiceKind service in services)
        {
            InstitutionRequest? request = Report(city, service, severity, location, eventKey, worldEvent.TargetNpcId,
                worldEvent.Description, now, worldEvent.PublicInformation, worldEvent.EventId, worldEvent.CausalChainId);
            if (request is not null) created.Add(request);
        }
        return created;
    }

    public InstitutionRequest? DispatchManual(
        CityWorld city,
        InstitutionServiceKind service,
        InstitutionSeverity severity,
        string locationId,
        string? targetId,
        string description,
        int now)
        => Report(city, service, severity, locationId, $"manual-{++_requestSequence}", targetId, description, now);

    public void Tick(CityWorld city, RoadNetwork roads, TrafficSimulation traffic, WorldClock clock)
    {
        int now = clock.TotalMinutes;
        SyncTrips(city, traffic);
        CompleteArrivals(city, traffic, now);
        ResolveOnScene(city, traffic, now);
        ReturnCompletedUnits(city, traffic, now);
        DispatchQueued(city, roads, traffic, now);
        RunPatrols(city, roads, traffic, now);
    }

    public IReadOnlyList<string> Validate(CityWorld city)
    {
        List<string> errors = new();
        foreach (InstitutionUnit unit in _units)
        {
            if (!city.Buildings.ContainsKey(unit.HomeBuildingId)) errors.Add($"Unité {unit.Id}: caserne ou bâtiment de rattachement inconnu.");
            if (!city.Buildings.ContainsKey(unit.CurrentLocationId)) errors.Add($"Unité {unit.Id}: lieu courant inconnu.");
            if (unit.VehicleId is not null && !city.Vehicles.ContainsKey(unit.VehicleId)) errors.Add($"Unité {unit.Id}: véhicule inconnu.");
            foreach (string staffId in unit.StaffIds)
                if (!city.Residents.ContainsKey(staffId)) errors.Add($"Unité {unit.Id}: agent {staffId} inconnu.");
            if (unit.AssignedRequestId is not null && !_requests.Any(request => request.Id == unit.AssignedRequestId))
                errors.Add($"Unité {unit.Id}: demande affectée inconnue.");
        }
        foreach (var duplicateVehicle in _units.Where(unit => unit.VehicleId is not null).GroupBy(unit => unit.VehicleId!, StringComparer.Ordinal).Where(group => group.Count() > 1))
            errors.Add($"Véhicule institutionnel {duplicateVehicle.Key}: affecté à plusieurs unités.");
        foreach (InstitutionRequest request in _requests)
        {
            if (!city.Buildings.ContainsKey(request.LocationId)) errors.Add($"Demande {request.Id}: lieu inconnu.");
            if (request.AssignedUnitId is not null && !_units.Any(unit => unit.Id == request.AssignedUnitId))
                errors.Add($"Demande {request.Id}: unité affectée inconnue.");
            if (request.State == InstitutionRequestState.Queued && request.AssignedUnitId is not null)
                errors.Add($"Demande {request.Id}: demande en file avec une unité affectée.");
        }
        return errors;
    }

    public void Restore(
        IEnumerable<InstitutionUnitStateData> units,
        IEnumerable<InstitutionRequestStateData> requests,
        IEnumerable<WorldEvent> events,
        IEnumerable<string> observedEventKeys,
        long eventSequence,
        long requestSequence)
    {
        Dictionary<string, InstitutionUnit> existingUnits = _units.ToDictionary(unit => unit.Id, StringComparer.Ordinal);
        foreach (InstitutionUnitStateData state in units)
        {
            if (!existingUnits.TryGetValue(state.Id, out InstitutionUnit? unit)) continue;
            unit.CurrentLocationId = state.CurrentLocationId;
            unit.State = state.State;
            unit.AssignedRequestId = state.AssignedRequestId;
            unit.AvailableAtMinute = state.AvailableAtMinute;
            unit.PatrolIndex = state.PatrolIndex;
            unit.LastPatrolMinute = state.LastPatrolMinute;
        }

        _requests.Clear();
        foreach (InstitutionRequestStateData state in requests)
        {
            var request = new InstitutionRequest(state.Id, state.Service, state.Severity, state.SourceEventId,
                state.LocationId, state.TargetId, state.Description, state.ReportedAtMinute, state.CausalChainId)
            {
                State = state.State,
                AssignedUnitId = state.AssignedUnitId,
                ExpectedArrivalMinute = state.ExpectedArrivalMinute,
                ArrivedAtMinute = state.ArrivedAtMinute,
                ResolvedAtMinute = state.ResolvedAtMinute,
                RouteSignature = state.RouteSignature,
                ReportedEventId = state.ReportedEventId,
                LastEventId = state.LastEventId
            };
            _requests.Add(request);
        }

        Events.Clear();
        Events.AddRange(events);
        _observedEventKeys.Clear();
        foreach (string key in observedEventKeys) _observedEventKeys.Add(key);
        _eventSequence = eventSequence;
        _requestSequence = requestSequence;
    }

    private void RegisterDefaultUnits(CityWorld city)
    {
        RegisterUnit(new InstitutionUnit("unit-police-centre", InstitutionServiceKind.Police, "police-station", "police-elise", new[] { "res-elise" },
            new[] { "bank-centre", "parking-centre", "market-south", "bus-station" }, InstitutionResponseTier.Standard));
        RegisterUnit(new InstitutionUnit("unit-police-supervisor", InstitutionServiceKind.Police, "police-station", "police-supervisor", new[] { "res-yves" },
            responseTier: InstitutionResponseTier.Specialized, minimumSeverity: InstitutionSeverity.Critical));
        RegisterUnit(new InstitutionUnit("unit-fire-centre", InstitutionServiceKind.Fire, "fire-station", "fire-engine-franck", new[] { "res-franck" }));
        RegisterUnit(new InstitutionUnit("unit-medical-centre", InstitutionServiceKind.Medical, "hospital", "ambulance-laure", new[] { "res-laure" }));
        RegisterUnit(new InstitutionUnit("unit-medical-doctor", InstitutionServiceKind.Medical, "hospital", "compact-ines", new[] { "res-ines" }));
        RegisterUnit(new InstitutionUnit("unit-municipal-centre", InstitutionServiceKind.Municipal, "city-hall", null, new[] { "res-sofia" }));
    }

    private void DispatchQueued(CityWorld city, RoadNetwork roads, TrafficSimulation traffic, int now)
    {
        foreach (InstitutionRequest request in _requests
                     .Where(item => item.State == InstitutionRequestState.Queued)
                     .OrderByDescending(item => item.Severity)
                     .ThenBy(item => item.ReportedAtMinute)
                     .ThenBy(item => item.Id, StringComparer.Ordinal)
                     .ToArray())
        {
            InstitutionUnit? unit = _units
                .Where(item => item.Service == request.Service && item.State == InstitutionUnitState.Available && (item.AvailableAtMinute is null || item.AvailableAtMinute <= now))
                .Where(item => request.Severity >= item.MinimumSeverity)
                .Where(item => item.VehicleId is null || IsVehicleAvailable(city, traffic, item.VehicleId))
                .OrderByDescending(item => TierFor(request.Severity, item.ResponseTier))
                .ThenBy(item => TravelMinutes(city, roads, item.CurrentLocationId, request.LocationId))
                .ThenBy(item => item.Id, StringComparer.Ordinal)
                .FirstOrDefault();
            if (unit is null) continue;

            unit.AssignedRequestId = request.Id;
            request.AssignedUnitId = unit.Id;
            request.State = InstitutionRequestState.Dispatched;
            RoutePlan? route = roads.FindRoute(unit.CurrentLocationId, request.LocationId);
            request.RouteSignature = route is null ? "direct" : string.Join(">", route.Locations);
            int eta = route?.EstimatedMinutes ?? 0;
            request.ExpectedArrivalMinute = now + eta;

            if (unit.VehicleId is null || unit.CurrentLocationId == request.LocationId)
            {
                unit.CurrentLocationId = request.LocationId;
                unit.State = InstitutionUnitState.OnScene;
                request.State = InstitutionRequestState.OnScene;
                request.ArrivedAtMinute = now;
                WorldEvent arrival = Emit(now, "institution_unit_arrived", unit.Id, request.TargetId,
                    $"L'unité {unit.Id} arrive sur {request.LocationId} pour la demande {request.Id}.", request.LocationId, true, ParentEventFor(request), request.CausalChainId);
                request.LastEventId = arrival.EventId;
                continue;
            }

            Vehicle vehicle = city.Vehicles[unit.VehicleId];
            vehicle.Available = false;
            vehicle.Locked = false;
            VehicleTrip? trip = traffic.Start(vehicle.Id, unit.CurrentLocationId, request.LocationId, now);
            if (trip is null)
            {
                vehicle.Available = true;
                vehicle.Locked = true;
                unit.AssignedRequestId = null;
                request.AssignedUnitId = null;
                request.State = InstitutionRequestState.Queued;
                continue;
            }

            unit.State = InstitutionUnitState.EnRoute;
            WorldEvent dispatched = Emit(now, "institution_unit_dispatched", unit.Id, request.TargetId,
                $"L'unité {unit.Id} est envoyée vers {request.LocationId} pour une demande {request.Severity}.", request.LocationId, true, ParentEventFor(request), request.CausalChainId);
            request.LastEventId = dispatched.EventId;
        }
    }

    private void CompleteArrivals(CityWorld city, TrafficSimulation traffic, int now)
    {
        foreach (InstitutionUnit unit in _units.Where(item => item.State == InstitutionUnitState.EnRoute && item.VehicleId is not null).ToArray())
        {
            if (!traffic.Trips.TryGetValue(unit.VehicleId!, out VehicleTrip? trip) || !trip.Completed) continue;
            if (unit.AssignedRequestId is null) continue;
            InstitutionRequest? request = _requests.FirstOrDefault(item => item.Id == unit.AssignedRequestId);
            if (request is null || request.State != InstitutionRequestState.Dispatched) continue;
            unit.CurrentLocationId = trip.CurrentLocationId;
            unit.State = InstitutionUnitState.OnScene;
            request.State = InstitutionRequestState.OnScene;
            request.ArrivedAtMinute = now;
            WorldEvent arrival = Emit(now, "institution_unit_arrived", unit.Id, request.TargetId,
                $"L'unité {unit.Id} arrive sur {request.LocationId} pour la demande {request.Id}.", request.LocationId, true, ParentEventFor(request), request.CausalChainId);
            request.LastEventId = arrival.EventId;
        }
    }

    private void ResolveOnScene(CityWorld city, TrafficSimulation traffic, int now)
    {
        foreach (InstitutionRequest request in _requests.Where(item => item.State == InstitutionRequestState.OnScene && item.ArrivedAtMinute is not null).ToArray())
        {
            if (now - request.ArrivedAtMinute!.Value < request.TreatmentMinutes) continue;
            request.State = InstitutionRequestState.Resolved;
            request.ResolvedAtMinute = now;
            InstitutionUnit? unit = _units.FirstOrDefault(item => item.Id == request.AssignedUnitId);
            if (unit is null) continue;
            unit.AssignedRequestId = null;
            unit.State = InstitutionUnitState.Returning;
            unit.AvailableAtMinute = now + 1;
            WorldEvent resolved = Emit(now, "institution_request_resolved", unit.Id, request.TargetId,
                $"La demande {request.Id} est traitée par {unit.Id}.", request.LocationId, true, ParentEventFor(request), request.CausalChainId);
            request.LastEventId = resolved.EventId;
            StartReturn(city, traffic, unit, now);
        }
    }

    private void ReturnCompletedUnits(CityWorld city, TrafficSimulation traffic, int now)
    {
        foreach (InstitutionUnit unit in _units.Where(item => item.State == InstitutionUnitState.Returning && item.VehicleId is not null).ToArray())
        {
            if (!traffic.Trips.TryGetValue(unit.VehicleId!, out VehicleTrip? trip) || !trip.Completed) continue;
            unit.CurrentLocationId = trip.CurrentLocationId;
            if (unit.CurrentLocationId != unit.HomeBuildingId) continue;
            unit.State = InstitutionUnitState.Available;
            unit.AvailableAtMinute = now;
            if (city.Vehicles.TryGetValue(unit.VehicleId!, out Vehicle? vehicle))
            {
                vehicle.Available = true;
                vehicle.Locked = true;
            }
            Emit(now, "institution_unit_available", unit.Id, null,
                $"L'unité {unit.Id} est de nouveau disponible à {unit.HomeBuildingId}.", unit.HomeBuildingId, true, null);
        }
    }

    private void RunPatrols(CityWorld city, RoadNetwork roads, TrafficSimulation traffic, int now)
    {
        foreach (InstitutionUnit unit in _units.Where(item => item.State == InstitutionUnitState.Patrolling && item.VehicleId is not null).ToArray())
        {
            if (!traffic.Trips.TryGetValue(unit.VehicleId!, out VehicleTrip? trip) || !trip.Completed) continue;
            unit.CurrentLocationId = trip.CurrentLocationId;
            unit.PatrolIndex++;
            unit.State = InstitutionUnitState.Returning;
            unit.AvailableAtMinute = now + 1;
            StartReturn(city, traffic, unit, now);
            Emit(now, "institution_patrol_completed", unit.Id, null, $"L'unité {unit.Id} termine sa patrouille à {unit.CurrentLocationId}.", unit.CurrentLocationId, true, null);
        }

        if (now % 30 != 0) return;
        foreach (InstitutionUnit unit in _units.Where(item => item.Service == InstitutionServiceKind.Police && item.State == InstitutionUnitState.Available && item.PatrolLocationIds.Count > 0).ToArray())
        {
            if (unit.VehicleId is not null && !IsVehicleAvailable(city, traffic, unit.VehicleId)) continue;
            string destination = unit.PatrolLocationIds[unit.PatrolIndex % unit.PatrolLocationIds.Count];
            if (destination == unit.CurrentLocationId)
            {
                unit.PatrolIndex++;
                destination = unit.PatrolLocationIds[unit.PatrolIndex % unit.PatrolLocationIds.Count];
            }
            if (unit.VehicleId is null)
            {
                unit.CurrentLocationId = destination;
                unit.LastPatrolMinute = now;
                Emit(now, "institution_patrol_completed", unit.Id, null, $"L'unité {unit.Id} effectue une patrouille à {destination}.", destination, true, null);
                unit.PatrolIndex++;
                continue;
            }
            Vehicle vehicle = city.Vehicles[unit.VehicleId];
            VehicleTrip? trip = traffic.Start(vehicle.Id, unit.CurrentLocationId, destination, now);
            if (trip is null) continue;
            vehicle.Available = false;
            vehicle.Locked = false;
            unit.State = InstitutionUnitState.Patrolling;
            unit.LastPatrolMinute = now;
            Emit(now, "institution_patrol_started", unit.Id, null, $"L'unité {unit.Id} patrouille vers {destination}.", destination, true, null);
        }
    }

    private void StartReturn(CityWorld city, TrafficSimulation traffic, InstitutionUnit unit, int now)
    {
        if (unit.VehicleId is null)
        {
            unit.CurrentLocationId = unit.HomeBuildingId;
            unit.State = InstitutionUnitState.Available;
            unit.AvailableAtMinute = now;
            Emit(now, "institution_unit_available", unit.Id, null,
                $"L'unité {unit.Id} est de nouveau disponible à {unit.HomeBuildingId}.", unit.HomeBuildingId, true, null);
            return;
        }
        Vehicle? vehicle = city.Vehicles.GetValueOrDefault(unit.VehicleId);
        if (vehicle is null) return;
        if (unit.CurrentLocationId == unit.HomeBuildingId)
        {
            unit.State = InstitutionUnitState.Available;
            unit.AvailableAtMinute = now;
            vehicle.Available = true;
            vehicle.Locked = true;
            return;
        }
        traffic.Start(vehicle.Id, unit.CurrentLocationId, unit.HomeBuildingId, now);
    }

    private void SyncTrips(CityWorld city, TrafficSimulation traffic)
    {
        foreach (InstitutionUnit unit in _units.Where(item => item.VehicleId is not null))
        {
            if (traffic.Trips.TryGetValue(unit.VehicleId!, out VehicleTrip? trip) && !trip.Completed)
                unit.CurrentLocationId = trip.CurrentLocationId;
            if (unit.VehicleId is not null && city.Vehicles.TryGetValue(unit.VehicleId, out Vehicle? vehicle) && trip is null)
                unit.CurrentLocationId = vehicle.CurrentLocationId ?? unit.CurrentLocationId;
        }
    }

    private static bool IsVehicleAvailable(CityWorld city, TrafficSimulation traffic, string vehicleId)
        => city.Vehicles.TryGetValue(vehicleId, out Vehicle? vehicle)
           && vehicle.Available
           && !vehicle.Damaged
           && (!traffic.Trips.TryGetValue(vehicleId, out VehicleTrip? trip) || trip.Completed);

    private static int TravelMinutes(CityWorld city, RoadNetwork roads, string from, string to)
        => from == to ? 0 : roads.FindRoute(from, to)?.EstimatedMinutes ?? int.MaxValue / 2;

    private static int TierFor(InstitutionSeverity severity, InstitutionResponseTier tier)
        => severity == InstitutionSeverity.Critical
            ? (int)tier
            : tier == InstitutionResponseTier.Specialized ? 0 : (int)tier;

    private string ResolveLocation(CityWorld city, string? locationId, string? actorId)
    {
        if (!string.IsNullOrWhiteSpace(locationId) && city.Buildings.ContainsKey(locationId)) return locationId;
        if (!string.IsNullOrWhiteSpace(actorId))
        {
            if (city.Residents.TryGetValue(actorId, out Resident? resident) && resident.CurrentLocationId is not null && city.Buildings.ContainsKey(resident.CurrentLocationId))
                return resident.CurrentLocationId;
            if (city.Vehicles.TryGetValue(actorId, out Vehicle? vehicle) && vehicle.CurrentLocationId is not null && city.Buildings.ContainsKey(vehicle.CurrentLocationId))
                return vehicle.CurrentLocationId;
        }
        return city.Buildings.ContainsKey("city-hall") ? "city-hall" : city.Buildings.Keys.OrderBy(item => item, StringComparer.Ordinal).First();
    }

    private static InstitutionSeverity EvaluateSeverity(WorldEvent worldEvent)
    {
        string text = $"{worldEvent.Type} {worldEvent.Description}".ToLowerInvariant();
        if (text.Contains("critical") || text.Contains("critique") || text.Contains("grave") || text.Contains("blessé") || text.Contains("blesses") || text.Contains("incendie"))
            return InstitutionSeverity.Critical;
        return worldEvent.Type switch
        {
            "traffic_accident" or "emergency_dispatch_requested" or "fire_reported" or "building_fire" => InstitutionSeverity.Urgent,
            "npc_reaction_notifyauthorities" or "absence_detected" or "medical_emergency" => InstitutionSeverity.Elevated,
            "civic_service_request" or "road_blockage" => InstitutionSeverity.Routine,
            _ => InstitutionSeverity.Elevated
        };
    }

    private static InstitutionServiceKind[] ServicesFor(WorldEvent worldEvent, InstitutionSeverity severity)
        => worldEvent.Type switch
        {
            "traffic_accident" => severity == InstitutionSeverity.Critical
                ? new[] { InstitutionServiceKind.Police, InstitutionServiceKind.Fire, InstitutionServiceKind.Medical }
                : severity >= InstitutionSeverity.Urgent
                    ? new[] { InstitutionServiceKind.Police, InstitutionServiceKind.Medical }
                    : new[] { InstitutionServiceKind.Police },
            "fire_reported" or "building_fire" => severity == InstitutionSeverity.Critical
                ? new[] { InstitutionServiceKind.Fire, InstitutionServiceKind.Police, InstitutionServiceKind.Medical }
                : new[] { InstitutionServiceKind.Fire, InstitutionServiceKind.Police },
            "medical_emergency" => severity == InstitutionSeverity.Critical
                ? new[] { InstitutionServiceKind.Medical, InstitutionServiceKind.Police }
                : new[] { InstitutionServiceKind.Medical },
            "civic_service_request" or "road_blockage" => new[] { InstitutionServiceKind.Municipal },
            "npc_reaction_notifyauthorities" or "emergency_dispatch_requested" or "absence_detected" or "incident_reported" => new[] { InstitutionServiceKind.Police },
            _ => Array.Empty<InstitutionServiceKind>()
        };

    private static bool IsInstitutionalEvent(string type)
        => type.StartsWith("institution_", StringComparison.Ordinal)
           || type.StartsWith("state_institution_", StringComparison.Ordinal);

    private static string EventKey(WorldEvent worldEvent)
        => string.IsNullOrWhiteSpace(worldEvent.EventId)
            ? $"{worldEvent.Day}:{worldEvent.MinuteOfDay}:{worldEvent.Type}:{worldEvent.SourceNpcId}:{worldEvent.TargetNpcId}:{worldEvent.LocationId}:{worldEvent.Description}"
            : worldEvent.EventId;

    private WorldEvent Emit(int now, string type, string sourceId, string? targetId, string description, string? locationId, bool publicInformation, string? parentEventId, string? causalChainId = null)
    {
        WorldEvent worldEvent = new(++_eventSequence, now / 1440 + 1, now % 1440, type, sourceId, targetId, description, publicInformation)
        {
            EventId = $"institution-event-{_eventSequence}",
            LocationId = locationId,
            ParentEventId = parentEventId,
            CausalChainId = causalChainId ?? parentEventId
        };
        Events.Add(worldEvent);
        return worldEvent;
    }

    private static string ParentEventFor(InstitutionRequest request)
        => request.LastEventId ?? request.ReportedEventId ?? request.SourceEventId;
}

public sealed record InstitutionUnitStateData(
    string Id,
    string CurrentLocationId,
    InstitutionUnitState State,
    string? AssignedRequestId,
    int? AvailableAtMinute,
    int PatrolIndex,
    int LastPatrolMinute);

public sealed record InstitutionRequestStateData(
    string Id,
    InstitutionServiceKind Service,
    InstitutionSeverity Severity,
    string SourceEventId,
    string LocationId,
    string? TargetId,
    string Description,
    int ReportedAtMinute,
    InstitutionRequestState State,
    string? AssignedUnitId,
    int? ExpectedArrivalMinute,
    int? ArrivedAtMinute,
    int? ResolvedAtMinute,
    string? RouteSignature,
    string CausalChainId,
    string? ReportedEventId,
    string? LastEventId);
