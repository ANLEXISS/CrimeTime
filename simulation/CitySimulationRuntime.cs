namespace CrimeTime.Simulation;

public sealed class CitySimulationRuntime
{
    public CitySimulationRuntime(int seed = 1337, bool variabilityEnabled = false)
    {
        City = SeedCity.Create();
        Clock = new WorldClock();
        Clock.Advance(7 * 60 + 50);
        Safety = new PublicSafetySystem();
        Absence = new AbsenceResponseSystem();
        ActionPipeline = new WorldActionPipeline();
        Junctions = new TransitionJunctionEngine(ActionPipeline);
        Cognition = new NpcCognitionEngine(ActionPipeline);
        Social = new SocialSimulation();
        Causality = new CausalEventSystem(City.CausalRules);
        Reactions = new NpcReactionSystem();
        Consequences = new WorldConsequenceSystem();
        Institutions = InstitutionalResponseSystem.CreateFromCity(City);
        Events = new WorldEventStore();
        CausalLedger = new WorldCausalLedger();
        MemorySegments = new WorldMemorySegmentStore();
        Knowledge = new NpcKnowledgeSystem();
        Roads = City.Roads;
        Traffic = new TrafficSimulation(City.Roads);
        PoliceTracking = new PoliceTrackingSystem();
        Variability = new NpcVariabilityModel(seed, variabilityEnabled);
        Economy = new EconomicSimulation();
        Routines = new NpcRoutineSystem(Variability, Economy);
        Deviance = new DevianceSimulation(Variability);
        Flows = new CityFlowSystem();
        Flows.Initialize(City);
        InformationMarket = new InformationMarket();
    }

    public CityWorld City { get; }
    public WorldClock Clock { get; }
    public PublicSafetySystem Safety { get; }
    public AbsenceResponseSystem Absence { get; }
    public TransitionJunctionEngine Junctions { get; }
    public WorldActionPipeline ActionPipeline { get; }
    public NpcCognitionEngine Cognition { get; }
    public SocialSimulation Social { get; }
    public CausalEventSystem Causality { get; }
    public NpcReactionSystem Reactions { get; }
    public WorldConsequenceSystem Consequences { get; }
    public InstitutionalResponseSystem Institutions { get; }
    public WorldEventStore Events { get; }
    public WorldCausalLedger CausalLedger { get; }
    public WorldMemorySegmentStore MemorySegments { get; }
    public NpcKnowledgeSystem Knowledge { get; }
    public RoadNetwork Roads { get; }
    public TrafficSimulation Traffic { get; }
    public PoliceTrackingSystem PoliceTracking { get; }
    public NpcRoutineSystem Routines { get; }
    public EconomicSimulation Economy { get; }
    public DevianceSimulation Deviance { get; }
    public NpcVariabilityModel Variability { get; }
    public CityFlowSystem Flows { get; }
    public InformationMarket InformationMarket { get; }
    public IReadOnlyList<CognitiveAction> LastTickActions { get; private set; } = Array.Empty<CognitiveAction>();

    public IReadOnlyList<CognitiveAction> Tick()
    {
        Clock.Advance(1);
        MemorySegments.AdvanceTo(Clock.TotalMinutes);
        Traffic.Advance(1);
        foreach (VehicleTrip trip in Traffic.Trips.Values)
            if (City.Vehicles.TryGetValue(trip.VehicleId, out Vehicle? vehicle)) vehicle.CurrentLocationId = trip.CurrentLocationId;
        Causality.Advance(Clock);
        Economy.Tick(City, Clock);
        Routines.Tick(City, Clock, Roads, Traffic);
        Economy.ResolveMarkets(City, Clock);
        Flows.Tick(City, Clock);
        Deviance.Tick(City, Clock, Roads, Traffic);
        Absence.Update(City, Clock, Safety);
        PublishNewWorldEvents();
        LastTickActions = Cognition.Tick(City, Clock, Absence, Safety, Knowledge);
        PublishNewWorldEvents();
        Institutions.Tick(City, Roads, Traffic, Clock);
        PublishNewWorldEvents();
        PoliceTracking.Advance(Clock.TotalMinutes);
        Knowledge.Decay(Clock.TotalMinutes);
        if (Clock.TotalMinutes % (6 * 60) == 0) Knowledge.Compact(Clock.TotalMinutes);
        Safety.Advance(Clock.MinuteOfDay);
        return LastTickActions;
    }

