namespace CrimeTime.Simulation;

/// <summary>
/// Produces non-player deviations from routine. It reads the same world data as
/// the routine system and only changes world state through observable events and
/// explicitly modelled consequences.
/// </summary>
public sealed class DevianceSimulation
{
    private readonly Dictionary<string, int> _lastActions = new(StringComparer.Ordinal);
    private long _eventSequence;

    public DevianceSimulation(NpcVariabilityModel variability)
    {
        _ = variability;
    }

    public List<WorldEvent> Events { get; } = new();
    public long EventSequence => _eventSequence;
    public IReadOnlyDictionary<string, int> LastActions => _lastActions;

    public IReadOnlyList<WorldEvent> Tick(CityWorld city, WorldClock clock, RoadNetwork roads, TrafficSimulation traffic)
    {
        List<WorldEvent> newEvents = new();
        RepairVehicles(city, clock, newEvents);
        EvaluateTraffic(city, clock, roads, traffic, newEvents);
        EvaluateCriminalActivity(city, clock, newEvents);
        EvaluateTerritories(city, clock, newEvents);
        Events.AddRange(newEvents);
        return newEvents;
    }

    public void Restore(IEnumerable<WorldEvent> events, IReadOnlyDictionary<string, int> lastActions, long eventSequence)
    {
        Events.Clear();
        Events.AddRange(events);
        _lastActions.Clear();
        foreach (KeyValuePair<string, int> item in lastActions) _lastActions[item.Key] = item.Value;
        _eventSequence = eventSequence;
    }

    private void RepairVehicles(CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        foreach (Vehicle vehicle in city.Vehicles.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            if (!vehicle.Damaged || vehicle.RepairDueMinute < 0 || clock.TotalMinutes < vehicle.RepairDueMinute) continue;
            vehicle.Damaged = false;
            vehicle.Available = true;
            vehicle.RepairDueMinute = -1;
            newEvents.Add(Record(clock, "vehicle_repaired", vehicle.OwnerId, vehicle.Id,
                $"Le véhicule {vehicle.Id} est de nouveau disponible après réparation.", vehicle.CurrentLocationId));
        }
    }

    private void EvaluateTraffic(CityWorld city, WorldClock clock, RoadNetwork roads, TrafficSimulation traffic, List<WorldEvent> newEvents)
    {
        foreach (VehicleTrip trip in traffic.Trips.Values.OrderBy(item => item.VehicleId, StringComparer.Ordinal))
        {
            if (!city.Vehicles.TryGetValue(trip.VehicleId, out Vehicle? vehicle) || !city.Residents.TryGetValue(vehicle.OwnerId, out Resident? driver)) continue;
            driver.Deviance.Clamp();
            if (driver.Deviance.SpeedingProbability <= 0f && driver.Deviance.SignalViolationProbability <= 0f) continue;
            string? segmentId = CurrentSegmentId(trip, roads);
            if (segmentId is null) continue;
            TrafficRuleObservation rule = TrafficRuleReader.Read(roads, segmentId, clock.TotalMinutes);
            string actionKey = $"traffic:{trip.VehicleId}:{trip.StartedAtMinute}:{segmentId}";
            if (_lastActions.ContainsKey(actionKey)) continue;

            bool speeding = driver.Deviance.SpeedingProbability > 0f;
            bool signalViolation = rule.ControlKind switch
            {
                TrafficControlKind.Stop or TrafficControlKind.Yield => driver.Deviance.SignalViolationProbability > 0f,
                TrafficControlKind.TrafficLight when rule.IsRedLight => driver.Deviance.SignalViolationProbability > 0f,
                _ => false
            };
            if (!speeding && !signalViolation) continue;

            _lastActions[actionKey] = clock.TotalMinutes;
            string locationId = roads.Segments[segmentId].To;
            if (speeding)
                newEvents.Add(Record(clock, "traffic_speeding", driver.Id, vehicle.Id,
                    $"{driver.Name} dépasse la vitesse autorisée sur {segmentId} ({rule.SpeedLimitKmh} km/h).", locationId));
            if (signalViolation)
                newEvents.Add(Record(clock, "traffic_signal_violation", driver.Id, vehicle.Id,
                    $"{driver.Name} ne respecte pas la signalisation {rule.SignId ?? rule.ControlKind.ToString()}.", locationId));

            bool accident = speeding
                && signalViolation
                && (driver.Deviance.AccidentProbability >= 0.5f || driver.Stress >= 70 || driver.Energy <= 20);
            if (!accident) continue;
            vehicle.Available = false;
            vehicle.Damaged = true;
            vehicle.RepairDueMinute = clock.TotalMinutes + 60 + (int)(driver.Deviance.AccidentProbability * 120f);
            vehicle.CurrentLocationId = locationId;
            driver.Stress = Math.Clamp(driver.Stress + 20, 0, 100);
            driver.Adaptation.RecordDisruption(clock.TotalMinutes, "accident de la route");
            traffic.Cancel(vehicle.Id);
            newEvents.Add(Record(clock, "traffic_accident", driver.Id, vehicle.Id,
                $"Le véhicule de {driver.Name} provoque un accident près de {locationId}; une réparation est prévue.", locationId));
        }
    }

