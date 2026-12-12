using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrimeTime.Simulation;

public static class SimulationPersistence
{
    public const int CurrentVersion = 12;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static void Save(CitySimulationRuntime runtime, string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Le chemin de sauvegarde est vide.", nameof(path));
        string fullPath = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(fullPath);
        if (directory is not null) Directory.CreateDirectory(directory);
        SimulationSaveData data = Capture(runtime);
        File.WriteAllText(fullPath, JsonSerializer.Serialize(data, JsonOptions));
    }

    public static void LoadInto(CitySimulationRuntime runtime, string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Le chemin de sauvegarde est vide.", nameof(path));
        string json = File.ReadAllText(Path.GetFullPath(path));
        SimulationSaveData data = JsonSerializer.Deserialize<SimulationSaveData>(json, JsonOptions)
            ?? throw new InvalidDataException("Le fichier de sauvegarde est vide ou invalide.");
        if (data.Version != CurrentVersion) throw new InvalidDataException($"Version de sauvegarde {data.Version} inconnue; version attendue : {CurrentVersion}.");
        Restore(runtime, data);
    }

    private static SimulationSaveData Capture(CitySimulationRuntime runtime)
    {
        CityWorld city = runtime.City;
        return new SimulationSaveData(
            CurrentVersion,
            runtime.Clock.TotalMinutes,
            city.Residents.Values.Select(resident => new ResidentStateData(
                resident.Id,
                resident.Occupation,
                resident.CurrentLocationId,
                resident.LocationManualOverride,
                resident.WorkplaceBuildingId,
                resident.EmployerOrganizationId,
                resident.VehicleId,
                resident.Energy,
                resident.Stress,
                resident.Suspicion,
                resident.PersonalCash,
                resident.PhoneNumber,
                resident.PhoneEnabled,
                resident.Incapacitated,
                resident.Handcuffed,
                resident.HasReportedAbsence,
                resident.AwayFromCity,
                resident.ExternalLocationId,
                resident.PresenceState,
                resident.RelationshipIds.ToArray(),
                resident.KnownObjectIds.ToArray(),
                resident.RoutineLocationIds.ToArray(),
                resident.Vacations.ToArray(),
                resident.EmploymentHistory.Select(employment => new EmploymentRecordStateData(
                    employment.OrganizationId,
                    employment.BuildingId,
                    employment.Occupation,
                    employment.StartedAtMinute,
                    employment.EndedAtMinute)).ToArray(),
                new BehaviorProfileStateData(
                    resident.Behavior.RoutineCompliance,
                    resident.Behavior.Punctuality,
                    resident.Behavior.PurchaseReliability,
                    resident.Behavior.Adaptability,
                    resident.Behavior.StressSensitivity,
                    resident.Behavior.MaximumDepartureDelayMinutes),
                new AdaptationStateData(
                    resident.Adaptation.MissedActivities,
                    resident.Adaptation.DelayedDepartures,
                    resident.Adaptation.PlanAdjustments,
                    resident.Adaptation.Disruptions,
                    resident.Adaptation.LastAdaptationMinute,
                    resident.Adaptation.DisruptionLevel,
                    resident.Adaptation.LastReason),
                resident.Schedule.Entries.ToArray(),
                resident.Archetype,
                new DevianceProfileStateData(
                    resident.Deviance.SpeedingProbability,
                    resident.Deviance.SignalViolationProbability,
                    resident.Deviance.AccidentProbability,
                    resident.Deviance.CrimeActivityProbability,
                    resident.Deviance.AggressionProbability),
                new EconomicStateData(
                    resident.Economy.DailyWage,
                    resident.Economy.DailyFoodNeed,
                    resident.Economy.FoodUnits,
                    resident.Economy.FoodCapacity,
                    resident.Economy.FoodRestockThreshold,
                    resident.Economy.WeeklyRentShare,
                    resident.Economy.RentArrears,
                    resident.Economy.LastFoodConsumptionDay,
                    resident.Economy.LastRentWeek,
                    resident.Economy.LastFoodShortageDay,
                    resident.Economy.DailyDrugDemandUnits,
                    resident.Economy.DrugDemandUnits,
                    resident.Economy.LastWagePaidDay,
                resident.Economy.LastDrugDemandDay),
                resident.Inventory.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
                resident.ProductThresholds.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
                resident.AvoidedLocationsUntil.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal))).ToArray(),
            city.Buildings.Values.Select(building => new BuildingStateData(
                building.Id,
                building.PositionX,
                building.PositionY,
                building.Width,
                building.Depth,
                building.Security,
                building.OpenToPublic,
                building.OpeningMinute,
                building.ClosingMinute,
                building.EmployeeIds.ToArray(),
                building.ResidentIds.ToArray(),
                building.VehicleIds.ToArray(),
                building.SecurityDeviceIds.ToArray(),
                building.ObjectIds.ToArray(),
                building.Inventory.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
                building.Prices.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
                building.ControllingGroupId,
                building.BusinessCash)).ToArray(),
            city.Households.Values.Select(household => new HouseholdStateData(
                household.Id,
                household.ResidentIds.ToArray(),
                household.Cash,
                household.Inventory.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
                household.FoodUnits,
                household.FoodCapacity,
                household.FoodRestockThreshold,
                household.WeeklyRent,
                household.RentArrears,
                household.LastFoodConsumptionDay,
                household.LastRentWeek,
                household.LastFoodShortageDay,
                household.ProductThresholds.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal))).ToArray(),
            city.Organizations.Values.Select(organization => new OrganizationStateData(organization.Id, organization.MemberIds.ToArray(), organization.ManagerResidentId, organization.Cash, organization.Security)).ToArray(),
            city.Vehicles.Values.Select(vehicle => new VehicleStateData(vehicle.Id, vehicle.CurrentLocationId, vehicle.Available, vehicle.Locked, vehicle.Damaged, vehicle.RepairDueMinute)).ToArray(),
            city.Objects.Values.Select(cityObject => new ObjectStateData(cityObject.Id, cityObject.LocationId, cityObject.CarrierId, cityObject.Stolen)).ToArray(),
            city.SecurityDevices.Values.Select(device => new DeviceStateData(device.Id, device.Active, device.Bypassed)).ToArray(),
            runtime.Roads.Segments.Values.Select(segment => new RoadStateData(segment.Id, segment.TrafficDensity, segment.Closed)).ToArray(),
            runtime.Traffic.Trips.Values.Select(trip => new VehicleTripStateData(
                trip.VehicleId,
                trip.Route.Locations.ToArray(),
                trip.Route.Segments.ToArray(),
                trip.Route.EstimatedMinutes,
                trip.StartedAtMinute,
                trip.ElapsedMinutes,
                trip.CurrentLocationId,
                trip.Completed)).ToArray(),
            runtime.Routines.WalkingTrips.Values.Select(trip => new ResidentTravelTripStateData(
                trip.ResidentId,
                trip.Route.Locations.ToArray(),
                trip.Route.Segments.ToArray(),
                trip.Route.EstimatedMinutes,
                trip.StartedAtMinute,
                trip.ElapsedMinutes,
                trip.CurrentLocationId,
                trip.Completed)).ToArray(),
            runtime.Routines.VehicleTrips.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
            runtime.Routines.ActivityKeys.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
            runtime.Routines.CompletedActivityActions.ToArray(),
            runtime.Routines.Events.ToArray(),
            runtime.Routines.Purchases.ToArray(),
            runtime.Routines.EventSequence,
            runtime.Routines.PurchaseSequence,
            runtime.Routines.InitializationPending,
            runtime.Absence.Cases.Values.Select(absence => new AbsenceCaseStateData(
                absence.Id,
                absence.ResidentId,
                absence.WorkplaceId,
                absence.DetectedMinute,
                absence.Stage,
                absence.LastCallerId,
                absence.PoliceIncident?.Id)).ToArray(),
            runtime.Absence.Events.ToArray(),
            runtime.Safety.Incidents.Select(incident => new IncidentStateData(
                incident.Id,
                incident.SourceOperationId,
                incident.BuildingId,
                incident.ReportedMinute,
                incident.ResponseDueMinute,
                incident.ArrivalMinute,
                incident.State,
                incident.ParentEventId,
                incident.CausalChainId)).ToArray(),
            runtime.PoliceTracking.Signals.Values.ToArray(),
            runtime.Events.Events.ToArray(),
            runtime.Knowledge.ForAll().ToArray(),
            runtime.Cognition.Actions.Select(ToSaveData).ToArray(),
            runtime.Cognition.LastThinkMinutes.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
            runtime.Cognition.EventSequence,
            runtime.Cognition.Brain.CaptureState(),
            runtime.Junctions.Events.ToArray(),
            runtime.Junctions.Policy.CaptureState(),
            runtime.Junctions.EventSequence,
            runtime.Flows.LastLocations.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
            runtime.Flows.Events.ToArray(),
            runtime.Flows.EventSequence,
            runtime.InformationMarket.Offers.ToArray(),
            runtime.InformationMarket.Transactions.ToArray(),
            runtime.InformationMarket.Events.ToArray(),
            runtime.InformationMarket.Offers.Select(offer => ParseSequence(offer.Id, "info-offer-")).DefaultIfEmpty().Max(),
            runtime.InformationMarket.Transactions.Select(transaction => transaction.Sequence).DefaultIfEmpty().Max(),
            runtime.InformationMarket.Events.Select(worldEvent => worldEvent.Sequence).DefaultIfEmpty().Max(),
            runtime.Variability.Seed,
            runtime.Variability.Enabled,
            runtime.Deviance.Events.ToArray(),
            runtime.Deviance.LastActions.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
            runtime.Deviance.EventSequence,
            city.CriminalGroups.Values.Select(group => new CriminalGroupStateData(group.Id, group.MemberIds.ToArray(), group.OwnedBuildingIds.ToArray(), group.Aggression, group.Cash)).ToArray(),
            city.CrimePoints.Values.Select(point => new CrimePointStateData(
                point.Id,
                point.OwnerGroupId,
                point.SellerIds.ToArray(),
                point.Active,
                point.Heat,
                point.ProductId,
                point.Stock,
                point.RestockBatch,
                point.RestockThreshold,
                point.UnitPrice,
                point.WholesaleUnitCost,
                point.LastStockoutDay)).ToArray(),
            city.ProductSupplyRules.Values.ToArray(),
            runtime.Economy.Events.ToArray(),
            runtime.Economy.FoodPurchases.ToArray(),
            runtime.Economy.EventSequence,
            runtime.Economy.PurchaseSequence,
            city.SocialRelations.Values.Select(relation => new SocialRelationStateData(
                relation.Id,
                relation.RelationshipId,
                relation.SourceResidentId,
                relation.TargetResidentId,
                relation.Kind,
                relation.Strength,
                relation.Opinion,
                relation.Trust,
                relation.Respect,
                relation.Fear,
                relation.InteractionCount,
                relation.LastUpdatedMinute)).ToArray(),
            runtime.Social.Events.ToArray(),
            runtime.Social.EventSequence,
            runtime.Causality.Pending.Select(item => new CausalPendingStateData(
                item.Id,
                item.ExecuteAtMinute,
                item.ParentEventId,
                item.CausalChainId,
                item.Type,
                item.SourceNpcId,
                item.TargetNpcId,
                item.Description,
                item.PublicInformation,
                item.LocationId)).ToArray(),
            runtime.Causality.Events.ToArray(),
            runtime.Causality.ObservedEventIds.ToArray(),
            runtime.Causality.EventSequence,
            runtime.Causality.ScheduleSequence,
            runtime.Reactions.Decisions.Select(item => new NpcReactionDecisionStateData(
                item.ObserverId,
                item.EventId,
                item.EventType,
                item.Perception.Event,
                item.Perception.Tags.ToArray(),
                item.Perception.Visibility,
                item.Perception.Reliability,
                item.Perception.IsSource,
                item.Perception.IsTarget,
                item.Perception.IsCoLocated,
                item.Perception.IsKnownThroughMemory,
                item.Appraisal.Threat,
                item.Appraisal.Harm,
                item.Appraisal.Opportunity,
                item.Appraisal.Urgency,
                item.Appraisal.SocialRelevance,
                item.Appraisal.Confidence,
                item.Appraisal.Explanation,
                item.SelectedReaction,
                item.SelectedScore,
                item.Candidates.Select(candidate => new NpcReactionCandidateStateData(candidate.Kind, candidate.Score, candidate.Reason)).ToArray(),
                item.DecidedAtMinute)).ToArray(),
            runtime.Reactions.Events.ToArray(),
            runtime.Reactions.ObservedEventKeys.ToArray(),
            runtime.Reactions.Evaluations,
            runtime.Reactions.EventSequence,
            runtime.Consequences.Events.ToArray(),
            runtime.Consequences.AppliedEventKeys.ToArray(),
            runtime.Consequences.EventSequence,
            runtime.Reactions.Brain.CaptureState(),
            runtime.Institutions.Units.Select(unit => new InstitutionUnitStateData(
                unit.Id,
                unit.CurrentLocationId,
                unit.State,
                unit.AssignedRequestId,
                unit.AvailableAtMinute,
                unit.PatrolIndex,
                unit.LastPatrolMinute)).ToArray(),
            runtime.Institutions.Requests.Select(request => new InstitutionRequestStateData(
                request.Id,
                request.Service,
                request.Severity,
                request.SourceEventId,
                request.LocationId,
                request.TargetId,
                request.Description,
                request.ReportedAtMinute,
                request.State,
                request.AssignedUnitId,
                request.ExpectedArrivalMinute,
                request.ArrivedAtMinute,
                request.ResolvedAtMinute,
                request.RouteSignature,
                request.CausalChainId,
                request.ReportedEventId,
                request.LastEventId)).ToArray(),
            runtime.Institutions.Events.ToArray(),
            runtime.Institutions.ObservedEventKeys.ToArray(),
            runtime.Institutions.EventSequence,
            runtime.Institutions.RequestSequence,
            runtime.Knowledge.ArchiveSummaries.ToArray(),
            runtime.Reactions.Training.CaptureState(),
            runtime.MemorySegments.CaptureState());
    }

    private static void Restore(CitySimulationRuntime runtime, SimulationSaveData data)
    {
        RestoreCity(runtime.City, data);
        runtime.Clock.RestoreTotalMinutes(data.ClockTotalMinutes);

        SecurityIncident[] incidents = data.Incidents
            .Select(incident => SecurityIncident.Restore(
                incident.Id,
                incident.SourceOperationId,
                incident.BuildingId,
                incident.ReportedMinute,
                incident.ResponseDueMinute,
                incident.ArrivalMinute,
                incident.State,
                incident.ParentEventId,
                incident.CausalChainId))
            .ToArray();
        runtime.Safety.Restore(incidents);

        Dictionary<string, SecurityIncident> incidentsById = incidents.ToDictionary(incident => incident.Id, StringComparer.Ordinal);
        AbsenceCase[] absenceCases = data.AbsenceCases.Select(absenceData =>
        {
            var absence = new AbsenceCase(absenceData.Id, absenceData.ResidentId, absenceData.WorkplaceId, absenceData.DetectedMinute)
            {
                Stage = absenceData.Stage,
                LastCallerId = absenceData.LastCallerId,
                PoliceIncident = absenceData.PoliceIncidentId is not null && incidentsById.TryGetValue(absenceData.PoliceIncidentId, out SecurityIncident? incident) ? incident : null
            };
            return absence;
        }).ToArray();
        runtime.Absence.Restore(absenceCases, data.AbsenceEvents);

        runtime.Roads.Clear();
        RoadNetworkBuilder.Build(runtime.City, runtime.Roads);
        foreach (RoadStateData roadData in data.Roads)
        {
            RoadSegment road = Require(runtime.Roads.Segments, roadData.Id, "segment routier");
            road.TrafficDensity = Math.Clamp(roadData.TrafficDensity, 0f, 1f);
            road.Closed = roadData.Closed;
        }

        VehicleTrip[] trips = data.Trips.Select(tripData =>
        {
            if (!runtime.City.Vehicles.ContainsKey(tripData.VehicleId)) throw new InvalidDataException($"Véhicule de trajet inconnu : {tripData.VehicleId}.");
            var route = new RoutePlan(tripData.Locations, tripData.Segments, tripData.EstimatedMinutes);
            var trip = new VehicleTrip(tripData.VehicleId, route, tripData.StartedAtMinute);
            trip.RestoreProgress(tripData.ElapsedMinutes, tripData.CurrentLocationId, tripData.Completed);
            return trip;
        }).ToArray();
        runtime.Traffic.Restore(trips);
        foreach (VehicleTrip trip in trips) runtime.City.Vehicles[trip.VehicleId].CurrentLocationId = trip.CurrentLocationId;

        ResidentTravelTrip[] walkingTrips = data.RoutineWalkingTrips.Select(tripData =>
        {
            if (!runtime.City.Residents.ContainsKey(tripData.ResidentId)) throw new InvalidDataException($"Résident de trajet inconnu : {tripData.ResidentId}.");
            var route = new RoutePlan(tripData.Locations, tripData.Segments, tripData.EstimatedMinutes);
            var trip = new ResidentTravelTrip(tripData.ResidentId, route, tripData.StartedAtMinute);
            trip.RestoreProgress(tripData.ElapsedMinutes, tripData.CurrentLocationId, tripData.Completed);
            return trip;
        }).ToArray();
        runtime.Routines.Restore(
            walkingTrips,
            data.RoutineVehicleTrips,
            data.RoutineActivityKeys,
            data.CompletedActivityActions,
            data.RoutineEvents,
            data.Purchases,
            data.RoutineEventSequence,
            data.RoutinePurchaseSequence,
            data.RoutineInitializationPending);

        runtime.PoliceTracking.Restore(data.TrackingSignals);
        runtime.Events.Restore(data.WorldEvents);
        runtime.CausalLedger.Rebuild(data.WorldEvents);
        if (data.MemorySegments is not null)
            runtime.MemorySegments.Restore(data.MemorySegments);
        else
            runtime.MemorySegments.Rebuild(data.WorldEvents, data.ClockTotalMinutes);
        runtime.Knowledge.Restore(data.Memories, data.KnowledgeArchives ?? Array.Empty<NpcKnowledgeArchiveSummary>());
        runtime.Cognition.Brain.RestoreState(data.BrainState);
        runtime.Cognition.Restore(data.CognitiveActions.Select(FromSaveData), data.LastThinkMinutes, data.CognitionSequence);
        runtime.Junctions.Restore(data.JunctionEvents, data.JunctionPolicyState, data.JunctionEventSequence);
        runtime.Flows.Restore(data.FlowLastLocations, data.FlowEvents, data.FlowEventSequence);
        runtime.InformationMarket.Restore(data.InformationOffers, data.InformationTransactions, data.InformationEvents,
            data.InformationOfferSequence, data.InformationTransactionSequence, data.InformationEventSequence);
        runtime.Deviance.Restore(data.DevianceEvents, data.DevianceLastActions, data.DevianceSequence);
        runtime.Economy.Restore(data.EconomicEvents, data.EconomicFoodPurchases, data.EconomicEventSequence, data.EconomicPurchaseSequence);
        runtime.Social.Restore(data.SocialEvents, data.SocialEventSequence);
        runtime.Causality.Restore(
            data.CausalPending.Select(item => new ScheduledCausalEvent(
                item.Id,
                item.ExecuteAtMinute,
                item.ParentEventId,
                item.CausalChainId,
                item.Type,
                item.SourceNpcId,
                item.TargetNpcId,
                item.Description,
                item.PublicInformation,
                item.LocationId)),
            data.CausalEvents,
            data.CausalObservedEventIds,
            data.CausalEventSequence,
            data.CausalScheduleSequence);
        runtime.Reactions.Restore(
            data.ReactionDecisions.Select(item => new NpcReactionDecision(
                item.ObserverId,
                item.EventId,
                item.EventType,
                new NpcEventPerception(
                    item.ObserverId,
                    item.Event,
                    item.Tags,
                    item.Visibility,
                    item.Reliability,
                    item.IsSource,
                    item.IsTarget,
                    item.IsCoLocated,
                    item.IsKnownThroughMemory),
                new NpcEventAppraisal(
                    item.Threat,
                    item.Harm,
                    item.Opportunity,
                    item.Urgency,
                    item.SocialRelevance,
                    item.Confidence,
                    item.Explanation),
                item.SelectedReaction,
                item.SelectedScore,
                item.Candidates.Select(candidate => new NpcReactionCandidate(candidate.Kind, candidate.Score, candidate.Reason)).ToArray(),
                item.DecidedAtMinute)),
            data.ReactionEvents,
            data.ReactionObservedEventKeys,
            data.ReactionEvaluations,
            data.ReactionEventSequence);
        runtime.Consequences.Restore(data.ConsequenceEvents, data.ConsequenceAppliedEventKeys, data.ConsequenceEventSequence);
        runtime.Reactions.Brain.RestoreState(data.ReactionBrainState);
        runtime.Reactions.Training.RestoreState(data.ReactionTrainingState ?? new MlpTrainingBuffer("npc-reaction", 12).CaptureState());
        runtime.Institutions.Restore(
            data.InstitutionUnits,
            data.InstitutionRequests,
            data.InstitutionEvents,
            data.InstitutionObservedEventKeys,
            data.InstitutionEventSequence,
            data.InstitutionRequestSequence);
        runtime.Variability.RestoreConfiguration(data.VariabilitySeed, data.VariabilityEnabled);
        runtime.ResetPublicationCursors();
    }

    private static void RestoreCity(CityWorld city, SimulationSaveData data)
    {
        foreach (ResidentStateData state in data.Residents)
        {
            Resident resident = Require(city.Residents, state.Id, "habitant");
            resident.Occupation = state.Occupation;
            resident.CurrentLocationId = state.CurrentLocationId;
            resident.LocationManualOverride = state.LocationManualOverride;
            resident.WorkplaceBuildingId = state.WorkplaceBuildingId;
            resident.EmployerOrganizationId = state.EmployerOrganizationId;
            resident.VehicleId = state.VehicleId;
            resident.Energy = state.Energy;
            resident.Stress = state.Stress;
            resident.Suspicion = state.Suspicion;
            resident.PersonalCash = state.PersonalCash;
            resident.PhoneNumber = state.PhoneNumber;
            resident.PhoneEnabled = state.PhoneEnabled;
            resident.Incapacitated = state.Incapacitated;
            resident.Handcuffed = state.Handcuffed;
            resident.HasReportedAbsence = state.HasReportedAbsence;
            resident.AwayFromCity = state.AwayFromCity;
            resident.ExternalLocationId = state.ExternalLocationId;
            resident.PresenceState = state.PresenceState;
            Replace(resident.RelationshipIds, state.RelationshipIds);
            Replace(resident.KnownObjectIds, state.KnownObjectIds);
            Replace(resident.RoutineLocationIds, state.RoutineLocationIds);
            resident.Vacations.Clear();
            resident.Vacations.AddRange(state.Vacations);
            resident.EmploymentHistory.Clear();
            foreach (EmploymentRecordStateData employment in state.EmploymentHistory)
                resident.EmploymentHistory.Add(EmploymentRecord.Restore(
                    employment.OrganizationId,
                    employment.BuildingId,
                    employment.Occupation,
                    employment.StartedAtMinute,
                    employment.EndedAtMinute));
            resident.Behavior.RoutineCompliance = state.Behavior.RoutineCompliance;
            resident.Behavior.Punctuality = state.Behavior.Punctuality;
            resident.Behavior.PurchaseReliability = state.Behavior.PurchaseReliability;
            resident.Behavior.Adaptability = state.Behavior.Adaptability;
            resident.Behavior.StressSensitivity = state.Behavior.StressSensitivity;
            resident.Behavior.MaximumDepartureDelayMinutes = state.Behavior.MaximumDepartureDelayMinutes;
            resident.Behavior.Clamp();
            resident.Adaptation.Restore(
                state.Adaptation.MissedActivities,
                state.Adaptation.DelayedDepartures,
                state.Adaptation.PlanAdjustments,
                state.Adaptation.Disruptions,
                state.Adaptation.LastAdaptationMinute,
                state.Adaptation.DisruptionLevel,
                state.Adaptation.LastReason);
            resident.Schedule.Clear();
            foreach (ScheduleEntry entry in state.Schedule) resident.Schedule.Add(entry);
            resident.Archetype = state.Archetype;
            resident.Deviance.SpeedingProbability = state.Deviance.SpeedingProbability;
            resident.Deviance.SignalViolationProbability = state.Deviance.SignalViolationProbability;
            resident.Deviance.AccidentProbability = state.Deviance.AccidentProbability;
            resident.Deviance.CrimeActivityProbability = state.Deviance.CrimeActivityProbability;
            resident.Deviance.AggressionProbability = state.Deviance.AggressionProbability;
            resident.Deviance.Clamp();
            resident.Economy.DailyWage = state.Economy.DailyWage;
            resident.Economy.DailyFoodNeed = state.Economy.DailyFoodNeed;
            resident.Economy.FoodUnits = state.Economy.FoodUnits;
            resident.Economy.FoodCapacity = state.Economy.FoodCapacity;
            resident.Economy.FoodRestockThreshold = state.Economy.FoodRestockThreshold;
            resident.Economy.WeeklyRentShare = state.Economy.WeeklyRentShare;
            resident.Economy.RentArrears = state.Economy.RentArrears;
            resident.Economy.LastFoodConsumptionDay = state.Economy.LastFoodConsumptionDay;
            resident.Economy.LastRentWeek = state.Economy.LastRentWeek;
            resident.Economy.LastFoodShortageDay = state.Economy.LastFoodShortageDay;
            resident.Economy.DailyDrugDemandUnits = state.Economy.DailyDrugDemandUnits;
            resident.Economy.DrugDemandUnits = state.Economy.DrugDemandUnits;
            resident.Economy.LastWagePaidDay = state.Economy.LastWagePaidDay;
            resident.Economy.LastDrugDemandDay = state.Economy.LastDrugDemandDay;
            resident.Economy.Clamp();
            Replace(resident.Inventory, state.Inventory);
            Replace(resident.ProductThresholds, state.ProductThresholds);
            Replace(resident.AvoidedLocationsUntil, state.AvoidedLocationsUntil);
        }
        foreach (BuildingStateData state in data.Buildings)
        {
            CityBuilding building = Require(city.Buildings, state.Id, "bâtiment");
            building.PositionX = state.PositionX;
            building.PositionY = state.PositionY;
            building.Width = state.Width;
            building.Depth = state.Depth;
            building.Security = state.Security;
            building.OpenToPublic = state.OpenToPublic;
            building.OpeningMinute = state.OpeningMinute;
            building.ClosingMinute = state.ClosingMinute;
            Replace(building.EmployeeIds, state.EmployeeIds);
            Replace(building.ResidentIds, state.ResidentIds);
            Replace(building.VehicleIds, state.VehicleIds);
            Replace(building.SecurityDeviceIds, state.SecurityDeviceIds);
            Replace(building.ObjectIds, state.ObjectIds);
            Replace(building.Inventory, state.Inventory);
            Replace(building.Prices, state.Prices);
            building.ControllingGroupId = state.ControllingGroupId;
            building.BusinessCash = state.BusinessCash;
        }
        foreach (HouseholdStateData state in data.Households)
        {
            Household household = Require(city.Households, state.Id, "foyer");
            household.Cash = state.Cash;
            Replace(household.ResidentIds, state.ResidentIds);
            Replace(household.Inventory, state.Inventory);
            household.FoodUnits = state.FoodUnits;
            household.FoodCapacity = state.FoodCapacity;
            household.FoodRestockThreshold = state.FoodRestockThreshold;
            household.WeeklyRent = state.WeeklyRent;
            household.RentArrears = state.RentArrears;
            household.LastFoodConsumptionDay = state.LastFoodConsumptionDay;
            household.LastRentWeek = state.LastRentWeek;
            household.LastFoodShortageDay = state.LastFoodShortageDay;
            Replace(household.ProductThresholds, state.ProductThresholds);
        }
        foreach (OrganizationStateData state in data.Organizations)
        {
            Organization organization = Require(city.Organizations, state.Id, "organisation");
            organization.ManagerResidentId = state.ManagerResidentId;
            organization.Cash = state.Cash;
            organization.Security = state.Security;
            Replace(organization.MemberIds, state.MemberIds);
        }
        foreach (VehicleStateData state in data.Vehicles)
        {
            Vehicle vehicle = Require(city.Vehicles, state.Id, "véhicule");
            vehicle.CurrentLocationId = state.CurrentLocationId;
            vehicle.Available = state.Available;
            vehicle.Locked = state.Locked;
            vehicle.Damaged = state.Damaged;
            vehicle.RepairDueMinute = state.RepairDueMinute;
        }
        foreach (ObjectStateData state in data.Objects)
        {
            CityObject cityObject = Require(city.Objects, state.Id, "objet");
            cityObject.LocationId = state.LocationId;
            cityObject.CarrierId = state.CarrierId;
            cityObject.Stolen = state.Stolen;
        }
        foreach (DeviceStateData state in data.Devices)
        {
            SecurityDevice device = Require(city.SecurityDevices, state.Id, "dispositif");
            device.Active = state.Active;
            device.Bypassed = state.Bypassed;
        }
        foreach (CriminalGroupStateData state in data.CriminalGroups)
        {
            CriminalGroup group = Require(city.CriminalGroups, state.Id, "groupe criminel");
            Replace(group.MemberIds, state.MemberIds);
            Replace(group.OwnedBuildingIds, state.OwnedBuildingIds);
            group.Aggression = Math.Clamp(state.Aggression, 0f, 1f);
            group.Cash = Math.Max(0m, state.Cash);
        }
        foreach (CrimePointStateData state in data.CrimePoints)
        {
            CrimePoint point = Require(city.CrimePoints, state.Id, "point criminel");
            point.OwnerGroupId = state.OwnerGroupId;
            Replace(point.SellerIds, state.SellerIds);
            point.Active = state.Active;
            point.Heat = Math.Clamp(state.Heat, 0f, 1f);
            point.ProductId = state.ProductId;
            point.Stock = state.Stock;
            point.RestockBatch = state.RestockBatch;
            point.RestockThreshold = state.RestockThreshold;
            point.UnitPrice = state.UnitPrice;
            point.WholesaleUnitCost = state.WholesaleUnitCost;
            point.LastStockoutDay = state.LastStockoutDay;
            point.Clamp();
        }
        city.ProductSupplyRules.Clear();
        foreach (ProductSupplyRule rule in data.ProductSupplyRules)
            city.ProductSupplyRules[rule.ProductId] = rule;
        city.SocialRelations.Clear();
        foreach (SocialRelationStateData state in data.SocialRelations)
        {
            SocialRelationState relation = city.EnsureSocialRelation(state.SourceResidentId, state.TargetResidentId, state.Kind, state.Strength, state.RelationshipId);
            relation.Restore(state.Opinion, state.Trust, state.Respect, state.Fear, state.InteractionCount, state.LastUpdatedMinute);
        }
    }

    private static CognitiveActionStateData ToSaveData(CognitiveAction action)
        => new(action.NpcId, action.Intent, action.TargetId, new NpcInferenceStateData(
            action.Inference.Intent,
            action.Inference.AnomalyProbability,
            action.Inference.ErrorProbability,
            action.Inference.ConcernProbability,
            action.Inference.Confidence,
            action.Inference.IntentProbabilities.Select(item => new IntentProbabilityStateData(item.Key, item.Value)).ToArray()), action.Event);

    private static CognitiveAction FromSaveData(CognitiveActionStateData action)
        => new(action.NpcId, action.Intent, action.TargetId, new NpcInference(
            action.Inference.Intent,
            action.Inference.AnomalyProbability,
            action.Inference.ErrorProbability,
            action.Inference.ConcernProbability,
            action.Inference.Confidence,
            action.Inference.IntentProbabilities.ToDictionary(item => item.Intent, item => item.Probability)), action.Event);

    private static T Require<T>(IReadOnlyDictionary<string, T> values, string id, string kind)
        => values.TryGetValue(id, out T? value) ? value : throw new InvalidDataException($"{kind} inconnu dans la sauvegarde : {id}.");

    private static void Replace<T>(ICollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (T value in values) target.Add(value);
    }

    private static long ParseSequence(string value, string prefix)
        => value.StartsWith(prefix, StringComparison.Ordinal) && long.TryParse(value[prefix.Length..], out long sequence) ? sequence : 0;
}

