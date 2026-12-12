namespace CrimeTime.Simulation;

/// <summary>
/// Resolves obligations and transactions from state variables. It does not roll
/// an action probability: a transaction exists only when its prerequisites are
/// currently true.
/// </summary>
public sealed class EconomicSimulation
{
    private const string FoodItemId = "food-ration";
    private long _eventSequence;
    private long _purchaseSequence;

    public List<WorldEvent> Events { get; } = new();
    public List<PurchaseRecord> FoodPurchases { get; } = new();
    public long EventSequence => _eventSequence;
    public long PurchaseSequence => _purchaseSequence;

    public IReadOnlyList<WorldEvent> Tick(CityWorld city, WorldClock clock)
    {
        List<WorldEvent> newEvents = new();
        if (clock.MinuteOfDay == 7 * 60) ConsumeFood(city, clock, newEvents);
        if (clock.MinuteOfDay == 8 * 60)
        {
            PayWages(city, clock, newEvents);
            CollectRent(city, clock, newEvents);
        }
        if (clock.MinuteOfDay == 19 * 60) CreateDrugDemand(city, clock, newEvents);
        Events.AddRange(newEvents);
        return newEvents;
    }

    public IReadOnlyList<WorldEvent> ResolveMarkets(CityWorld city, WorldClock clock)
    {
        if (clock.MinuteOfDay % 30 != 0) return Array.Empty<WorldEvent>();
        List<WorldEvent> newEvents = new();
        foreach (CrimePoint point in city.CrimePoints.Values
                     .Where(item => item.Active && item.Kind == CrimePointKind.DrugMarket)
                     .OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            point.Clamp();
            if (!city.Buildings.ContainsKey(point.BuildingId)) continue;
            Restock(point, city, clock, newEvents);
            ResolveDrugSales(point, city, clock, newEvents);
        }
        Events.AddRange(newEvents);
        return newEvents;
    }

    public ScheduleEntry? PriorityActivity(CityWorld city, Resident resident, WorldClock clock)
    {
        if (clock.MinuteOfDay < 17 * 60 + 30 || clock.MinuteOfDay >= 21 * 60) return null;
        if (resident.AwayFromCity || resident.Incapacitated || resident.Handcuffed) return null;
        if (!city.Households.ContainsKey(resident.HouseholdId)) return null;
        string? productId = FindProductNeedingRestock(resident);
        if (productId is null || !city.ProductSupplyRules.TryGetValue(productId, out ProductSupplyRule? rule)) return null;
        if (!city.Buildings.TryGetValue(rule.SupplierBuildingId, out CityBuilding? supplier) || !IsOpen(supplier, clock.MinuteOfDay)) return null;
        return new ScheduleEntry(WeekdayMask.EveryDay, 17 * 60 + 30, 21 * 60,
            ActivityKind.GroceryShopping, supplier.Id, resident.HomeBuildingId, $"economic-product:{productId}");
    }

    public bool TryPurchaseFood(CityWorld city, Resident resident, string buildingId, WorldClock clock, out PurchaseRecord? purchase)
        => TryPurchaseProduct(city, resident, buildingId, "food-ration", clock, out purchase);