    public void Advance(int minutes)
    {
        if (minutes < 0) throw new ArgumentOutOfRangeException(nameof(minutes));
        for (var index = 0; index < minutes; index++)
        {
            Tick();
        }
    }

    public TransitionExecution ExecuteDecision(string actorId)
    {
        TransitionExecution execution = Junctions.ThinkAndExecute(City, Clock, actorId, Absence);
        if (execution.Event is not null)
        {
            Publish(execution.Event);
            PublishNewWorldEvents();
        }
        return execution;
    }

    public void Save(string path) => SimulationPersistence.Save(this, path);

    public void Load(string path) => SimulationPersistence.LoadInto(this, path);

    public WorldCausalChainTrace TraceCausalChain(string eventOrChainId)
        => CausalLedger.Trace(eventOrChainId, Causality.Pending, Institutions.Requests);

    public WorldEvent InjectWorldEvent(string type, string sourceNpcId, string? targetNpcId, string? locationId, bool publicInformation, string description)
    {
        WorldEvent worldEvent = new(0, Clock.Day, Clock.MinuteOfDay, type, sourceNpcId, targetNpcId, description, publicInformation)
        {
            LocationId = locationId
        };
        WorldEvent published = Publish(worldEvent);
        PublishNewWorldEvents();
        return published;
    }

    internal void ResetPublicationCursors()
    {
        _publishedAbsenceEvents = Absence.Events.Count;
        _publishedCognitiveActions = Cognition.Actions.Count;
        _publishedIncidents = Safety.Incidents.Count;
        _publishedRoutineEvents = Routines.Events.Count;
        _publishedEconomicEvents = Economy.Events.Count;
        _publishedFlowEvents = Flows.Events.Count;
        _publishedDevianceEvents = Deviance.Events.Count;
        _publishedInformationEvents = InformationMarket.Events.Count;
        _publishedSocialEvents = Social.Events.Count;
        _publishedCausalEvents = Causality.Events.Count;
        _publishedReactionEvents = Reactions.Events.Count;
        _publishedConsequenceEvents = Consequences.Events.Count;
        _publishedInstitutionEvents = Institutions.Events.Count;
        LastTickActions = Array.Empty<CognitiveAction>();
    }

    public bool EndEmployment(string residentId, out string message)
    {
        message = string.Empty;
        if (!City.Residents.TryGetValue(residentId, out Resident? resident))
        {
            message = "Habitant inconnu.";
            return false;
        }
        if (resident.WorkplaceBuildingId is null)
        {
            message = "Cet habitant n'a pas d'emploi actif.";
            return false;
        }

        string formerBuildingId = resident.WorkplaceBuildingId;
        EmploymentRecord? employment = resident.EmploymentHistory
            .Where(record => record.IsActive && record.BuildingId == formerBuildingId)
            .OrderByDescending(record => record.StartedAtMinute)
            .FirstOrDefault();
        if (employment is null)
        {
            message = "Aucun historique d'emploi actif ne correspond à ce lieu.";
            return false;
        }

        employment.End(Clock.TotalMinutes);
        if (City.Buildings.TryGetValue(formerBuildingId, out CityBuilding? building)) building.EmployeeIds.Remove(resident.Id);
        if (resident.EmployerOrganizationId is not null && City.Organizations.TryGetValue(resident.EmployerOrganizationId, out Organization? organization))
            organization.MemberIds.Remove(resident.Id);
        resident.WorkplaceBuildingId = null;
        resident.EmployerOrganizationId = null;
        resident.Occupation = OccupationKind.Unemployed;
        resident.HasReportedAbsence = false;
        resident.Schedule.RemoveWhere(entry => entry.LocationId == formerBuildingId || entry.SecondaryLocationId == formerBuildingId);
        InformationMarket.RecordEmploymentEnded(resident, employment, Clock);
        PublishNewWorldEvents();
        message = $"{resident.Name} n'est plus employé à {formerBuildingId}.";
        return true;
    }