public sealed record SimulationSaveData(
    int Version,
    int ClockTotalMinutes,
    ResidentStateData[] Residents,
    BuildingStateData[] Buildings,
    HouseholdStateData[] Households,
    OrganizationStateData[] Organizations,
    VehicleStateData[] Vehicles,
    ObjectStateData[] Objects,
    DeviceStateData[] Devices,
    RoadStateData[] Roads,
    VehicleTripStateData[] Trips,
    ResidentTravelTripStateData[] RoutineWalkingTrips,
    Dictionary<string, string> RoutineVehicleTrips,
    Dictionary<string, string> RoutineActivityKeys,
    string[] CompletedActivityActions,
    WorldEvent[] RoutineEvents,
    PurchaseRecord[] Purchases,
    long RoutineEventSequence,
    long RoutinePurchaseSequence,
    bool RoutineInitializationPending,
    AbsenceCaseStateData[] AbsenceCases,
    WorldEvent[] AbsenceEvents,
    IncidentStateData[] Incidents,
    LastKnownSignal[] TrackingSignals,
    StoredWorldEvent[] WorldEvents,
    NpcMemory[] Memories,
    CognitiveActionStateData[] CognitiveActions,
    Dictionary<string, int> LastThinkMinutes,
    long CognitionSequence,
    NpcMlpBrainState BrainState,
    WorldEvent[] JunctionEvents,
    MlpJunctionPolicyState JunctionPolicyState,
    long JunctionEventSequence,
    Dictionary<string, string?> FlowLastLocations,
    WorldEvent[] FlowEvents,
    long FlowEventSequence,
    InformationOffer[] InformationOffers,
    InformationTransaction[] InformationTransactions,
    WorldEvent[] InformationEvents,
    long InformationOfferSequence,
    long InformationTransactionSequence,
    long InformationEventSequence,
    int VariabilitySeed,
    bool VariabilityEnabled,
    WorldEvent[] DevianceEvents,
    Dictionary<string, int> DevianceLastActions,
    long DevianceSequence,
    CriminalGroupStateData[] CriminalGroups,
    CrimePointStateData[] CrimePoints,
    ProductSupplyRule[] ProductSupplyRules,
    WorldEvent[] EconomicEvents,
    PurchaseRecord[] EconomicFoodPurchases,
    long EconomicEventSequence,
    long EconomicPurchaseSequence,
    SocialRelationStateData[] SocialRelations,
    WorldEvent[] SocialEvents,
    long SocialEventSequence,
    CausalPendingStateData[] CausalPending,
    WorldEvent[] CausalEvents,
    string[] CausalObservedEventIds,
    long CausalEventSequence,
    long CausalScheduleSequence,
    NpcReactionDecisionStateData[] ReactionDecisions,
    WorldEvent[] ReactionEvents,
    string[] ReactionObservedEventKeys,
    int ReactionEvaluations,
    long ReactionEventSequence,
    WorldEvent[] ConsequenceEvents,
    string[] ConsequenceAppliedEventKeys,
    long ConsequenceEventSequence,
    NpcReactionBrainState ReactionBrainState,
    InstitutionUnitStateData[] InstitutionUnits,
    InstitutionRequestStateData[] InstitutionRequests,
    WorldEvent[] InstitutionEvents,
    string[] InstitutionObservedEventKeys,
    long InstitutionEventSequence,
    long InstitutionRequestSequence,
    NpcKnowledgeArchiveSummary[]? KnowledgeArchives,
    MlpTrainingBufferState? ReactionTrainingState,
    WorldMemorySegmentStoreState? MemorySegments);

