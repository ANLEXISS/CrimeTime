namespace CrimeTime.Simulation;

public sealed record PurchaseRecord(
    long Sequence,
    int TotalMinute,
    string ResidentId,
    string BuildingId,
    string ItemId,
    int Quantity,
    decimal Amount);

public sealed class ResidentTravelTrip
{
    public ResidentTravelTrip(string residentId, RoutePlan route, int startedAtMinute)
    {
        ResidentId = residentId;
        Route = route;
        StartedAtMinute = startedAtMinute;
        CurrentLocationId = route.Locations[0];
        Completed = route.Segments.Count == 0;
    }

    public string ResidentId { get; }
    public RoutePlan Route { get; }
    public int StartedAtMinute { get; }
    public int ElapsedMinutes { get; private set; }
    public string CurrentLocationId { get; private set; }
    public bool Completed { get; private set; }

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

    public void RestoreProgress(int elapsedMinutes, string currentLocationId, bool completed)
    {
        if (elapsedMinutes < 0) throw new ArgumentOutOfRangeException(nameof(elapsedMinutes));
        if (!Route.Locations.Contains(currentLocationId, StringComparer.Ordinal)) throw new ArgumentException($"Lieu de trajet inconnu : {currentLocationId}.", nameof(currentLocationId));
        ElapsedMinutes = elapsedMinutes;
        CurrentLocationId = currentLocationId;
        Completed = completed;
    }
}

public sealed class NpcRoutineSystem
{
    private readonly NpcVariabilityModel _variability;
    private readonly EconomicSimulation? _economy;
    private readonly Dictionary<string, ResidentTravelTrip> _walkingTrips = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _vehicleTrips = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _activityKeys = new(StringComparer.Ordinal);
    private readonly HashSet<string> _completedActivityActions = new(StringComparer.Ordinal);
    private bool _initializationPending = true;
    private long _eventSequence;
    private long _purchaseSequence;

    public NpcRoutineSystem(NpcVariabilityModel? variability = null, EconomicSimulation? economy = null)
    {
        _variability = variability ?? new NpcVariabilityModel();
        _economy = economy;
    }

    public IReadOnlyDictionary<string, ResidentTravelTrip> WalkingTrips => _walkingTrips;
    public IReadOnlyDictionary<string, string> VehicleTrips => _vehicleTrips;
    public IReadOnlyDictionary<string, string> ActivityKeys => _activityKeys;
    public IReadOnlyCollection<string> CompletedActivityActions => _completedActivityActions;
    public List<WorldEvent> Events { get; } = new();
    public List<PurchaseRecord> Purchases { get; } = new();
    public long EventSequence => _eventSequence;
    public long PurchaseSequence => _purchaseSequence;
    public bool InitializationPending => _initializationPending;
    public NpcVariabilityModel Variability => _variability;