    public bool TryPurchaseProduct(CityWorld city, Resident resident, string buildingId, string productId, WorldClock clock, out PurchaseRecord? purchase)
    {
        purchase = null;
        if (!city.ProductSupplyRules.TryGetValue(productId, out ProductSupplyRule? rule) || rule.SupplierBuildingId != buildingId) return false;
        if (!city.Buildings.TryGetValue(buildingId, out CityBuilding? building) || !IsOpen(building, clock.MinuteOfDay)) return false;
        if (!building.Inventory.TryGetValue(productId, out int stock) || stock < rule.PurchaseQuantity) return false;
        if (!building.Prices.TryGetValue(productId, out decimal unitPrice)) return false;
        decimal price = unitPrice * rule.PurchaseQuantity;
        if (resident.PersonalCash < price) return false;
        if (!city.Households.ContainsKey(resident.HouseholdId)) return false;
        building.Inventory[productId] = stock - rule.PurchaseQuantity;
        resident.PersonalCash -= price;
        resident.Inventory[productId] = resident.Inventory.TryGetValue(productId, out int current) ? current + rule.PurchaseQuantity : rule.PurchaseQuantity;
        if (productId == "food-ration")
            resident.Economy.FoodUnits = Math.Min(resident.Economy.FoodCapacity, resident.Economy.FoodUnits + rule.UnitsProvidedPerPurchase * rule.PurchaseQuantity);
        resident.Economy.Clamp();
        SyncHouseholdAggregate(city, resident.HouseholdId);
        RegisterBusinessRevenue(city, building, price);
        purchase = new PurchaseRecord(++_purchaseSequence, clock.TotalMinutes, resident.Id, buildingId, productId, rule.PurchaseQuantity, price);
        FoodPurchases.Add(purchase);
        return true;
    }

    public void Restore(IEnumerable<WorldEvent> events, IEnumerable<PurchaseRecord> foodPurchases, long eventSequence, long purchaseSequence)
    {
        Events.Clear();
        Events.AddRange(events);
        FoodPurchases.Clear();
        FoodPurchases.AddRange(foodPurchases);
        _eventSequence = eventSequence;
        _purchaseSequence = purchaseSequence;
    }

    private void ConsumeFood(CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        foreach (Resident resident in city.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            resident.Economy.Clamp();
            if (resident.Economy.LastFoodConsumptionDay == clock.Day || resident.AwayFromCity) continue;
            int need = Math.Max(0, resident.Economy.DailyFoodNeed);
            int consumed = Math.Min(resident.Economy.FoodUnits, need);
            resident.Economy.FoodUnits -= consumed;
            resident.Economy.LastFoodConsumptionDay = clock.Day;
            newEvents.Add(Record(clock, "food_consumed", resident.Id, resident.HomeBuildingId,
                $"{resident.Name} consomme {consumed} unité(s); stock personnel restant : {resident.Economy.FoodUnits}."));
            if (consumed < need && resident.Economy.LastFoodShortageDay != clock.Day)
            {
                resident.Economy.LastFoodShortageDay = clock.Day;
                newEvents.Add(Record(clock, "food_shortage", resident.Id, resident.HomeBuildingId,
                    $"{resident.Name} manque de nourriture ({need - consumed} unité(s))."));
            }
        }
        foreach (string householdId in city.Households.Keys) SyncHouseholdAggregate(city, householdId);
    }

    private void PayWages(CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        foreach (Resident resident in city.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            resident.Economy.Clamp();
            if (resident.WorkplaceBuildingId is null || resident.Economy.DailyWage <= 0m || resident.Economy.LastWagePaidDay == clock.Day) continue;
            decimal wage = resident.Economy.DailyWage;
            Organization? organization = resident.EmployerOrganizationId is not null
                ? city.Organizations.GetValueOrDefault(resident.EmployerOrganizationId)
                : null;
            CityBuilding? workplace = city.Buildings.GetValueOrDefault(resident.WorkplaceBuildingId);
            if (organization is not null)
            {
                if (organization.Cash < wage)
                {
                    newEvents.Add(Record(clock, "wage_unpaid", organization.Id, resident.Id,
                        $"Le salaire de {resident.Name} est dû mais la trésorerie de {organization.Name} est insuffisante."));
                    continue;
                }
                organization.Cash -= wage;
            }
            else if (workplace is not null)
            {
                if (workplace.BusinessCash < wage)
                {
                    newEvents.Add(Record(clock, "wage_unpaid", workplace.Id, resident.Id,
                        $"Le salaire de {resident.Name} est dû mais la caisse de {workplace.Name} est insuffisante."));
                    continue;
                }
                workplace.BusinessCash -= wage;
            }
            resident.PersonalCash += wage;
            resident.Economy.LastWagePaidDay = clock.Day;
            newEvents.Add(Record(clock, "wage_paid", organization?.Id ?? workplace?.Id ?? "economy", resident.Id,
                $"{resident.Name} reçoit son salaire journalier de {wage:0.00} €."));
        }
    }