    private void EvaluateCriminalActivity(CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        if (clock.MinuteOfDay % 30 != 0) return;
        Dictionary<string, int> occupants = city.Residents.Values
            .Where(resident => resident.CurrentLocationId is not null)
            .GroupBy(resident => resident.CurrentLocationId!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        foreach (Resident resident in city.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            resident.Deviance.Clamp();
            if (resident.Archetype == NpcArchetype.Dealer)
            {
                // Les ventes sont maintenant résolues par EconomicSimulation :
                // présence du vendeur + demande solvable + stock disponible.
            }
            else if (resident.Archetype == NpcArchetype.Pickpocket && resident.CurrentLocationId is not null && occupants.GetValueOrDefault(resident.CurrentLocationId) >= 2)
            {
                string? victimId = city.Residents.Values
                    .Where(other => other.Id != resident.Id && other.CurrentLocationId == resident.CurrentLocationId)
                    .OrderBy(other => other.Id, StringComparer.Ordinal)
                    .Select(other => other.Id)
                    .FirstOrDefault();
                if (victimId is not null && resident.Deviance.CrimeActivityProbability > 0f && MarkAction(resident, $"pickpocket:{resident.CurrentLocationId}", clock))
                    newEvents.Add(Record(clock, "pickpocket_attempt", resident.Id, victimId,
                        $"{resident.Name} tente un vol à la tire sur {victimId}.", resident.CurrentLocationId));
            }
            else if (resident.Archetype is NpcArchetype.GangMember or NpcArchetype.GangLeader)
            {
                string? groupId = city.CriminalGroups.Values.FirstOrDefault(group => group.MemberIds.Contains(resident.Id))?.Id;
                if (groupId is not null && city.Buildings.TryGetValue(resident.CurrentLocationId ?? string.Empty, out CityBuilding? building) && building.ControllingGroupId == groupId && resident.Deviance.CrimeActivityProbability > 0f && MarkAction(resident, $"gang-patrol:{building.Id}", clock))
                    newEvents.Add(Record(clock, "gang_patrol", resident.Id, building.Id,
                        $"{resident.Name} surveille le bâtiment contrôlé par son groupe.", building.Id));
            }
        }
    }

    private void EvaluateTerritories(CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        if (clock.MinuteOfDay % 360 != 0) return;
        CrimePoint[] points = city.CrimePoints.Values.Where(point => point.Active && point.Kind == CrimePointKind.DrugMarket && city.Buildings.ContainsKey(point.BuildingId)).OrderBy(point => point.Id, StringComparer.Ordinal).ToArray();
        for (int firstIndex = 0; firstIndex < points.Length; firstIndex++)
        {
            for (int secondIndex = firstIndex + 1; secondIndex < points.Length; secondIndex++)
            {
                CrimePoint first = points[firstIndex];
                CrimePoint second = points[secondIndex];
                if (first.OwnerGroupId == second.OwnerGroupId || !city.Buildings.TryGetValue(first.BuildingId, out CityBuilding? firstBuilding) || !city.Buildings.TryGetValue(second.BuildingId, out CityBuilding? secondBuilding) || firstBuilding.DistanceTo(secondBuilding) > 20f) continue;
                CriminalGroup? firstGroup = city.CriminalGroups.GetValueOrDefault(first.OwnerGroupId);
                CriminalGroup? secondGroup = city.CriminalGroups.GetValueOrDefault(second.OwnerGroupId);
                if (firstGroup is null || secondGroup is null) continue;
                string actionKey = $"territory:{first.Id}:{second.Id}:{clock.Day}";
                if (_lastActions.ContainsKey(actionKey)) continue;
                float aggression = (firstGroup.Aggression + secondGroup.Aggression) / 2f;
                string sourceId = first.SellerIds.OrderBy(id => id, StringComparer.Ordinal).FirstOrDefault() ?? firstGroup.Id;
                string targetId = second.SellerIds.OrderBy(id => id, StringComparer.Ordinal).FirstOrDefault() ?? secondGroup.Id;
                if (aggression <= 0f) continue;
                _lastActions[actionKey] = clock.TotalMinutes;
                first.Heat = Math.Clamp(first.Heat + 0.12f, 0f, 1f);
                second.Heat = Math.Clamp(second.Heat + 0.12f, 0f, 1f);
                newEvents.Add(Record(clock, "territory_attack", sourceId, targetId,
                    $"Le groupe {firstGroup.Name} attaque le point {second.Id}, jugé trop proche de {first.Id}.", second.BuildingId));
            }
        }
    }

    private bool MarkAction(Resident resident, string purpose, WorldClock clock)
    {
        string key = $"crime:{resident.Id}:{purpose}:{clock.Day}:{clock.MinuteOfDay / 30}";
        if (_lastActions.ContainsKey(key)) return false;
        _lastActions[key] = clock.TotalMinutes;
        return true;
    }

    private static string? CurrentSegmentId(VehicleTrip trip, RoadNetwork roads)
    {
        if (trip.Completed) return null;
        int elapsed = trip.ElapsedMinutes;
        int travelled = 0;
        foreach (string segmentId in trip.Route.Segments)
        {
            RoadSegment segment = roads.Segments[segmentId];
            if (elapsed < travelled + segment.CurrentTravelMinutes) return segmentId;
            travelled += segment.CurrentTravelMinutes;
        }
        return null;
    }

    private WorldEvent Record(WorldClock clock, string type, string sourceId, string? targetId, string description, string? locationId)
        => new(++_eventSequence, clock.Day, clock.MinuteOfDay, type, sourceId, targetId, description, false)
        {
            LocationId = locationId
        };
}