    public IReadOnlyList<WorldEvent> Tick(CityWorld city, WorldClock clock, RoadNetwork roads, TrafficSimulation traffic)
    {
        List<WorldEvent> newEvents = new();
        bool catchUpFromSchedule = _initializationPending;
        _initializationPending = false;
        AdvanceExistingTrips(city, clock, roads, traffic, newEvents);
        foreach (Resident resident in city.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            resident.Adaptation.Recover(clock.TotalMinutes, resident.Behavior.Adaptability);
            VacationPeriod? vacation = resident.Vacations.FirstOrDefault(item => item.Contains(clock.TotalMinutes));
            if (UpdateVacationState(resident, vacation, clock, traffic, newEvents)) continue;
            if (resident.LocationManualOverride || resident.Incapacitated || resident.Handcuffed)
            {
                resident.PresenceState = ResidentPresenceState.Unavailable;
                continue;
            }

            ScheduleEntry? activity = _economy?.PriorityActivity(city, resident, clock)
                ?? resident.Schedule.Find(clock.Weekday, clock.MinuteOfDay);
            string destinationId = DestinationFor(activity, resident.HomeBuildingId);
            if (destinationId != resident.HomeBuildingId && resident.AvoidedLocationsUntil.TryGetValue(destinationId, out int avoidedUntil))
            {
                if (avoidedUntil > clock.TotalMinutes)
                {
                    string avoidanceKey = $"routine-avoid:{resident.Id}:{destinationId}:{clock.Day}:{activity?.Activity}";
                    if (_completedActivityActions.Add(avoidanceKey))
                    {
                        resident.Adaptation.RecordPlanAdjustment(clock.TotalMinutes, $"lieu évité : {destinationId}");
                        newEvents.Add(Record(clock, "routine_location_avoided", resident.Id, destinationId,
                            $"{resident.Name} évite temporairement {destinationId} après une menace perçue."));
                    }
                    activity = null;
                    destinationId = resident.HomeBuildingId;
                }
                else
                {
                    resident.AvoidedLocationsUntil.Remove(destinationId);
                }
            }
            string activityKey = $"{clock.Day}:{activity?.Activity.ToString() ?? "Home"}:{destinationId}";
            bool newActivity = !_activityKeys.TryGetValue(resident.Id, out string? previousKey) || previousKey != activityKey;
            if (newActivity)
            {
                _activityKeys[resident.Id] = activityKey;
                if (activity is not null && _variability.ShouldSkip(resident, activity, clock.TotalMinutes))
                {
                    _completedActivityActions.Add($"routine-skip:{resident.Id}:{activityKey}");
                    resident.Adaptation.RecordMissed(clock.TotalMinutes, $"activité {activity.Activity} ignorée");
                    newEvents.Add(Record(clock, "routine_activity_skipped", resident.Id, destinationId, $"{resident.Name} ignore {activity.Activity} et adapte sa journée."));
                    activity = null;
                    destinationId = resident.HomeBuildingId;
                }
                else
                {
                    resident.PresenceState = StateFor(activity, resident.HomeBuildingId, destinationId, resident.CurrentLocationId);
                    newEvents.Add(Record(clock, "routine_activity_started", resident.Id, destinationId, $"{resident.Name} commence {activity?.Activity.ToString() ?? "son temps à domicile"} à {destinationId}."));
                }
            }
            else if (_completedActivityActions.Contains($"routine-skip:{resident.Id}:{activityKey}"))
            {
                activity = null;
                destinationId = resident.HomeBuildingId;
            }

            if (resident.CurrentLocationId != destinationId)
            {
                int departureDelay = activity is null ? 0 : _variability.DepartureDelay(resident, activity, clock.TotalMinutes);
                int scheduledDeparture = activity?.Activity == ActivityKind.Commute ? activity.StartMinute + departureDelay : int.MinValue;
                if (activity?.Activity == ActivityKind.Commute && !catchUpFromSchedule && clock.MinuteOfDay < scheduledDeparture)
                {
                    resident.PresenceState = ResidentPresenceState.AtHome;
                    if (_completedActivityActions.Add($"routine-delay:{resident.Id}:{activityKey}"))
                    {
                        resident.Adaptation.RecordDelay(clock.TotalMinutes, $"départ retardé de {departureDelay} minute(s)");
                        newEvents.Add(Record(clock, "routine_departure_delayed", resident.Id, destinationId, $"{resident.Name} retarde son départ de {departureDelay} minute(s)."));
                    }
                    continue;
                }
                if (!_walkingTrips.ContainsKey(resident.Id) && !_vehicleTrips.ContainsKey(resident.Id))
                    StartTravel(city, resident, destinationId, clock, roads, traffic, newEvents, catchUpFromSchedule);
                resident.PresenceState = ResidentPresenceState.Traveling;
                continue;
            }

            resident.PresenceState = StateFor(activity, resident.HomeBuildingId, destinationId, resident.CurrentLocationId);
            ApplyActivity(city, resident, activity, destinationId, clock, newEvents);
        }
        Events.AddRange(newEvents);
        return newEvents;
    }