public sealed record ResidentStateData(
    string Id,
    OccupationKind Occupation,
    string? CurrentLocationId,
    bool LocationManualOverride,
    string? WorkplaceBuildingId,
    string? EmployerOrganizationId,
    string? VehicleId,
    int Energy,
    int Stress,
    int Suspicion,
    decimal PersonalCash,
    string PhoneNumber,
    bool PhoneEnabled,
    bool Incapacitated,
    bool Handcuffed,
    bool HasReportedAbsence,
    bool AwayFromCity,
    string? ExternalLocationId,
    ResidentPresenceState PresenceState,
    string[] RelationshipIds,
    string[] KnownObjectIds,
    string[] RoutineLocationIds,
    VacationPeriod[] Vacations,
    EmploymentRecordStateData[] EmploymentHistory,
    BehaviorProfileStateData Behavior,
    AdaptationStateData Adaptation,
    ScheduleEntry[] Schedule,
    NpcArchetype Archetype,
    DevianceProfileStateData Deviance,
    EconomicStateData Economy,
    Dictionary<string, int> Inventory,
    Dictionary<string, int> ProductThresholds,
    Dictionary<string, int> AvoidedLocationsUntil);

public sealed record EmploymentRecordStateData(
    string OrganizationId,
    string BuildingId,
    OccupationKind Occupation,
    int StartedAtMinute,
    int? EndedAtMinute);

