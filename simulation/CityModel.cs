namespace CrimeTime.Simulation;

[Flags]
public enum WeekdayMask
{
    None = 0,
    Monday = 1 << 0,
    Tuesday = 1 << 1,
    Wednesday = 1 << 2,
    Thursday = 1 << 3,
    Friday = 1 << 4,
    Saturday = 1 << 5,
    Sunday = 1 << 6,
    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,
    Weekend = Saturday | Sunday,
    EveryDay = Weekdays | Weekend
}

public enum DistrictKind
{
    CityCentre,
    ResidentialNorth,
    ResidentialSouth,
    Commercial,
    Industrial,
    Civic
}

public enum BuildingKind
{
    House,
    ApartmentBuilding,
    Office,
    Shop,
    Supermarket,
    Restaurant,
    Bank,
    Hotel,
    Garage,
    GasStation,
    Warehouse,
    Factory,
    CityHall,
    PoliceStation,
    FireStation,
    Hospital,
    School,
    Park,
    BusStation,
    Pharmacy,
    Market,
    Nightclub,
    PawnShop,
    ParkingLot,
    AbandonedBuilding,
    ApartmentBlock,
    ConstructionSite
}

public enum OccupationKind
{
    Student,
    Teacher,
    PoliceOfficer,
    Firefighter,
    Doctor,
    Nurse,
    BankEmployee,
    Shopkeeper,
    Cashier,
    Mechanic,
    Chef,
    HotelWorker,
    OfficeWorker,
    FactoryWorker,
    DeliveryDriver,
    CivilServant,
    Retired,
    Unemployed
}

public enum VehicleKind
{
    CompactCar,
    Sedan,
    Van,
    Motorcycle,
    Bicycle,
    PoliceCar,
    FireEngine,
    Ambulance,
    DeliveryTruck,
    Bus
}

public enum ActivityKind
{
    Sleep,
    WakeUp,
    Breakfast,
    Lunch,
    Dinner,
    Work,
    Study,
    Commute,
    GroceryShopping,
    RestaurantMeal,
    MedicalVisit,
    Recreation,
    Childcare,
    HouseholdTask,
    Errand,
    Patrol,
    OnCall,
    FreeTime
}

public enum ResidentPresenceState
{
    AtHome,
    AtWork,
    Shopping,
    Recreation,
    Traveling,
    AwayOnVacation,
    Unavailable
}

public enum RelationshipKind
{
    Partner,
    Parent,
    Child,
    Sibling,
    Friend,
    Colleague,
    Neighbour,
    Employer,
    Employee,
    Customer,
    Acquaintance
}

public enum SecurityLevel
{
    None,
    Low,
    Medium,
    High,
    Critical
}

public enum SecurityDeviceKind
{
    Camera,
    Alarm,
    GuardPost,
    Lock,
    Safe,
    AccessLog
}

public enum AccessMethod
{
    PublicAccess,
    EmployeeCredential,
    SocialEngineering,
    Disguise,
    Lockpicking,
    ServiceEntry,
    Force,
    SurveillanceBlindSpot
}

public sealed record ScheduleEntry(
    WeekdayMask Days,
    int StartMinute,
    int EndMinute,
    ActivityKind Activity,
    string LocationId,
    string? SecondaryLocationId = null,
    string Note = "")
{
    public bool Contains(WeekdayMask day, int minute)
        => (Days & day) != 0 && minute >= StartMinute && minute < EndMinute;
}

public sealed record VacationPeriod(
    int StartTotalMinute,
    int EndTotalMinute,
    string DestinationId,
    string Label)
{
    public bool Contains(int totalMinute)
        => totalMinute >= StartTotalMinute && totalMinute < EndTotalMinute;
}

public sealed class WeeklySchedule
{
    private readonly List<ScheduleEntry> _entries = new();
    public IReadOnlyList<ScheduleEntry> Entries => _entries;

    public void Add(ScheduleEntry entry) => _entries.Add(entry);

    public void Clear() => _entries.Clear();