    private void AdvanceExistingTrips(CityWorld city, WorldClock clock, RoadNetwork roads, TrafficSimulation traffic, List<WorldEvent> newEvents)
    {
        foreach (string residentId in _walkingTrips.Keys.ToArray())
        {
            ResidentTravelTrip trip = _walkingTrips[residentId];
            trip.Advance(1, roads);
            if (city.Residents.TryGetValue(residentId, out Resident? resident)) resident.CurrentLocationId = trip.CurrentLocationId;
            if (trip.Completed)
            {
                _walkingTrips.Remove(residentId);
                newEvents.Add(Record(clock, "routine_arrived", residentId, trip.CurrentLocationId, $"Le déplacement à pied de {resident?.Name ?? residentId} est terminé."));
            }
        }
        foreach (string residentId in _vehicleTrips.Keys.ToArray())
        {
            string vehicleId = _vehicleTrips[residentId];
            if (!traffic.Trips.TryGetValue(vehicleId, out VehicleTrip? trip))
            {
                _vehicleTrips.Remove(residentId);
                continue;
            }
            if (city.Residents.TryGetValue(residentId, out Resident? resident)) resident.CurrentLocationId = trip.CurrentLocationId;
            if (trip.Completed)
            {
                _vehicleTrips.Remove(residentId);
                if (resident is not null && resident.VehicleId is not null && city.Vehicles.TryGetValue(resident.VehicleId, out Vehicle? completedVehicle) && completedVehicle.CurrentLocationId == completedVehicle.HomeBuildingId)
                    completedVehicle.Locked = true;
                newEvents.Add(Record(clock, "routine_arrived", residentId, trip.CurrentLocationId, $"Le trajet en véhicule de {resident?.Name ?? residentId} est terminé."));
            }
        }
    }

    private bool UpdateVacationState(Resident resident, VacationPeriod? vacation, WorldClock clock, TrafficSimulation traffic, List<WorldEvent> newEvents)
    {
        if (vacation is not null)
        {
            _walkingTrips.Remove(resident.Id);
            if (_vehicleTrips.Remove(resident.Id, out string? vehicleId))
                traffic.Cancel(vehicleId);
            if (!resident.AwayFromCity || resident.ExternalLocationId != vacation.DestinationId)
            {
                resident.AwayFromCity = true;
                resident.ExternalLocationId = vacation.DestinationId;
                resident.CurrentLocationId = vacation.DestinationId;
                resident.PresenceState = ResidentPresenceState.AwayOnVacation;
                newEvents.Add(Record(clock, "vacation_departed", resident.Id, vacation.DestinationId, $"{resident.Name} quitte la ville pour {vacation.Label}."));
            }
            else
            {
                resident.PresenceState = ResidentPresenceState.AwayOnVacation;
            }
            return true;
        }

        if (resident.AwayFromCity)
        {
            resident.AwayFromCity = false;
            resident.ExternalLocationId = null;
            resident.CurrentLocationId = resident.HomeBuildingId;
            resident.PresenceState = ResidentPresenceState.AtHome;
            newEvents.Add(Record(clock, "vacation_returned", resident.Id, resident.HomeBuildingId, $"{resident.Name} revient en ville et retrouve son domicile."));
        }
        return false;
    }

    private void StartTravel(CityWorld city, Resident resident, string destinationId, WorldClock clock, RoadNetwork roads, TrafficSimulation traffic, List<WorldEvent> newEvents, bool catchUpFromSchedule)
    {
        if (resident.CurrentLocationId is null || !city.Buildings.ContainsKey(resident.CurrentLocationId) || !city.Buildings.ContainsKey(destinationId)) return;
        RoutePlan? route = roads.FindRoute(resident.CurrentLocationId, destinationId);
        if (route is null)
        {
            resident.Adaptation.RecordDisruption(clock.TotalMinutes, $"itinéraire indisponible vers {destinationId}");
            newEvents.Add(Record(clock, "routine_travel_blocked", resident.Id, destinationId, $"Aucun itinéraire disponible pour {resident.Name} vers {destinationId}."));
            return;
        }
        int catchUpMinutes = catchUpFromSchedule ? ScheduledTravelElapsed(resident, clock, destinationId) : 0;
        int startedAtMinute = clock.TotalMinutes - catchUpMinutes;
        if (resident.VehicleId is not null && city.Vehicles.TryGetValue(resident.VehicleId, out Vehicle? vehicle) && vehicle.Available && (!traffic.Trips.TryGetValue(vehicle.Id, out VehicleTrip? existingTrip) || existingTrip.Completed))
        {
            vehicle.Locked = false;
            VehicleTrip? vehicleTrip = traffic.Start(vehicle.Id, resident.CurrentLocationId, destinationId, startedAtMinute);
            if (vehicleTrip is null) return;
            vehicleTrip.Advance(catchUpMinutes, roads);
            resident.CurrentLocationId = vehicleTrip.CurrentLocationId;
            vehicle.CurrentLocationId = vehicleTrip.CurrentLocationId;
            if (!vehicleTrip.Completed) _vehicleTrips[resident.Id] = vehicle.Id;
            newEvents.Add(Record(clock, "routine_vehicle_departed", resident.Id, destinationId, $"{resident.Name} part en véhicule vers {destinationId}."));
            return;
        }
        var walkingTrip = new ResidentTravelTrip(resident.Id, route, startedAtMinute);
        walkingTrip.Advance(catchUpMinutes, roads);
        resident.CurrentLocationId = walkingTrip.CurrentLocationId;
        if (!walkingTrip.Completed) _walkingTrips[resident.Id] = walkingTrip;
        newEvents.Add(Record(clock, "routine_walk_departed", resident.Id, destinationId, $"{resident.Name} se déplace à pied vers {destinationId}."));
    }