public sealed record BehaviorProfileStateData(
    float RoutineCompliance,
    float Punctuality,
    float PurchaseReliability,
    float Adaptability,
    float StressSensitivity,
    int MaximumDepartureDelayMinutes);

public sealed record AdaptationStateData(
    int MissedActivities,
    int DelayedDepartures,
    int PlanAdjustments,
    int Disruptions,
    int LastAdaptationMinute,
    float DisruptionLevel,
    string? LastReason);

public sealed record EconomicStateData(
    decimal DailyWage,
    int DailyFoodNeed,
    int FoodUnits,
    int FoodCapacity,
    int FoodRestockThreshold,
    decimal WeeklyRentShare,
    decimal RentArrears,
    int LastFoodConsumptionDay,
    int LastRentWeek,
    int LastFoodShortageDay,
    int DailyDrugDemandUnits,
    int DrugDemandUnits,
    int LastWagePaidDay,
    int LastDrugDemandDay);

public sealed record SocialRelationStateData(
    string Id,
    string RelationshipId,
    string SourceResidentId,
    string TargetResidentId,
    RelationshipKind Kind,
    int Strength,
    int Opinion,
    int Trust,
    int Respect,
    int Fear,
    int InteractionCount,
    int LastUpdatedMinute);

public sealed record CausalPendingStateData(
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

public sealed record NpcReactionCandidateStateData(
    NpcReactionKind Kind,
    float Score,
    string Reason);

public sealed record NpcReactionDecisionStateData(
    string ObserverId,
    string EventId,
    string EventType,
    WorldEvent Event,
    string[] Tags,
    float Visibility,
    float Reliability,
    bool IsSource,
    bool IsTarget,
    bool IsCoLocated,
    bool IsKnownThroughMemory,
    float Threat,
    float Harm,
    float Opportunity,
    float Urgency,
    float SocialRelevance,
    float Confidence,
    string Explanation,
    NpcReactionKind SelectedReaction,
    float SelectedScore,
    NpcReactionCandidateStateData[] Candidates,
    int DecidedAtMinute);

public sealed record BuildingStateData(
    string Id,
    float PositionX,
    float PositionY,
    float Width,
    float Depth,
    SecurityLevel Security,
    bool OpenToPublic,
    int OpeningMinute,
    int ClosingMinute,
    string[] EmployeeIds,
    string[] ResidentIds,
    string[] VehicleIds,
    string[] SecurityDeviceIds,
    string[] ObjectIds,
    Dictionary<string, int> Inventory,
    Dictionary<string, decimal> Prices,
    string? ControllingGroupId,
    decimal BusinessCash);

public sealed record HouseholdStateData(
    string Id,
    string[] ResidentIds,
    decimal Cash,
    Dictionary<string, int> Inventory,
    int FoodUnits,
    int FoodCapacity,
    int FoodRestockThreshold,
    decimal WeeklyRent,
    decimal RentArrears,
    int LastFoodConsumptionDay,
    int LastRentWeek,
    int LastFoodShortageDay,
    Dictionary<string, int> ProductThresholds);

public sealed record OrganizationStateData(string Id, string[] MemberIds, string? ManagerResidentId, decimal Cash, SecurityLevel Security);

public sealed record VehicleStateData(string Id, string? CurrentLocationId, bool Available, bool Locked, bool Damaged, int RepairDueMinute);

public sealed record ObjectStateData(string Id, string LocationId, string? CarrierId, bool Stolen);

public sealed record DeviceStateData(string Id, bool Active, bool Bypassed);

public sealed record DevianceProfileStateData(
    float SpeedingProbability,
    float SignalViolationProbability,
    float AccidentProbability,
    float CrimeActivityProbability,
    float AggressionProbability);

public sealed record CriminalGroupStateData(string Id, string[] MemberIds, string[] OwnedBuildingIds, float Aggression, decimal Cash);

public sealed record CrimePointStateData(
    string Id,
    string OwnerGroupId,
    string[] SellerIds,
    bool Active,
    float Heat,
    string ProductId,
    int Stock,
    int RestockBatch,
    int RestockThreshold,
    decimal UnitPrice,
    decimal WholesaleUnitCost,
    int LastStockoutDay);

public sealed record RoadStateData(string Id, float TrafficDensity, bool Closed);

public sealed record VehicleTripStateData(
    string VehicleId,
    string[] Locations,
    string[] Segments,
    int EstimatedMinutes,
    int StartedAtMinute,
    int ElapsedMinutes,
    string CurrentLocationId,
    bool Completed);

public sealed record ResidentTravelTripStateData(
    string ResidentId,
    string[] Locations,
    string[] Segments,
    int EstimatedMinutes,
    int StartedAtMinute,
    int ElapsedMinutes,
    string CurrentLocationId,
    bool Completed);

public sealed record AbsenceCaseStateData(
    string Id,
    string ResidentId,
    string WorkplaceId,
    int DetectedMinute,
    AbsenceResponseStage Stage,
    string? LastCallerId,
    string? PoliceIncidentId);

public sealed record IncidentStateData(
    string Id,
    string SourceOperationId,
    string BuildingId,
    int ReportedMinute,
    int ResponseDueMinute,
    int? ArrivalMinute,
    IncidentState State,
    string? ParentEventId,
    string? CausalChainId);

public sealed record CognitiveActionStateData(
    string NpcId,
    NpcIntent Intent,
    string? TargetId,
    NpcInferenceStateData Inference,
    WorldEvent Event);

public sealed record NpcInferenceStateData(
    NpcIntent Intent,
    float AnomalyProbability,
    float ErrorProbability,
    float ConcernProbability,
    float Confidence,
    IntentProbabilityStateData[] IntentProbabilities);

public sealed record IntentProbabilityStateData(NpcIntent Intent, float Probability);