    public void RemoveWhere(Func<ScheduleEntry, bool> predicate)
        => _entries.RemoveAll(entry => predicate(entry));

    public ScheduleEntry? Find(WeekdayMask day, int minute)
        => _entries
            .Where(entry => entry.Contains(day, minute))
            .OrderByDescending(entry => entry.StartMinute)
            .FirstOrDefault();
}

public sealed class EmploymentRecord
{
    public EmploymentRecord(string organizationId, string buildingId, OccupationKind occupation, int startedAtMinute)
    {
        OrganizationId = organizationId;
        BuildingId = buildingId;
        Occupation = occupation;
        StartedAtMinute = startedAtMinute;
    }

    public string OrganizationId { get; }
    public string BuildingId { get; }
    public OccupationKind Occupation { get; }
    public int StartedAtMinute { get; }
    public int? EndedAtMinute { get; private set; }
    public bool IsActive => EndedAtMinute is null;

    public void End(int endedAtMinute)
    {
        if (endedAtMinute < StartedAtMinute) throw new ArgumentOutOfRangeException(nameof(endedAtMinute));
        EndedAtMinute ??= endedAtMinute;
    }

    public static EmploymentRecord Restore(string organizationId, string buildingId, OccupationKind occupation, int startedAtMinute, int? endedAtMinute)
    {
        var record = new EmploymentRecord(organizationId, buildingId, occupation, startedAtMinute);
        if (endedAtMinute is not null) record.End(endedAtMinute.Value);
        return record;
    }
}

public sealed class CityBuilding
{
    public CityBuilding(string id, string name, BuildingKind kind, DistrictKind district, SecurityLevel security)
    {
        Id = id;
        Name = name;
        Kind = kind;
        District = district;
        Security = security;
    }

    public string Id { get; }
    public string Name { get; }
    public BuildingKind Kind { get; }
    public DistrictKind District { get; }
    public float PositionX { get; set; }
    public float PositionY { get; set; }
    public float Width { get; set; } = 8f;
    public float Depth { get; set; } = 8f;
    public SecurityLevel Security { get; set; }
    public string? ControllingGroupId { get; set; }
    public decimal BusinessCash { get; set; }
    public bool OpenToPublic { get; set; }
    public int OpeningMinute { get; set; } = 8 * 60;
    public int ClosingMinute { get; set; } = 18 * 60;
    public List<string> EmployeeIds { get; } = new();
    public List<string> ResidentIds { get; } = new();
    public List<string> VehicleIds { get; } = new();
    public List<string> SecurityDeviceIds { get; } = new();
    public List<string> ObjectIds { get; } = new();
    public Dictionary<string, int> Inventory { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, decimal> Prices { get; } = new(StringComparer.Ordinal);

    public float DistanceTo(CityBuilding other)
        => MathF.Sqrt(MathF.Pow(PositionX - other.PositionX, 2) + MathF.Pow(PositionY - other.PositionY, 2));
}

public sealed class SecurityDevice
{
    public SecurityDevice(string id, string name, SecurityDeviceKind kind, string buildingId, SecurityLevel level)
    {
        Id = id;
        Name = name;
        Kind = kind;
        BuildingId = buildingId;
        Level = level;
    }

    public string Id { get; }
    public string Name { get; }
    public SecurityDeviceKind Kind { get; }
    public string BuildingId { get; }
    public SecurityLevel Level { get; }
    public bool Active { get; set; } = true;
    public bool Bypassed { get; set; }
}

public sealed class Household
{
    public Household(string id, string addressBuildingId)
    {
        Id = id;
        AddressBuildingId = addressBuildingId;
    }