    public bool BuyInformation(string buyerId, string offerId, out string message)
    {
        if (InformationMarket.Buy(City, Knowledge, Clock, buyerId, offerId, out _, out message))
        {
            PublishNewWorldEvents();
            return true;
        }
        return false;
    }

    public bool TrySet(string entityType, string id, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        switch (entityType.ToLowerInvariant())
        {
            case "resident" when City.Residents.TryGetValue(id, out var resident):
                bool residentChanged = SetResident(resident, property, value, out message);
                if (residentChanged) EconomicSimulation.SyncHouseholdAggregate(City, resident.HouseholdId);
                return residentChanged;
            case "relation":
                string[] relationParts = id.Split("->", StringSplitOptions.TrimEntries);
                if (relationParts.Length != 2)
                {
                    message = "Une relation doit être écrite source->cible.";
                    return false;
                }
                return Social.SetRelation(City, relationParts[0], relationParts[1], property, ParseInt(value, -100, 100), Clock.TotalMinutes, out message);
            case "building" when City.Buildings.TryGetValue(id, out var building):
                return SetBuilding(building, property, value, out message);
            case "vehicle" when City.Vehicles.TryGetValue(id, out var vehicle):
                return SetVehicle(vehicle, property, value, out message);
            case "household" when City.Households.TryGetValue(id, out var household):
                return SetHousehold(household, property, value, out message);
            case "crimepoint" when City.CrimePoints.TryGetValue(id, out var crimePoint):
                return SetCrimePoint(crimePoint, property, value, out message);
            case "group" when City.CriminalGroups.TryGetValue(id, out var group):
                return SetCriminalGroup(group, property, value, out message);
            case "object" when City.Objects.TryGetValue(id, out var cityObject):
                return SetObject(cityObject, property, value, out message);
            case "device" when City.SecurityDevices.TryGetValue(id, out var device):
                return SetDevice(device, property, value, out message);
            default:
                message = $"Élément inconnu : {entityType}/{id}.";
                return false;
        }
    }

    public string DescribeResident(string id)
    {
        if (!City.Residents.TryGetValue(id, out var resident)) return "Habitant inconnu.";
        return $"{resident.Id} | {resident.Name} | métier={resident.Occupation} | archétype={resident.Archetype} | lieu={resident.CurrentLocationId} | argent={resident.PersonalCash:0.00} € | salaire/jour={resident.Economy.DailyWage:0.00} € | nourriture={resident.Economy.FoodUnits}/{resident.Economy.FoodCapacity} | part-loyer={resident.Economy.WeeklyRentShare:0.00} € | arriéré={resident.Economy.RentArrears:0.00} € | demande drogue={resident.Economy.DrugDemandUnits} | téléphone={(resident.PhoneEnabled ? "actif" : "coupé")} | incapacité={resident.Incapacitated} | menottes={resident.Handcuffed} | absence déclarée={resident.HasReportedAbsence} | excès vitesse={resident.Deviance.SpeedingProbability:0.00} | infractions={resident.Deviance.SignalViolationProbability:0.00}";
    }

    public IEnumerable<string> RecentLog()
    {
        foreach (var item in Absence.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Cognition.Actions.TakeLast(20))
            yield return $"J{item.Event.Day} {item.Event.MinuteOfDay / 60:00}h{item.Event.MinuteOfDay % 60:00} | {item.Event.Type} | {item.Event.Description}";
        foreach (var item in Routines.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Economy.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Flows.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Deviance.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in InformationMarket.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Social.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Reactions.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Consequences.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Causality.Events.TakeLast(20))
            yield return $"J{item.Day} {item.MinuteOfDay / 60:00}h{item.MinuteOfDay % 60:00} | {item.Type} | {item.Description}";
        foreach (var item in Safety.Incidents)
            yield return $"incident {item.Id} | lieu={item.BuildingId} | état={item.State} | signalé={item.ReportedMinute} | réponse={item.ResponseDueMinute}";
    }