    private void CollectRent(CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        int week = clock.TotalMinutes / (7 * 1440);
        foreach (Resident resident in city.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            resident.Economy.Clamp();
            if (resident.Economy.LastRentWeek == week || resident.Economy.WeeklyRentShare <= 0m) continue;
            decimal due = resident.Economy.WeeklyRentShare + resident.Economy.RentArrears;
            decimal paid = Math.Min(resident.PersonalCash, due);
            resident.PersonalCash -= paid;
            resident.Economy.RentArrears = due - paid;
            resident.Economy.LastRentWeek = week;
            if (resident.Economy.RentArrears == 0m)
                newEvents.Add(Record(clock, "rent_paid", resident.Id, resident.HomeBuildingId,
                    $"{resident.Name} paie {paid:0.00} € de sa part de loyer."));
            else
                newEvents.Add(Record(clock, "rent_missed", resident.Id, resident.HomeBuildingId,
                    $"{resident.Name} ne peut pas payer toute sa part de loyer; arriéré : {resident.Economy.RentArrears:0.00} €."));
        }
        foreach (string householdId in city.Households.Keys) SyncHouseholdAggregate(city, householdId);
    }

    private void CreateDrugDemand(CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        foreach (Resident resident in city.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            resident.Economy.Clamp();
            if (resident.AwayFromCity || resident.Economy.DailyDrugDemandUnits <= 0 || resident.Economy.LastDrugDemandDay == clock.Day) continue;
            resident.Economy.DrugDemandUnits += resident.Economy.DailyDrugDemandUnits;
            resident.Economy.LastDrugDemandDay = clock.Day;
            newEvents.Add(Record(clock, "drug_demand_created", resident.Id, null,
                $"{resident.Name} recherche {resident.Economy.DailyDrugDemandUnits} dose(s); demande en attente : {resident.Economy.DrugDemandUnits}."));
        }
    }

    private void Restock(CrimePoint point, CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        if (point.Stock > point.RestockThreshold) return;
        CriminalGroup? group = city.CriminalGroups.GetValueOrDefault(point.OwnerGroupId);
        if (group is null) return;
        decimal cost = point.RestockBatch * point.WholesaleUnitCost;
        if (group.Cash < cost) return;
        group.Cash -= cost;
        point.Stock += point.RestockBatch;
        newEvents.Add(Record(clock, "drug_point_restocked", group.Id, point.Id,
            $"Le point {point.Id} est réapprovisionné de {point.RestockBatch} dose(s) pour {cost:0.00} €."));
    }

    private void ResolveDrugSales(CrimePoint point, CityWorld city, WorldClock clock, List<WorldEvent> newEvents)
    {
        Resident[] sellers = point.SellerIds
            .Where(city.Residents.ContainsKey)
            .Select(id => city.Residents[id])
            .Where(resident => resident.Archetype == NpcArchetype.Dealer && resident.CurrentLocationId == point.BuildingId)
            .OrderBy(resident => resident.Id, StringComparer.Ordinal)
            .ToArray();
        if (sellers.Length == 0) return;
        Resident[] customers = city.Residents.Values
            .Where(resident => resident.CurrentLocationId == point.BuildingId && !point.SellerIds.Contains(resident.Id) && resident.Economy.DrugDemandUnits > 0 && resident.PersonalCash >= point.UnitPrice)
            .OrderBy(resident => resident.Id, StringComparer.Ordinal)
            .ToArray();
        foreach (Resident customer in customers)
        {
            if (point.Stock <= 0) break;
            Resident seller = sellers[FoodIndex(customer.Id, sellers.Length)];
            decimal price = point.UnitPrice;
            customer.PersonalCash -= price;
            decimal dealerShare = Math.Round(price * 0.70m, 2);
            seller.PersonalCash += dealerShare;
            CriminalGroup? group = city.CriminalGroups.GetValueOrDefault(point.OwnerGroupId);
            if (group is not null) group.Cash += price - dealerShare;
            point.Stock--;
            point.Heat = Math.Clamp(point.Heat + 0.01f, 0f, 1f);
            customer.Economy.DrugDemandUnits--;
            newEvents.Add(Record(clock, "drug_sale", seller.Id, customer.Id,
                $"{seller.Name} vend une dose à {customer.Name} pour {price:0.00} €; stock du point : {point.Stock}.", point.BuildingId));
        }
        if (customers.Length > 0 && point.Stock == 0 && point.LastStockoutDay != clock.Day)
        {
            point.LastStockoutDay = clock.Day;
            newEvents.Add(Record(clock, "drug_stockout", point.Id, null,
                $"Le point {point.Id} n'a plus de stock malgré une demande présente.", point.BuildingId));
        }
    }