    public string Id { get; }
    public string AddressBuildingId { get; }
    public List<string> ResidentIds { get; } = new();
    /// <summary>
    /// Legacy/aggregate telemetry. Economic decisions are made from each Resident.
    /// </summary>
    public decimal Cash { get; set; }
    public Dictionary<string, int> Inventory { get; } = new(StringComparer.Ordinal);
    public int FoodUnits { get; set; }
    public int FoodCapacity { get; set; } = 20;
    public int FoodRestockThreshold { get; set; } = 4;
    public decimal WeeklyRent { get; set; }
    public decimal RentArrears { get; set; }
    public int LastFoodConsumptionDay { get; set; } = -1;
    public int LastRentWeek { get; set; } = -1;
    public int LastFoodShortageDay { get; set; } = -1;
    public Dictionary<string, int> ProductThresholds { get; } = new(StringComparer.Ordinal);
}

public sealed class Resident
{
    public Resident(string id, string name, int age, OccupationKind occupation, string householdId, string homeBuildingId)
    {
        Id = id;
        Name = name;
        Age = age;
        Occupation = occupation;
        HouseholdId = householdId;
        HomeBuildingId = homeBuildingId;
        CurrentLocationId = homeBuildingId;
        PhoneNumber = $"tel:{id}";
    }