    private int _publishedAbsenceEvents;
    private int _publishedCognitiveActions;
    private int _publishedIncidents;
    private int _publishedRoutineEvents;
    private int _publishedEconomicEvents;
    private int _publishedFlowEvents;
    private int _publishedDevianceEvents;
    private int _publishedInformationEvents;
    private int _publishedSocialEvents;
    private int _publishedCausalEvents;
    private int _publishedReactionEvents;
    private int _publishedConsequenceEvents;
    private int _publishedInstitutionEvents;

    private void PublishNewWorldEvents()
    {
        foreach (WorldEvent worldEvent in Routines.Events.Skip(_publishedRoutineEvents)) Publish(worldEvent);
        _publishedRoutineEvents = Routines.Events.Count;
        foreach (WorldEvent worldEvent in Economy.Events.Skip(_publishedEconomicEvents)) Publish(worldEvent);
        _publishedEconomicEvents = Economy.Events.Count;
        foreach (WorldEvent worldEvent in Flows.Events.Skip(_publishedFlowEvents)) Publish(worldEvent);
        _publishedFlowEvents = Flows.Events.Count;
        foreach (WorldEvent worldEvent in Deviance.Events.Skip(_publishedDevianceEvents)) Publish(worldEvent);
        _publishedDevianceEvents = Deviance.Events.Count;
        foreach (WorldEvent worldEvent in InformationMarket.Events.Skip(_publishedInformationEvents)) Publish(worldEvent);
        _publishedInformationEvents = InformationMarket.Events.Count;
        foreach (WorldEvent worldEvent in Absence.Events.Skip(_publishedAbsenceEvents)) Publish(worldEvent);
        _publishedAbsenceEvents = Absence.Events.Count;
        foreach (CognitiveAction action in Cognition.Actions.Skip(_publishedCognitiveActions)) Publish(action.Event);
        _publishedCognitiveActions = Cognition.Actions.Count;
        foreach (SecurityIncident incident in Safety.Incidents.Skip(_publishedIncidents))
        {
            Publish(new WorldEvent(incident.ReportedMinute, Clock.Day, incident.ReportedMinute, "incident_reported", "public-safety", incident.BuildingId, $"Incident {incident.Id} signalé.", true)
            {
                ParentEventId = incident.ParentEventId,
                CausalChainId = incident.CausalChainId,
                LocationId = incident.BuildingId
            });
        }
        _publishedIncidents = Safety.Incidents.Count;
        foreach (WorldEvent worldEvent in Social.Events.Skip(_publishedSocialEvents)) Publish(worldEvent);
        _publishedSocialEvents = Social.Events.Count;
        foreach (WorldEvent worldEvent in Reactions.Events.Skip(_publishedReactionEvents)) Publish(worldEvent);
        _publishedReactionEvents = Reactions.Events.Count;
        while (_publishedCausalEvents < Causality.Events.Count)
        {
            foreach (WorldEvent worldEvent in Causality.Events.Skip(_publishedCausalEvents).ToArray()) Publish(worldEvent);
            _publishedCausalEvents = Causality.Events.Count;
        }
        while (_publishedConsequenceEvents < Consequences.Events.Count)
        {
            foreach (WorldEvent worldEvent in Consequences.Events.Skip(_publishedConsequenceEvents).ToArray()) Publish(worldEvent);
            _publishedConsequenceEvents = Consequences.Events.Count;
        }
        foreach (WorldEvent worldEvent in Institutions.Events.Skip(_publishedInstitutionEvents)) Publish(worldEvent);
        _publishedInstitutionEvents = Institutions.Events.Count;
    }

    private WorldEvent Publish(WorldEvent worldEvent)
    {
        StoredWorldEvent stored = Events.Publish(worldEvent);
        WorldEvent published = stored.Event;
        CausalLedger.Record(stored);
        MemorySegments.Record(new StoredWorldEvent(stored.GlobalSequence, published), Clock.TotalMinutes);
        Knowledge.Propagate(City, published, Clock.TotalMinutes);
        Social.ApplyEvent(City, published, Clock.TotalMinutes);
        Consequences.Apply(City, Safety, PoliceTracking, published, Clock.TotalMinutes, Absence);
        Reactions.Observe(City, Knowledge, published, Clock.TotalMinutes);
        Causality.Observe(published, Clock.TotalMinutes);
        Institutions.ObserveWorldEvent(City, published, Clock.TotalMinutes);
        return published;
    }