    private static int ScheduledTravelElapsed(Resident resident, WorldClock clock, string destinationId)
    {
        ScheduleEntry? activity = resident.Schedule.Find(clock.Weekday, clock.MinuteOfDay);
        ScheduleEntry? commute = activity?.Activity == ActivityKind.Commute
            ? activity
            : resident.Schedule.Entries
                .Where(entry => entry.Days.HasFlag(clock.Weekday) && entry.Activity == ActivityKind.Commute && entry.LocationId == destinationId && entry.EndMinute <= clock.MinuteOfDay)
                .OrderByDescending(entry => entry.EndMinute)
                .FirstOrDefault();
        return commute is null ? 0 : Math.Max(0, clock.MinuteOfDay - commute.StartMinute);
    }

    private void ApplyActivity(CityWorld city, Resident resident, ScheduleEntry? activity, string destinationId, WorldClock clock, List<WorldEvent> newEvents)
    {
        if (activity is null) return;
        string actionKey = $"{clock.Day}:{resident.Id}:{activity.Activity}:{destinationId}";
        if (!_completedActivityActions.Add(actionKey)) return;
        if (activity.Activity is ActivityKind.GroceryShopping or ActivityKind.Lunch or ActivityKind.RestaurantMeal)
        {
            if (activity.Note.StartsWith("economic-product:", StringComparison.Ordinal) && _economy is not null)
            {
                string productId = activity.Note["economic-product:".Length..];
                if (_economy.TryPurchaseProduct(city, resident, destinationId, productId, clock, out PurchaseRecord? productPurchase))
                {
                    newEvents.Add(Record(clock, "purchase_completed", resident.Id, destinationId,
                        $"{resident.Name} achète {productPurchase!.Quantity} unité(s) de {productPurchase.ItemId} pour {productPurchase.Amount:0.00} €."));
                }
                else
                {
                    newEvents.Add(Record(clock, "purchase_skipped", resident.Id, destinationId,
                        $"{resident.Name} ne peut pas acheter la nourriture nécessaire."));
                }
                return;
            }
            if (!_variability.ShouldPurchase(resident, activity, clock.TotalMinutes))
            {
                resident.Adaptation.RecordMissed(clock.TotalMinutes, $"achat {activity.Activity} non réalisé");
                newEvents.Add(Record(clock, "purchase_skipped", resident.Id, destinationId, $"{resident.Name} renonce à l'achat prévu à {destinationId}."));
                return;
            }
            string? itemId = activity.Activity == ActivityKind.GroceryShopping ? "produits-frais" : "repas-restaurant";
            if (itemId is not null && TryPurchase(city, resident, destinationId, itemId, clock, out PurchaseRecord? purchase))
            {
                purchase = purchase! with { Sequence = ++_purchaseSequence };
                Purchases.Add(purchase);
                newEvents.Add(Record(clock, "purchase_completed", resident.Id, destinationId, $"{resident.Name} achète {purchase.Quantity} unité de {purchase.ItemId} pour {purchase.Amount:0.00} €."));
            }
            else
            {
                newEvents.Add(Record(clock, "purchase_skipped", resident.Id, destinationId, $"{resident.Name} ne réalise pas l'achat prévu à {destinationId}."));
            }
        }
        else if (activity.Activity is ActivityKind.Recreation or ActivityKind.FreeTime)
        {
            newEvents.Add(Record(clock, "leisure_started", resident.Id, destinationId, $"{resident.Name} commence un temps de loisir à {destinationId}."));
        }
        else if (activity.Activity is ActivityKind.Work or ActivityKind.Study or ActivityKind.OnCall)
        {
            newEvents.Add(Record(clock, "work_attendance", resident.Id, destinationId, $"{resident.Name} est présent pour {activity.Activity} à {destinationId}."));
        }
    }