    private static int FoodIndex(string id, int count)
    {
        unchecked
        {
            uint hash = 2166136261u;
            foreach (char character in id) hash = (hash ^ character) * 16777619u;
            return (int)(hash % (uint)count);
        }
    }

    private static bool IsOpen(CityBuilding building, int minute)
        => building.OpenToPublic && (building.OpeningMinute <= building.ClosingMinute
            ? minute >= building.OpeningMinute && minute < building.ClosingMinute
            : minute >= building.OpeningMinute || minute < building.ClosingMinute);

    private static void RegisterBusinessRevenue(CityWorld city, CityBuilding building, decimal amount)
    {
        building.BusinessCash += amount;
        Organization? organization = city.Organizations.Values.FirstOrDefault(item => item.BuildingId == building.Id);
        if (organization is not null) organization.Cash += amount;
    }

    private static string? FindProductNeedingRestock(Resident resident)
    {
        if (resident.Economy.FoodUnits <= resident.Economy.FoodRestockThreshold) return "food-ration";
        return resident.ProductThresholds
            .OrderBy(item => item.Key, StringComparer.Ordinal)
            .Where(item => resident.Inventory.GetValueOrDefault(item.Key) <= item.Value)
            .Select(item => item.Key)
            .FirstOrDefault();
    }

    public static void SyncHouseholdAggregate(CityWorld city, string householdId)
    {
        if (!city.Households.TryGetValue(householdId, out Household? household)) return;
        Resident[] residents = household.ResidentIds
            .Where(city.Residents.ContainsKey)
            .Select(id => city.Residents[id])
            .ToArray();
        household.FoodUnits = residents.Sum(resident => resident.Economy.FoodUnits);
        household.FoodCapacity = Math.Max(1, residents.Sum(resident => resident.Economy.FoodCapacity));
        household.FoodRestockThreshold = residents.Length == 0 ? 0 : residents.Sum(resident => resident.Economy.FoodRestockThreshold);
        household.RentArrears = residents.Sum(resident => resident.Economy.RentArrears);
        household.LastFoodConsumptionDay = residents.Length == 0 ? -1 : residents.Min(resident => resident.Economy.LastFoodConsumptionDay);
        household.LastRentWeek = residents.Length == 0 ? -1 : residents.Min(resident => resident.Economy.LastRentWeek);
        household.LastFoodShortageDay = residents.Length == 0 ? -1 : residents.Max(resident => resident.Economy.LastFoodShortageDay);
        household.Inventory.Clear();
        foreach (Resident resident in residents)
            foreach (KeyValuePair<string, int> item in resident.Inventory)
                household.Inventory[item.Key] = household.Inventory.GetValueOrDefault(item.Key) + item.Value;
    }

    private WorldEvent Record(WorldClock clock, string type, string sourceId, string? targetId, string description, string? locationId = null)
        => new(++_eventSequence, clock.Day, clock.MinuteOfDay, type, sourceId, targetId, description, false)
        {
            LocationId = locationId
        };
}