    private static bool SetResident(Resident resident, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        if (property.StartsWith("inventory:", StringComparison.OrdinalIgnoreCase))
        {
            resident.Inventory[property["inventory:".Length..]] = ParseInt(value, 0, 100000);
            return true;
        }
        if (property.StartsWith("product-threshold:", StringComparison.OrdinalIgnoreCase))
        {
            resident.ProductThresholds[property["product-threshold:".Length..]] = ParseInt(value, 0, 100000);
            return true;
        }
        switch (property.ToLowerInvariant())
        {
            case "location": resident.CurrentLocationId = value; resident.LocationManualOverride = true; break;
            case "location-auto": resident.LocationManualOverride = !ParseBool(value); break;
            case "workplace": resident.WorkplaceBuildingId = value == "none" ? null : value; break;
            case "incapacitated": resident.Incapacitated = ParseBool(value); break;
            case "handcuffed": resident.Handcuffed = ParseBool(value); break;
            case "phone": resident.PhoneEnabled = ParseBool(value); break;
            case "reported-absence": resident.HasReportedAbsence = ParseBool(value); break;
            case "stress": resident.Stress = ParseInt(value, 0, 100); break;
            case "energy": resident.Energy = ParseInt(value, 0, 100); break;
            case "suspicion": resident.Suspicion = ParseInt(value, 0, 100); break;
            case "cash": resident.PersonalCash = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture); break;
            case "wage": resident.Economy.DailyWage = ParseDecimal(value, 0m); break;
            case "food-need": resident.Economy.DailyFoodNeed = ParseInt(value, 0, 10); break;
            case "food": resident.Economy.FoodUnits = ParseInt(value, 0, 10000); resident.Economy.Clamp(); break;
            case "food-capacity": resident.Economy.FoodCapacity = ParseInt(value, 1, 10000); resident.Economy.Clamp(); break;
            case "food-threshold": resident.Economy.FoodRestockThreshold = ParseInt(value, 0, 10000); resident.Economy.Clamp(); break;
            case "rent": resident.Economy.WeeklyRentShare = ParseDecimal(value, 0m); break;
            case "rent-arrears": resident.Economy.RentArrears = ParseDecimal(value, 0m); break;
            case "drug-demand": resident.Economy.DrugDemandUnits = ParseInt(value, 0, 100); break;
            case "drug-daily-demand": resident.Economy.DailyDrugDemandUnits = ParseInt(value, 0, 20); break;
            case "compliance": resident.Behavior.RoutineCompliance = ParseFloat(value, 0f, 1f); break;
            case "punctuality": resident.Behavior.Punctuality = ParseFloat(value, 0f, 1f); break;
            case "purchase-reliability": resident.Behavior.PurchaseReliability = ParseFloat(value, 0f, 1f); break;
            case "adaptability": resident.Behavior.Adaptability = ParseFloat(value, 0f, 1f); break;
            case "stress-sensitivity": resident.Behavior.StressSensitivity = ParseFloat(value, 0f, 1f); break;
            case "max-delay": resident.Behavior.MaximumDepartureDelayMinutes = ParseInt(value, 0, 120); break;
            case "archetype": resident.Archetype = Enum.Parse<NpcArchetype>(value, true); break;
            case "speeding": resident.Deviance.SpeedingProbability = ParseFloat(value, 0f, 1f); break;
            case "signal-violation": resident.Deviance.SignalViolationProbability = ParseFloat(value, 0f, 1f); break;
            case "accident-risk": resident.Deviance.AccidentProbability = ParseFloat(value, 0f, 1f); break;
            case "crime": resident.Deviance.CrimeActivityProbability = ParseFloat(value, 0f, 1f); break;
            case "aggression": resident.Deviance.AggressionProbability = ParseFloat(value, 0f, 1f); break;
            case "phone-number": resident.PhoneNumber = value; break;
            default: message = $"Propriété résident inconnue : {property}."; return false;
        }
        return true;
    }

    private static bool SetBuilding(CityBuilding building, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        switch (property.ToLowerInvariant())
        {
            case "open": building.OpenToPublic = ParseBool(value); break;
            case "opening": building.OpeningMinute = ParseMinute(value); break;
            case "closing": building.ClosingMinute = ParseMinute(value); break;
            case "security": building.Security = Enum.Parse<SecurityLevel>(value, true); break;
            default: message = $"Propriété bâtiment inconnue : {property}."; return false;
        }
        return true;
    }

    private static bool SetVehicle(Vehicle vehicle, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        switch (property.ToLowerInvariant())
        {
            case "available": vehicle.Available = ParseBool(value); break;
            case "locked": vehicle.Locked = ParseBool(value); break;
            case "location": vehicle.CurrentLocationId = value; break;
            default: message = $"Propriété véhicule inconnue : {property}."; return false;
        }
        return true;
    }

    private static bool SetHousehold(Household household, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        switch (property.ToLowerInvariant())
        {
            case "cash": household.Cash = ParseDecimal(value, 0m); break;
            case "food": household.FoodUnits = ParseInt(value, 0, 10000); break;
            case "food-capacity": household.FoodCapacity = ParseInt(value, 1, 10000); break;
            case "food-threshold": household.FoodRestockThreshold = ParseInt(value, 0, 10000); break;
            case "rent": household.WeeklyRent = ParseDecimal(value, 0m); break;
            case "rent-arrears": household.RentArrears = ParseDecimal(value, 0m); break;
            default: message = $"Propriété foyer inconnue : {property}."; return false;
        }
        return true;
    }

    private static bool SetCrimePoint(CrimePoint point, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        switch (property.ToLowerInvariant())
        {
            case "active": point.Active = ParseBool(value); break;
            case "stock": point.Stock = ParseInt(value, 0, 100000); break;
            case "price": point.UnitPrice = ParseDecimal(value, 0m); break;
            case "heat": point.Heat = ParseFloat(value, 0f, 1f); break;
            case "restock-batch": point.RestockBatch = ParseInt(value, 1, 100000); break;
            case "restock-threshold": point.RestockThreshold = ParseInt(value, 0, 100000); break;
            default: message = $"Propriété point criminel inconnue : {property}."; return false;
        }
        point.Clamp();
        return true;
    }

    private static bool SetCriminalGroup(CriminalGroup group, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        switch (property.ToLowerInvariant())
        {
            case "cash": group.Cash = ParseDecimal(value, 0m); break;
            case "aggression": group.Aggression = ParseFloat(value, 0f, 1f); break;
            default: message = $"Propriété groupe criminel inconnue : {property}."; return false;
        }
        group.Clamp();
        return true;
    }

    private static bool SetObject(CityObject cityObject, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        switch (property.ToLowerInvariant())
        {
            case "location": cityObject.LocationId = value; break;
            case "stolen": cityObject.Stolen = ParseBool(value); break;
            case "carrier": cityObject.CarrierId = value; break;
            default: message = $"Propriété objet inconnue : {property}."; return false;
        }
        return true;
    }

    private static bool SetDevice(SecurityDevice device, string property, string value, out string message)
    {
        message = "Valeur modifiée.";
        switch (property.ToLowerInvariant())
        {
            case "active": device.Active = ParseBool(value); break;
            case "bypassed": device.Bypassed = ParseBool(value); break;
            default: message = $"Propriété dispositif inconnue : {property}."; return false;
        }
        return true;
    }

    private static bool ParseBool(string value) => value.ToLowerInvariant() switch
    {
        "true" or "1" or "yes" or "oui" => true,
        "false" or "0" or "no" or "non" => false,
        _ => throw new FormatException($"Booléen invalide : {value}.")
    };

    private static int ParseInt(string value, int minimum, int maximum)
        => Math.Clamp(int.Parse(value), minimum, maximum);

    private static float ParseFloat(string value, float minimum, float maximum)
        => Math.Clamp(float.Parse(value, System.Globalization.CultureInfo.InvariantCulture), minimum, maximum);

    private static decimal ParseDecimal(string value, decimal minimum)
        => Math.Max(minimum, decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture));

    private static int ParseMinute(string value)
    {
        if (value.Contains(':'))
        {
            var parts = value.Split(':');
            return int.Parse(parts[0]) * 60 + int.Parse(parts[1]);
        }
        return int.Parse(value);
    }
}