    private static bool TryPurchase(CityWorld city, Resident resident, string buildingId, string itemId, WorldClock clock, out PurchaseRecord? purchase)
    {
        purchase = null;
        if (!city.Buildings.TryGetValue(buildingId, out CityBuilding? building)) return false;
        if (!building.Inventory.TryGetValue(itemId, out int stock) || stock <= 0 || !building.Prices.TryGetValue(itemId, out decimal price) || resident.PersonalCash < price) return false;
        building.Inventory[itemId] = stock - 1;
        resident.PersonalCash -= price;
        resident.Inventory[itemId] = resident.Inventory.TryGetValue(itemId, out int current) ? current + 1 : 1;
        EconomicSimulation.SyncHouseholdAggregate(city, resident.HouseholdId);
        building.BusinessCash += price;
        Organization? organization = city.Organizations.Values.FirstOrDefault(item => item.BuildingId == buildingId);
        if (organization is not null) organization.Cash += price;
        purchase = new PurchaseRecord(0, clock.TotalMinutes, resident.Id, buildingId, itemId, 1, price);
        return true;
    }

    private WorldEvent Record(WorldClock clock, string type, string sourceId, string? targetId, string description)
        => new(++_eventSequence, clock.Day, clock.MinuteOfDay, type, sourceId, targetId, description, false);

    private static string DestinationFor(ScheduleEntry? activity, string homeBuildingId)
        => activity is null ? homeBuildingId : activity.Activity is ActivityKind.Lunch or ActivityKind.RestaurantMeal
            ? activity.SecondaryLocationId ?? activity.LocationId
            : activity.LocationId;

    private static ResidentPresenceState StateFor(ScheduleEntry? activity, string homeBuildingId, string destinationId, string? currentLocationId)
    {
        if (currentLocationId != destinationId) return ResidentPresenceState.Traveling;
        if (destinationId == homeBuildingId) return ResidentPresenceState.AtHome;
        return activity?.Activity switch
        {
            ActivityKind.Work or ActivityKind.Study or ActivityKind.OnCall => ResidentPresenceState.AtWork,
            ActivityKind.GroceryShopping => ResidentPresenceState.Shopping,
            ActivityKind.Recreation or ActivityKind.FreeTime => ResidentPresenceState.Recreation,
            _ => ResidentPresenceState.AtHome
        };
    }

    public void Restore(
        IEnumerable<ResidentTravelTrip> walkingTrips,
        IReadOnlyDictionary<string, string> vehicleTrips,
        IReadOnlyDictionary<string, string> activityKeys,
        IEnumerable<string> completedActivityActions,
        IEnumerable<WorldEvent> events,
        IEnumerable<PurchaseRecord> purchases,
        long eventSequence,
        long purchaseSequence,
        bool initializationPending)
    {
        _walkingTrips.Clear();
        foreach (ResidentTravelTrip trip in walkingTrips) _walkingTrips[trip.ResidentId] = trip;
        _vehicleTrips.Clear();
        foreach (KeyValuePair<string, string> item in vehicleTrips) _vehicleTrips[item.Key] = item.Value;
        _activityKeys.Clear();
        foreach (KeyValuePair<string, string> item in activityKeys) _activityKeys[item.Key] = item.Value;
        _completedActivityActions.Clear();
        foreach (string key in completedActivityActions) _completedActivityActions.Add(key);
        Events.Clear();
        Events.AddRange(events);
        Purchases.Clear();
        Purchases.AddRange(purchases);
        _eventSequence = eventSequence;
        _purchaseSequence = purchaseSequence;
        _initializationPending = initializationPending;
    }

    public void AssignPurchaseSequences()
    {
        for (int index = 0; index < Purchases.Count; index++)
            Purchases[index] = Purchases[index] with { Sequence = index + 1 };
        _purchaseSequence = Purchases.Count;
    }
}
