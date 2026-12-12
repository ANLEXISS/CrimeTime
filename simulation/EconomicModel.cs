namespace CrimeTime.Simulation;

public sealed record ProductSupplyRule(
    string ProductId,
    string SupplierBuildingId,
    int PurchaseQuantity,
    int UnitsProvidedPerPurchase);

/// <summary>
/// Mutable economic variables read by the simulation. The values describe a
/// need or an obligation; they are not random action probabilities.
/// </summary>
public sealed class NpcEconomicState
{
    public decimal DailyWage { get; set; }
    public int DailyFoodNeed { get; set; } = 1;
    public int FoodUnits { get; set; } = 6;
    public int FoodCapacity { get; set; } = 12;
    public int FoodRestockThreshold { get; set; } = 2;
    public decimal WeeklyRentShare { get; set; }
    public decimal RentArrears { get; set; }
    public int LastFoodConsumptionDay { get; set; } = -1;
    public int LastRentWeek { get; set; } = -1;
    public int LastFoodShortageDay { get; set; } = -1;
    public int DailyDrugDemandUnits { get; set; }
    public int DrugDemandUnits { get; set; }
    public int LastWagePaidDay { get; set; } = -1;
    public int LastDrugDemandDay { get; set; } = -1;

    public void Clamp()
    {
        DailyWage = Math.Max(0m, DailyWage);
        DailyFoodNeed = Math.Clamp(DailyFoodNeed, 0, 10);
        FoodCapacity = Math.Clamp(FoodCapacity, 1, 10000);
        FoodUnits = Math.Clamp(FoodUnits, 0, FoodCapacity);
        FoodRestockThreshold = Math.Clamp(FoodRestockThreshold, 0, FoodCapacity);
        WeeklyRentShare = Math.Max(0m, WeeklyRentShare);
        RentArrears = Math.Max(0m, RentArrears);
        DailyDrugDemandUnits = Math.Clamp(DailyDrugDemandUnits, 0, 20);
        DrugDemandUnits = Math.Clamp(DrugDemandUnits, 0, 100);
    }
}