    public string Id { get; }
    public string Name { get; }
    public int Age { get; }
    public OccupationKind Occupation { get; set; }
    public string HouseholdId { get; }
    public string HomeBuildingId { get; }
    public string? CurrentLocationId { get; set; }
    public bool LocationManualOverride { get; set; }
    public string? WorkplaceBuildingId { get; set; }
    public string? EmployerOrganizationId { get; set; }
    public string? VehicleId { get; set; }
    public WeeklySchedule Schedule { get; } = new();
    public List<string> RelationshipIds { get; } = new();
    public List<string> KnownObjectIds { get; } = new();
    public List<string> RoutineLocationIds { get; } = new();
    public List<VacationPeriod> Vacations { get; } = new();
    public List<EmploymentRecord> EmploymentHistory { get; } = new();
    public NpcBehaviorProfile Behavior { get; } = new();
    public NpcAdaptationState Adaptation { get; } = new();
    public int Energy { get; set; } = 80;
    public int Stress { get; set; } = 10;
    public int Suspicion { get; set; }
    public decimal PersonalCash { get; set; } = 100m;
    public Dictionary<string, int> Inventory { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> ProductThresholds { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> AvoidedLocationsUntil { get; } = new(StringComparer.Ordinal);
    public string PhoneNumber { get; set; }
    public bool PhoneEnabled { get; set; } = true;
    public bool Incapacitated { get; set; }
    public bool Handcuffed { get; set; }
    public bool HasReportedAbsence { get; set; }
    public bool AwayFromCity { get; set; }
    public string? ExternalLocationId { get; set; }
    public ResidentPresenceState PresenceState { get; set; } = ResidentPresenceState.AtHome;
    public NpcArchetype Archetype { get; set; } = NpcArchetype.Civilian;
    public NpcDevianceProfile Deviance { get; } = new();
    public NpcEconomicState Economy { get; } = new();
    public bool RespondsToCalls => PhoneEnabled && !Incapacitated && !Handcuffed;
}

public sealed record Relationship(
    string Id,
    string SourceResidentId,
    string TargetResidentId,
    RelationshipKind Kind,
    int Strength);

public sealed class SocialRelationState
{
    public SocialRelationState(string id, string relationshipId, string sourceResidentId, string targetResidentId, RelationshipKind kind, int strength, int? opinion = null)
    {
        Id = id;
        RelationshipId = relationshipId;
        SourceResidentId = sourceResidentId;
        TargetResidentId = targetResidentId;
        Kind = kind;
        Strength = Math.Clamp(strength, 0, 10);
        Opinion = Math.Clamp(opinion ?? Strength * 10, -100, 100);
        Trust = Math.Clamp(opinion ?? Strength * 10, -100, 100);
        Respect = Math.Clamp(opinion ?? Strength * 10, -100, 100);
    }

    public string Id { get; }
    public string RelationshipId { get; }
    public string SourceResidentId { get; }
    public string TargetResidentId { get; }
    public RelationshipKind Kind { get; }
    public int Strength { get; }
    public int Opinion { get; private set; }
    public int Trust { get; private set; }
    public int Respect { get; private set; }
    public int Fear { get; private set; }
    public int InteractionCount { get; private set; }
    public int LastUpdatedMinute { get; private set; } = -1;

    public void Apply(int opinionDelta, int trustDelta, int respectDelta, int fearDelta, int now)
    {
        Opinion = Math.Clamp(Opinion + opinionDelta, -100, 100);
        Trust = Math.Clamp(Trust + trustDelta, -100, 100);
        Respect = Math.Clamp(Respect + respectDelta, -100, 100);
        Fear = Math.Clamp(Fear + fearDelta, -100, 100);
        InteractionCount++;
        LastUpdatedMinute = now;
    }

    public void Restore(int opinion, int trust, int respect, int fear, int interactionCount, int lastUpdatedMinute)
    {
        Opinion = Math.Clamp(opinion, -100, 100);
        Trust = Math.Clamp(trust, -100, 100);
        Respect = Math.Clamp(respect, -100, 100);
        Fear = Math.Clamp(fear, -100, 100);
        InteractionCount = Math.Max(0, interactionCount);
        LastUpdatedMinute = lastUpdatedMinute;
    }
}

public sealed class Vehicle
{
    public Vehicle(string id, string model, VehicleKind kind, string ownerId, string homeBuildingId)
    {
        Id = id;
        Model = model;
        Kind = kind;
        OwnerId = ownerId;
        HomeBuildingId = homeBuildingId;
    }

    public string Id { get; }
    public string Model { get; }
    public VehicleKind Kind { get; }
    public string OwnerId { get; }
    public string HomeBuildingId { get; }
    public string? CurrentLocationId { get; set; }
    public bool Available { get; set; } = true;
    public bool Locked { get; set; } = true;
    public bool Damaged { get; set; }
    public int RepairDueMinute { get; set; } = -1;
}

public sealed class Organization
{
    public Organization(string id, string name, BuildingKind type, string buildingId)
    {
        Id = id;
        Name = name;
        Type = type;
        BuildingId = buildingId;
    }

    public string Id { get; }
    public string Name { get; }
    public BuildingKind Type { get; }
    public string BuildingId { get; }
    public List<string> MemberIds { get; } = new();
    public string? ManagerResidentId { get; set; }
    public decimal Cash { get; set; }
    public SecurityLevel Security { get; set; }
}

public sealed class CityObject
{
    public CityObject(string id, string name, string type, string locationId, decimal value, bool GameplayRelevant)
    {
        Id = id;
        Name = name;
        Type = type;
        LocationId = locationId;
        Value = value;
        this.GameplayRelevant = GameplayRelevant;
    }

    public string Id { get; }
    public string Name { get; }
    public string Type { get; }
    public string LocationId { get; set; }
    public string? CarrierId { get; set; }
    public decimal Value { get; }
    public bool GameplayRelevant { get; }
    public bool Stolen { get; set; }
}

public sealed class CityWorld
{
    public Dictionary<string, CityBuilding> Buildings { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, Household> Households { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, Resident> Residents { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, Relationship> Relationships { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, SocialRelationState> SocialRelations { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, Vehicle> Vehicles { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, Organization> Organizations { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, CityObject> Objects { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, SecurityDevice> SecurityDevices { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, CriminalGroup> CriminalGroups { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, CrimePoint> CrimePoints { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, ProductSupplyRule> ProductSupplyRules { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, NpcEventSemantics> EventSemantics { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, CausalRule> CausalRules { get; } = new(StringComparer.Ordinal);
    public RoadNetwork Roads { get; } = new();

    public void Add(CityBuilding building) => Buildings.Add(building.Id, building);
    public void Add(Household household) => Households.Add(household.Id, household);
    public void Add(Resident resident) => Residents.Add(resident.Id, resident);
    public void Add(Relationship relationship)
    {
        Relationships.Add(relationship.Id, relationship);
        EnsureSocialRelation(relationship.SourceResidentId, relationship.TargetResidentId, relationship.Kind, relationship.Strength, relationship.Id);
        EnsureSocialRelation(relationship.TargetResidentId, relationship.SourceResidentId, relationship.Kind, relationship.Strength, relationship.Id);
    }

    public SocialRelationState EnsureSocialRelation(string sourceResidentId, string targetResidentId, RelationshipKind kind = RelationshipKind.Acquaintance, int strength = 0, string? relationshipId = null)
    {
        if (sourceResidentId == targetResidentId) throw new ArgumentException("Une relation sociale doit relier deux PNJ différents.");
        string id = SocialRelationId(sourceResidentId, targetResidentId);
        if (SocialRelations.TryGetValue(id, out SocialRelationState? existing)) return existing;
        string baseId = relationshipId ?? id;
        SocialRelationState state = new(id, baseId, sourceResidentId, targetResidentId, kind, strength);
        SocialRelations.Add(id, state);
        return state;
    }

    public SocialRelationState? FindSocialRelation(string sourceResidentId, string targetResidentId)
        => SocialRelations.GetValueOrDefault(SocialRelationId(sourceResidentId, targetResidentId));

    public static string SocialRelationId(string sourceResidentId, string targetResidentId)
        => $"{sourceResidentId}->{targetResidentId}";
    public void Add(Vehicle vehicle) => Vehicles.Add(vehicle.Id, vehicle);
    public void Add(Organization organization) => Organizations.Add(organization.Id, organization);
    public void Add(CityObject cityObject) => Objects.Add(cityObject.Id, cityObject);
    public void Add(SecurityDevice device) => SecurityDevices.Add(device.Id, device);
    public void Add(CriminalGroup group) => CriminalGroups.Add(group.Id, group);
    public void Add(CrimePoint point) => CrimePoints.Add(point.Id, point);
    public void Add(ProductSupplyRule rule) => ProductSupplyRules.Add(rule.ProductId, rule);
    public void AddEventSemantics(string eventType, NpcEventSemantics semantics) => EventSemantics[eventType] = semantics;
    public void AddCausalRule(CausalRule rule) => CausalRules[rule.TriggerType] = rule;
    public void RebuildRoadNetwork() => RoadNetworkBuilder.Build(this, Roads);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        foreach (var household in Households.Values)
        {
            if (!Buildings.ContainsKey(household.AddressBuildingId)) errors.Add($"Foyer {household.Id}: logement inconnu");
            foreach (var residentId in household.ResidentIds)
                if (!Residents.ContainsKey(residentId)) errors.Add($"Foyer {household.Id}: habitant {residentId} inconnu");
        }
        foreach (var resident in Residents.Values)
        {
            if (!Households.ContainsKey(resident.HouseholdId)) errors.Add($"Habitant {resident.Id}: foyer inconnu");
            if (!Buildings.ContainsKey(resident.HomeBuildingId)) errors.Add($"Habitant {resident.Id}: domicile inconnu");
            if (resident.WorkplaceBuildingId is not null && !Buildings.ContainsKey(resident.WorkplaceBuildingId)) errors.Add($"Habitant {resident.Id}: lieu de travail inconnu");
            if (resident.VehicleId is not null && !Vehicles.ContainsKey(resident.VehicleId)) errors.Add($"Habitant {resident.Id}: véhicule inconnu");
            foreach (VacationPeriod vacation in resident.Vacations)
            {
                if (vacation.EndTotalMinute <= vacation.StartTotalMinute) errors.Add($"Habitant {resident.Id}: période de vacances inversée");
                if (string.IsNullOrWhiteSpace(vacation.DestinationId)) errors.Add($"Habitant {resident.Id}: destination de vacances vide");
            }
        }
        foreach (var vehicle in Vehicles.Values)
        {
            if (!Residents.ContainsKey(vehicle.OwnerId) && !Organizations.ContainsKey(vehicle.OwnerId)) errors.Add($"Véhicule {vehicle.Id}: propriétaire inconnu");
            if (!Buildings.ContainsKey(vehicle.HomeBuildingId)) errors.Add($"Véhicule {vehicle.Id}: garage initial inconnu");
        }
        foreach (var relationship in Relationships.Values)
        {
            if (!Residents.ContainsKey(relationship.SourceResidentId)) errors.Add($"Relation {relationship.Id}: source inconnue");
            if (!Residents.ContainsKey(relationship.TargetResidentId)) errors.Add($"Relation {relationship.Id}: cible inconnue");
        }
        foreach (var relation in SocialRelations.Values)
        {
            if (!Residents.ContainsKey(relation.SourceResidentId)) errors.Add($"État social {relation.Id}: source inconnue");
            if (!Residents.ContainsKey(relation.TargetResidentId)) errors.Add($"État social {relation.Id}: cible inconnue");
            if (relation.Opinion is < -100 or > 100) errors.Add($"État social {relation.Id}: opinion hors limites");
            if (relation.Trust is < -100 or > 100) errors.Add($"État social {relation.Id}: confiance hors limites");
            if (relation.Respect is < -100 or > 100) errors.Add($"État social {relation.Id}: respect hors limites");
            if (relation.Fear is < -100 or > 100) errors.Add($"État social {relation.Id}: peur hors limites");
        }
        foreach (var organization in Organizations.Values)
            if (!Buildings.ContainsKey(organization.BuildingId)) errors.Add($"Organisation {organization.Id}: bâtiment inconnu");
        foreach (var group in CriminalGroups.Values)
        {
            foreach (string memberId in group.MemberIds)
                if (!Residents.ContainsKey(memberId)) errors.Add($"Groupe {group.Id}: membre {memberId} inconnu");
            foreach (string buildingId in group.OwnedBuildingIds)
                if (!Buildings.ContainsKey(buildingId)) errors.Add($"Groupe {group.Id}: bâtiment contrôlé {buildingId} inconnu");
        }
        foreach (var point in CrimePoints.Values)
        {
            if (!Buildings.ContainsKey(point.BuildingId)) errors.Add($"Point criminel {point.Id}: bâtiment inconnu");
            if (!CriminalGroups.ContainsKey(point.OwnerGroupId)) errors.Add($"Point criminel {point.Id}: groupe propriétaire inconnu");
            foreach (string sellerId in point.SellerIds)
                if (!Residents.ContainsKey(sellerId)) errors.Add($"Point criminel {point.Id}: vendeur {sellerId} inconnu");
        }
        foreach (var rule in ProductSupplyRules.Values)
        {
            if (!Buildings.TryGetValue(rule.SupplierBuildingId, out CityBuilding? supplier))
                errors.Add($"Ravitaillement {rule.ProductId}: fournisseur inconnu");
            else if (!supplier.Prices.ContainsKey(rule.ProductId))
                errors.Add($"Ravitaillement {rule.ProductId}: prix absent chez {rule.SupplierBuildingId}");
            if (rule.PurchaseQuantity <= 0 || rule.UnitsProvidedPerPurchase <= 0)
                errors.Add($"Ravitaillement {rule.ProductId}: quantité invalide");
        }
        foreach (var device in SecurityDevices.Values)
        {
                if (!Buildings.ContainsKey(device.BuildingId)) errors.Add($"Dispositif {device.Id}: bâtiment inconnu");
            else if (!Buildings[device.BuildingId].SecurityDeviceIds.Contains(device.Id)) errors.Add($"Dispositif {device.Id}: non répertorié dans son bâtiment");
        }
        foreach (var building in Buildings.Values)
        {
            if (building.ControllingGroupId is not null && !CriminalGroups.ContainsKey(building.ControllingGroupId))
                errors.Add($"Bâtiment {building.Id}: groupe contrôlant inconnu");
            foreach (var item in building.Inventory)
            {
                if (item.Value < 0) errors.Add($"Bâtiment {building.Id}: stock négatif pour {item.Key}");
                if (!building.Prices.ContainsKey(item.Key)) errors.Add($"Bâtiment {building.Id}: prix absent pour {item.Key}");
            }
            foreach (var price in building.Prices)
                if (price.Value < 0) errors.Add($"Bâtiment {building.Id}: prix négatif pour {price.Key}");
        }
        return errors;
    }
}
