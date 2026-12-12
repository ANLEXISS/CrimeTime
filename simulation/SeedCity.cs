namespace CrimeTime.Simulation;

public static class SeedCity
{
    public static CityWorld Create()
    {
        var city = new CityWorld();
        AddBuildings(city);
        AddOrganizations(city);
        AddHouseholds(city);
        AddResidents(city);
        city.Organizations["org-bank"].ManagerResidentId = "res-claire";
        city.Organizations["org-city"].ManagerResidentId = "res-sofia";
        city.Organizations["org-factory"].ManagerResidentId = "res-bruno";
        city.Organizations["org-hospital"].ManagerResidentId = "res-ines";
        AddVehicles(city);
        AddRelationships(city);
        AddObjects(city);
        AddSecurityDevices(city);
        AddCommerce(city);
        AddExpandedPopulation(city);
        AddCriminalEcosystem(city);
        AddVacations(city);
        InitializeEconomicState(city);
        AddEventSemantics(city);
        AddCausalRules(city);
        city.RebuildRoadNetwork();
        return city;
    }

    private static void AddBuildings(CityWorld city)
    {
        Add(city, "house-north-01", "Maison des Martin", BuildingKind.House, DistrictKind.ResidentialNorth, SecurityLevel.Low);
        Add(city, "house-north-02", "Maison des Moreau", BuildingKind.House, DistrictKind.ResidentialNorth, SecurityLevel.Low);
        Add(city, "house-south-01", "Maison des Bernard", BuildingKind.House, DistrictKind.ResidentialSouth, SecurityLevel.Low);
        Add(city, "house-south-02", "Maison des Petit", BuildingKind.House, DistrictKind.ResidentialSouth, SecurityLevel.Low);
        Add(city, "apartments-north", "Résidence des Tilleuls", BuildingKind.ApartmentBuilding, DistrictKind.ResidentialNorth, SecurityLevel.Low);
        Add(city, "apartments-south", "Résidence du Parc", BuildingKind.ApartmentBuilding, DistrictKind.ResidentialSouth, SecurityLevel.Medium);
        Add(city, "office-centre", "Bureau Central", BuildingKind.Office, DistrictKind.CityCentre, SecurityLevel.Medium);
        Add(city, "bank-centre", "Banque Centrale", BuildingKind.Bank, DistrictKind.CityCentre, SecurityLevel.High, true, 9 * 60, 17 * 60);
        Add(city, "shop-centre", "Épicerie Martin", BuildingKind.Shop, DistrictKind.Commercial, SecurityLevel.Low, true, 7 * 60, 20 * 60);
        Add(city, "supermarket-commercial", "Supermarché Horizon", BuildingKind.Supermarket, DistrictKind.Commercial, SecurityLevel.Medium, true, 7 * 60, 21 * 60);
        Add(city, "restaurant-centre", "Le Relais", BuildingKind.Restaurant, DistrictKind.CityCentre, SecurityLevel.Low, true, 11 * 60, 23 * 60);
        Add(city, "garage-industrial", "Garage Dubois", BuildingKind.Garage, DistrictKind.Industrial, SecurityLevel.Medium, true, 8 * 60, 19 * 60);
        Add(city, "gas-station", "Station 24", BuildingKind.GasStation, DistrictKind.Commercial, SecurityLevel.Medium, true, 0, 24 * 60);
        Add(city, "hotel-centre", "Hôtel Bellevue", BuildingKind.Hotel, DistrictKind.CityCentre, SecurityLevel.Medium, true, 0, 24 * 60);
        Add(city, "warehouse-industrial", "Entrepôt Nord", BuildingKind.Warehouse, DistrictKind.Industrial, SecurityLevel.High);
        Add(city, "factory-industrial", "Usine Métal", BuildingKind.Factory, DistrictKind.Industrial, SecurityLevel.Medium);
        Add(city, "city-hall", "Hôtel de ville", BuildingKind.CityHall, DistrictKind.Civic, SecurityLevel.Medium, true, 8 * 60, 18 * 60);
        Add(city, "police-station", "Commissariat", BuildingKind.PoliceStation, DistrictKind.Civic, SecurityLevel.High, true, 0, 24 * 60);
        Add(city, "fire-station", "Caserne", BuildingKind.FireStation, DistrictKind.Civic, SecurityLevel.High, true, 0, 24 * 60);
        Add(city, "hospital", "Hôpital Saint-Pierre", BuildingKind.Hospital, DistrictKind.Civic, SecurityLevel.High, true, 0, 24 * 60);
        Add(city, "school", "École Jean Moulin", BuildingKind.School, DistrictKind.Civic, SecurityLevel.Low, true, 8 * 60, 17 * 60);
        Add(city, "central-park", "Parc municipal", BuildingKind.Park, DistrictKind.CityCentre, SecurityLevel.None, true, 6 * 60, 22 * 60);
        Add(city, "bus-station", "Gare routière", BuildingKind.BusStation, DistrictKind.CityCentre, SecurityLevel.Medium, true, 5 * 60, 23 * 60);
        Add(city, "apartment-east", "Résidence des Forges", BuildingKind.ApartmentBlock, DistrictKind.ResidentialNorth, SecurityLevel.Low);
        Add(city, "apartment-west", "Résidence des Acacias", BuildingKind.ApartmentBlock, DistrictKind.ResidentialSouth, SecurityLevel.Low);
        Add(city, "house-east-01", "Maison des Lefèvre", BuildingKind.House, DistrictKind.ResidentialNorth, SecurityLevel.Low);
        Add(city, "house-east-02", "Maison des Diallo", BuildingKind.House, DistrictKind.ResidentialNorth, SecurityLevel.Low);
        Add(city, "house-west-01", "Maison des Nguyen", BuildingKind.House, DistrictKind.ResidentialSouth, SecurityLevel.Low);
        Add(city, "market-south", "Marché des Quais", BuildingKind.Market, DistrictKind.Commercial, SecurityLevel.Low, true, 6 * 60, 20 * 60);
        Add(city, "pharmacy-centre", "Pharmacie du Centre", BuildingKind.Pharmacy, DistrictKind.CityCentre, SecurityLevel.Low, true, 8 * 60, 20 * 60);
        Add(city, "nightclub-east", "Le Transit", BuildingKind.Nightclub, DistrictKind.Commercial, SecurityLevel.Medium, true, 20 * 60, 5 * 60);
        Add(city, "pawnshop-industrial", "Comptoir Seconde Main", BuildingKind.PawnShop, DistrictKind.Industrial, SecurityLevel.Medium, true, 9 * 60, 19 * 60);
        Add(city, "parking-centre", "Parking du Canal", BuildingKind.ParkingLot, DistrictKind.CityCentre, SecurityLevel.Low, true, 0, 24 * 60);
        Add(city, "abandoned-warehouse", "Entrepôt désaffecté", BuildingKind.AbandonedBuilding, DistrictKind.Industrial, SecurityLevel.Low);
        Add(city, "construction-site", "Chantier de la rocade", BuildingKind.ConstructionSite, DistrictKind.Industrial, SecurityLevel.Low);
    }

    private static void AddOrganizations(CityWorld city)
    {
        AddOrg(city, "org-city", "Municipalité", BuildingKind.CityHall, "city-hall", SecurityLevel.Medium);
        AddOrg(city, "org-police", "Police municipale", BuildingKind.PoliceStation, "police-station", SecurityLevel.High);
        AddOrg(city, "org-fire", "Pompiers", BuildingKind.FireStation, "fire-station", SecurityLevel.High);
        AddOrg(city, "org-hospital", "Hôpital Saint-Pierre", BuildingKind.Hospital, "hospital", SecurityLevel.High);
        AddOrg(city, "org-school", "Éducation municipale", BuildingKind.School, "school", SecurityLevel.Low);
        AddOrg(city, "org-bank", "Banque Centrale", BuildingKind.Bank, "bank-centre", SecurityLevel.High);
        AddOrg(city, "org-supermarket", "Horizon Commerce", BuildingKind.Supermarket, "supermarket-commercial", SecurityLevel.Medium);
        AddOrg(city, "org-factory", "Usine Métal", BuildingKind.Factory, "factory-industrial", SecurityLevel.Medium);
        AddOrg(city, "org-hotel", "Hôtel Bellevue", BuildingKind.Hotel, "hotel-centre", SecurityLevel.Medium);
    }

    private static void AddHouseholds(CityWorld city)
    {
        AddHousehold(city, "home-martin", "house-north-01", 850m);
        AddHousehold(city, "home-moreau", "house-north-02", 420m);
        AddHousehold(city, "home-bernard", "house-south-01", 1200m);
        AddHousehold(city, "home-petit", "house-south-02", 300m);
        AddHousehold(city, "home-tilleuls-01", "apartments-north", 600m);
        AddHousehold(city, "home-tilleuls-02", "apartments-north", 500m);
        AddHousehold(city, "home-parc-01", "apartments-south", 900m);
        AddHousehold(city, "home-parc-02", "apartments-south", 350m);
        AddHousehold(city, "home-forges-01", "apartment-east", 680m);
        AddHousehold(city, "home-forges-02", "apartment-east", 420m);
        AddHousehold(city, "home-acacias-01", "apartment-west", 550m);
        AddHousehold(city, "home-acacias-02", "apartment-west", 390m);
        AddHousehold(city, "home-lefevre", "house-east-01", 720m);
        AddHousehold(city, "home-diallo", "house-east-02", 640m);
        AddHousehold(city, "home-nguyen", "house-west-01", 500m);
    }

    private static void AddResidents(CityWorld city)
    {
        AddWorker(city, "res-alice", "Alice Martin", 36, OccupationKind.BankEmployee, "home-martin", "house-north-01", "bank-centre", "org-bank", 1, "sedan-alice");
        AddWorker(city, "res-bruno", "Bruno Martin", 39, OccupationKind.DeliveryDriver, "home-martin", "house-north-01", "warehouse-industrial", "org-factory", 2, "van-bruno");
        AddWorker(city, "res-claire", "Claire Moreau", 29, OccupationKind.OfficeWorker, "home-moreau", "house-north-02", "office-centre", "org-city", 3, "compact-claire");
        AddWorker(city, "res-david", "David Moreau", 17, OccupationKind.Student, "home-moreau", "house-north-02", "school", "org-school", 4, "bicycle-david");
        AddWorker(city, "res-elise", "Élise Bernard", 44, OccupationKind.PoliceOfficer, "home-bernard", "house-south-01", "police-station", "org-police", 5, "police-elise");
        AddWorker(city, "res-franck", "Franck Bernard", 46, OccupationKind.Firefighter, "home-bernard", "house-south-01", "fire-station", "org-fire", 6, "fire-engine-franck");
        AddWorker(city, "res-yves", "Yves Diallo", 51, OccupationKind.PoliceOfficer, "home-diallo", "house-east-02", "police-station", "org-police", 37, "police-supervisor");
        AddWorker(city, "res-gabriel", "Gabriel Petit", 52, OccupationKind.Mechanic, "home-petit", "house-south-02", "garage-industrial", null, 7, "van-gabriel");
        AddWorker(city, "res-helene", "Hélène Petit", 49, OccupationKind.Shopkeeper, "home-petit", "house-south-02", "shop-centre", null, 8, "compact-helene");
        AddWorker(city, "res-ines", "Inès Leroy", 33, OccupationKind.Doctor, "home-tilleuls-01", "apartments-north", "hospital", "org-hospital", 9, "compact-ines");
        AddWorker(city, "res-jules", "Jules Leroy", 35, OccupationKind.Chef, "home-tilleuls-01", "apartments-north", "restaurant-centre", null, 10, null);
        AddWorker(city, "res-kamel", "Kamel Benali", 28, OccupationKind.FactoryWorker, "home-tilleuls-02", "apartments-north", "factory-industrial", "org-factory", 11, "motorcycle-kamel");
        AddWorker(city, "res-laure", "Laure Benali", 27, OccupationKind.Nurse, "home-tilleuls-02", "apartments-north", "hospital", "org-hospital", 12, "ambulance-laure");
        AddWorker(city, "res-marc", "Marc Robert", 61, OccupationKind.Retired, "home-parc-01", "apartments-south", null, null, 13, "bicycle-marc");
        AddWorker(city, "res-nadia", "Nadia Robert", 58, OccupationKind.Retired, "home-parc-01", "apartments-south", null, null, 14, null);
        AddWorker(city, "res-olivier", "Olivier Garcia", 41, OccupationKind.HotelWorker, "home-parc-02", "apartments-south", "hotel-centre", "org-hotel", 15, "compact-olivier");
        AddWorker(city, "res-paula", "Paula Garcia", 39, OccupationKind.Cashier, "home-parc-02", "apartments-south", "supermarket-commercial", "org-supermarket", 16, "compact-paula");
        AddWorker(city, "res-quentin", "Quentin Roy", 22, OccupationKind.Unemployed, "home-tilleuls-01", "apartments-north", null, null, 17, null);
        AddWorker(city, "res-rachel", "Rachel Roy", 20, OccupationKind.Student, "home-tilleuls-01", "apartments-north", "school", "org-school", 18, "bicycle-rachel");
    }

    private static void AddVehicles(CityWorld city)
    {
        AddVehicle(city, "sedan-alice", "Berline grise", VehicleKind.Sedan, "res-alice", "house-north-01");
        AddVehicle(city, "van-bruno", "Fourgon de livraison", VehicleKind.Van, "res-bruno", "house-north-01");
        AddVehicle(city, "compact-claire", "Citadine bleue", VehicleKind.CompactCar, "res-claire", "house-north-02");
        AddVehicle(city, "bicycle-david", "Vélo rouge", VehicleKind.Bicycle, "res-david", "house-north-02");
        AddVehicle(city, "police-elise", "Véhicule de service", VehicleKind.PoliceCar, "res-elise", "police-station");
        AddVehicle(city, "fire-engine-franck", "Fourgon pompe-tonne", VehicleKind.FireEngine, "res-franck", "fire-station");
        AddVehicle(city, "police-supervisor", "Véhicule d'intervention", VehicleKind.PoliceCar, "res-yves", "police-station");
        AddVehicle(city, "van-gabriel", "Fourgon atelier", VehicleKind.Van, "res-gabriel", "house-south-02");
        AddVehicle(city, "compact-helene", "Citadine blanche", VehicleKind.CompactCar, "res-helene", "house-south-02");
        AddVehicle(city, "compact-ines", "Citadine verte", VehicleKind.CompactCar, "res-ines", "apartments-north");
        AddVehicle(city, "ambulance-laure", "Ambulance de garde", VehicleKind.Ambulance, "res-laure", "hospital");
        AddVehicle(city, "motorcycle-kamel", "Moto noire", VehicleKind.Motorcycle, "res-kamel", "apartments-north");
        AddVehicle(city, "bicycle-marc", "Vélo ancien", VehicleKind.Bicycle, "res-marc", "apartments-south");
        AddVehicle(city, "compact-olivier", "Citadine rouge", VehicleKind.CompactCar, "res-olivier", "apartments-south");
        AddVehicle(city, "compact-paula", "Citadine jaune", VehicleKind.CompactCar, "res-paula", "apartments-south");
        AddVehicle(city, "bicycle-rachel", "Vélo noir", VehicleKind.Bicycle, "res-rachel", "apartments-north");
    }

    private static void AddRelationships(CityWorld city)
    {
        AddRelation(city, "rel-alice-bruno", "res-alice", "res-bruno", RelationshipKind.Sibling, 9);
        AddRelation(city, "rel-claire-david", "res-claire", "res-david", RelationshipKind.Sibling, 8);
        AddRelation(city, "rel-elise-franck", "res-elise", "res-franck", RelationshipKind.Partner, 10);
        AddRelation(city, "rel-gabriel-helene", "res-gabriel", "res-helene", RelationshipKind.Partner, 10);
        AddRelation(city, "rel-ines-jules", "res-ines", "res-jules", RelationshipKind.Partner, 9);
        AddRelation(city, "rel-kamel-laure", "res-kamel", "res-laure", RelationshipKind.Partner, 9);
        AddRelation(city, "rel-marc-nadia", "res-marc", "res-nadia", RelationshipKind.Partner, 10);
        AddRelation(city, "rel-olivier-paula", "res-olivier", "res-paula", RelationshipKind.Partner, 9);
        AddRelation(city, "rel-david-rachel", "res-david", "res-rachel", RelationshipKind.Friend, 6);
        AddRelation(city, "rel-alice-claire", "res-alice", "res-claire", RelationshipKind.Colleague, 5);
        AddRelation(city, "rel-kamel-gabriel", "res-kamel", "res-gabriel", RelationshipKind.Colleague, 4);
    }

    private static void AddObjects(CityWorld city)
    {
        AddObject(city, "bank-vault", "Coffre principal", "coffre", "bank-centre", 250000m);
        AddObject(city, "bank-cash-desk", "Caisse sécurisée", "argent", "bank-centre", 18000m);
        AddObject(city, "police-evidence", "Salle des scellés", "preuves", "police-station", 0m);
        AddObject(city, "warehouse-electronics", "Palette électronique", "marchandise", "warehouse-industrial", 45000m);
        AddObject(city, "hotel-master-key", "Passe général hôtel", "clé", "hotel-centre", 0m);
        AddObject(city, "cityhall-archives", "Archives municipales", "documents", "city-hall", 0m);
        AddObject(city, "hospital-medicine", "Réserve de médicaments", "médicaments", "hospital", 12000m);
    }

    private static void AddSecurityDevices(CityWorld city)
    {
        AddDevice(city, "bank-camera-front", "Caméra entrée banque", SecurityDeviceKind.Camera, "bank-centre", SecurityLevel.High);
        AddDevice(city, "bank-camera-vault", "Caméra zone coffre", SecurityDeviceKind.Camera, "bank-centre", SecurityLevel.Critical);
        AddDevice(city, "bank-alarm", "Alarme banque", SecurityDeviceKind.Alarm, "bank-centre", SecurityLevel.High);
        AddDevice(city, "bank-lock-front", "Serrure entrée banque", SecurityDeviceKind.Lock, "bank-centre", SecurityLevel.High);
        AddDevice(city, "bank-safe", "Protection coffre", SecurityDeviceKind.Safe, "bank-centre", SecurityLevel.Critical);
        AddDevice(city, "police-camera-evidence", "Caméra salle des scellés", SecurityDeviceKind.Camera, "police-station", SecurityLevel.Critical);
        AddDevice(city, "police-lock-evidence", "Serrure salle des scellés", SecurityDeviceKind.Lock, "police-station", SecurityLevel.Critical);
        AddDevice(city, "warehouse-camera", "Caméra entrepôt", SecurityDeviceKind.Camera, "warehouse-industrial", SecurityLevel.High);
        AddDevice(city, "warehouse-lock", "Serrure entrepôt", SecurityDeviceKind.Lock, "warehouse-industrial", SecurityLevel.High);
        AddDevice(city, "hotel-camera-lobby", "Caméra hall hôtel", SecurityDeviceKind.Camera, "hotel-centre", SecurityLevel.Medium);
        AddDevice(city, "hotel-master-lock", "Armoire passe général", SecurityDeviceKind.Lock, "hotel-centre", SecurityLevel.Medium);
    }

    private static void AddCommerce(CityWorld city)
    {
        AddOffer(city, "shop-centre", "pain", 80, 2.20m);
        AddOffer(city, "shop-centre", "cafe", 120, 1.80m);
        AddOffer(city, "supermarket-commercial", "pain", 300, 1.90m);
        AddOffer(city, "supermarket-commercial", "produits-frais", 180, 8.50m);
        AddOffer(city, "supermarket-commercial", "repas-rapide", 120, 6.50m);
        AddOffer(city, "supermarket-commercial", "produits-menagers", 90, 12m);
        AddOffer(city, "supermarket-commercial", "food-ration", 240, 6m);
        AddOffer(city, "restaurant-centre", "repas-restaurant", 200, 18m);
        AddOffer(city, "gas-station", "carburant", 500, 35m);
        AddOffer(city, "hotel-centre", "nuit-hotel", 80, 95m);
        foreach (CityBuilding building in city.Buildings.Values.Where(item => item.OpenToPublic && item.Prices.Count > 0))
            building.BusinessCash = 2500m;
        city.Add(new ProductSupplyRule("food-ration", "supermarket-commercial", 1, 4));
        city.Add(new ProductSupplyRule("produits-menagers", "supermarket-commercial", 1, 1));
        city.Add(new ProductSupplyRule("pain", "shop-centre", 1, 1));
    }

    private static void AddOffer(CityWorld city, string buildingId, string itemId, int quantity, decimal price)
    {
        city.Buildings[buildingId].Inventory[itemId] = quantity;
        city.Buildings[buildingId].Prices[itemId] = price;
    }

    private static void AddVacations(CityWorld city)
    {
        city.Residents["res-alice"].Vacations.Add(new VacationPeriod(14 * 1440, 21 * 1440, "outside:coast", "Congés d'été"));
        city.Residents["res-bruno"].Vacations.Add(new VacationPeriod(14 * 1440, 21 * 1440, "outside:coast", "Congés d'été"));
        city.Residents["res-marc"].Vacations.Add(new VacationPeriod(4 * 1440, 7 * 1440, "outside:mountains", "Séjour familial"));
        city.Residents["res-nadia"].Vacations.Add(new VacationPeriod(4 * 1440, 7 * 1440, "outside:mountains", "Séjour familial"));
    }

    private static void AddEventSemantics(CityWorld city)
    {
        city.AddEventSemantics("traffic_accident", new NpcEventSemantics(new[] { "threat", "public_safety" }, 0.92f, 0.75f, 0.02f, 0.95f, 1f));
        city.AddEventSemantics("emergency_dispatch_requested", new NpcEventSemantics(new[] { "public_safety", "authority_response" }, 0.55f, 0.45f, 0.02f, 0.65f, 1f));
        city.AddEventSemantics("pickpocket_attempt", new NpcEventSemantics(new[] { "crime", "property", "threat" }, 0.72f, 0.65f, 0.2f, 0.72f, 0.35f));
        city.AddEventSemantics("territory_attack", new NpcEventSemantics(new[] { "conflict", "threat", "territory" }, 0.82f, 0.62f, 0.4f, 0.75f, 0.3f));
        city.AddEventSemantics("food_shortage", new NpcEventSemantics(new[] { "need", "economic" }, 0.18f, 0.2f, 0.1f, 0.5f, 0.1f));
        city.AddEventSemantics("rent_missed", new NpcEventSemantics(new[] { "need", "economic", "administrative" }, 0.18f, 0.2f, 0.1f, 0.5f, 0.1f));
        city.AddEventSemantics("absence_detected", new NpcEventSemantics(new[] { "anomaly", "social" }, 0.25f, 0.1f, 0.05f, 0.45f, 0.2f));
        city.AddEventSemantics("social_betrayal", new NpcEventSemantics(new[] { "social", "conflict" }, 0.2f, 0.7f, 0.15f, 0.45f, 0.2f));
        city.AddEventSemantics("social_help", new NpcEventSemantics(new[] { "social" }, 0.2f, 0.05f, 0.15f, 0.45f, 0.2f));
    }

    private static void AddCausalRules(CityWorld city)
    {
        foreach (CausalRule rule in CausalEventSystem.DefaultRules().Values) city.AddCausalRule(rule);
    }

    private static void Add(CityWorld city, string id, string name, BuildingKind kind, DistrictKind district, SecurityLevel security, bool publicBuilding = false, int opening = 8 * 60, int closing = 18 * 60)
    {
        var building = new CityBuilding(id, name, kind, district, security)
        {
            OpenToPublic = publicBuilding,
            OpeningMinute = opening,
            ClosingMinute = closing
        };
        (building.PositionX, building.PositionY, building.Width, building.Depth) = Geometry(id);
        city.Add(building);
    }

    private static (float X, float Y, float Width, float Depth) Geometry(string id) => id switch
    {
        "house-north-01" => (0, 0, 10, 8),
        "house-north-02" => (0, 4, 10, 8),
        "apartments-north" => (4, 0, 14, 12),
        "office-centre" => (8, 0, 14, 12),
        "bank-centre" => (13, 0, 12, 12),
        "school" => (8, 5, 16, 12),
        "city-hall" => (14, 5, 14, 12),
        "police-station" => (18, 5, 12, 10),
        "hospital" => (14, 10, 18, 14),
        "shop-centre" => (13, -5, 8, 8),
        "supermarket-commercial" => (18, -5, 16, 12),
        "restaurant-centre" => (8, -5, 10, 8),
        "hotel-centre" => (14, -5, 14, 14),
        "apartments-south" => (8, -12, 14, 12),
        "house-south-01" => (0, -12, 10, 8),
        "house-south-02" => (4, -12, 10, 8),
        "garage-industrial" => (25, -8, 12, 8),
        "warehouse-industrial" => (25, -13, 16, 12),
        "factory-industrial" => (32, -13, 18, 14),
        "gas-station" => (25, -3, 10, 8),
        "central-park" => (21, 6, 20, 18),
        "bus-station" => (4, 7, 14, 8),
        "apartment-east" => (42, 0, 16, 14),
        "apartment-west" => (-14, -2, 16, 14),
        "house-east-01" => (42, 10, 10, 8),
        "house-east-02" => (52, 10, 10, 8),
        "house-west-01" => (-14, -12, 10, 8),
        "market-south" => (43, -9, 14, 10),
        "pharmacy-centre" => (33, 5, 8, 8),
        "nightclub-east" => (50, -5, 12, 10),
        "pawnshop-industrial" => (40, -18, 12, 8),
        "parking-centre" => (31, 0, 12, 8),
        "abandoned-warehouse" => (48, -19, 16, 12),
        "construction-site" => (62, -18, 18, 14),
        _ => (0, 0, 8, 8)
    };

    private static void AddOrg(CityWorld city, string id, string name, BuildingKind kind, string buildingId, SecurityLevel security)
        => city.Add(new Organization(id, name, kind, buildingId) { Security = security });

    private static void AddHousehold(CityWorld city, string id, string buildingId, decimal cash)
    {
        CityBuilding building = city.Buildings[buildingId];
        decimal rent = building.Kind is BuildingKind.ApartmentBuilding or BuildingKind.ApartmentBlock ? 180m : 120m;
        city.Add(new Household(id, buildingId) { Cash = cash, WeeklyRent = rent, FoodCapacity = 24, FoodUnits = 12 });
    }

    private static void InitializeEconomicState(CityWorld city)
    {
        foreach (Organization organization in city.Organizations.Values)
            organization.Cash = Math.Max(organization.Cash, 5000m);

        foreach (Resident resident in city.Residents.Values)
        {
            resident.Economy.DailyWage = resident.Occupation switch
            {
                OccupationKind.Doctor => 180m,
                OccupationKind.PoliceOfficer or OccupationKind.Firefighter => 150m,
                OccupationKind.Nurse or OccupationKind.Teacher => 125m,
                OccupationKind.BankEmployee or OccupationKind.CivilServant => 130m,
                OccupationKind.FactoryWorker or OccupationKind.DeliveryDriver => 115m,
                OccupationKind.Mechanic or OccupationKind.Chef or OccupationKind.HotelWorker => 105m,
                OccupationKind.Shopkeeper or OccupationKind.Cashier or OccupationKind.OfficeWorker => 100m,
                _ => 0m
            };
            resident.Economy.DailyFoodNeed = resident.Age < 18 ? 1 : 1;
            Household household = city.Households[resident.HouseholdId];
            resident.Economy.FoodCapacity = 12;
            resident.Economy.FoodUnits = 6;
            resident.Economy.FoodRestockThreshold = 2;
            resident.Economy.WeeklyRentShare = household.WeeklyRent / Math.Max(1, household.ResidentIds.Count);
        }

        foreach (string householdId in city.Households.Keys)
            EconomicSimulation.SyncHouseholdAggregate(city, householdId);

        ConfigureDrugClient(city.Residents["res-quentin"], "nightclub-east");
        ConfigureDrugClient(city.Residents["res-chi"], "market-south");
        city.CriminalGroups["gang-east"].Cash = 1000m;
        city.CriminalGroups["gang-west"].Cash = 1000m;
        city.CrimePoints["crimepoint-east-nightclub"].Stock = 18;
        city.CrimePoints["crimepoint-west-market"].Stock = 18;
    }

    private static void ConfigureDrugClient(Resident resident, string locationId)
    {
        resident.Economy.DailyDrugDemandUnits = 1;
        resident.Schedule.Add(new ScheduleEntry(WeekdayMask.EveryDay, 20 * 60, 22 * 60, ActivityKind.FreeTime, locationId, Note: "drug-client"));
        resident.RoutineLocationIds.Add(locationId);
    }

    private static Resident AddWorker(CityWorld city, string id, string name, int age, OccupationKind occupation, string householdId, string homeId, string? workplaceId, string? employerId, int seed, string? vehicleId)
    {
        var resident = new Resident(id, name, age, occupation, householdId, homeId)
        {
            WorkplaceBuildingId = workplaceId,
            EmployerOrganizationId = employerId,
            VehicleId = vehicleId,
            PersonalCash = 60m + seed * 12m
        };
        resident.Behavior.RoutineCompliance = 0.74f + (seed % 5) * 0.05f;
        resident.Behavior.Punctuality = 0.62f + (seed % 6) * 0.06f;
        resident.Behavior.PurchaseReliability = 0.78f + (seed % 4) * 0.05f;
        resident.Behavior.Adaptability = 0.35f + (seed % 5) * 0.1f;
        resident.Behavior.StressSensitivity = 0.3f + (seed % 6) * 0.1f;
        resident.Behavior.MaximumDepartureDelayMinutes = 2 + seed % 8;
        BuildSchedule(resident);
        city.Add(resident);
        city.Households[householdId].ResidentIds.Add(id);
        city.Buildings[homeId].ResidentIds.Add(id);
        if (workplaceId is not null) city.Buildings[workplaceId].EmployeeIds.Add(id);
        if (employerId is not null) city.Organizations[employerId].MemberIds.Add(id);
        if (workplaceId is not null && employerId is not null)
            resident.EmploymentHistory.Add(new EmploymentRecord(employerId, workplaceId, occupation, 0));
        resident.RoutineLocationIds.Add(homeId);
        if (workplaceId is not null) resident.RoutineLocationIds.Add(workplaceId);
        resident.RoutineLocationIds.Add("supermarket-commercial");
        resident.RoutineLocationIds.Add("restaurant-centre");
        return resident;
    }

    private static void AddExpandedPopulation(CityWorld city)
    {
        AddWorker(city, "res-samir", "Samir Haddad", 31, OccupationKind.OfficeWorker, "home-forges-01", "apartment-east", "office-centre", "org-city", 19, "compact-samir");
        AddWorker(city, "res-lea", "Léa Fontaine", 26, OccupationKind.Nurse, "home-forges-01", "apartment-east", "pharmacy-centre", null, 20, "bicycle-lea");
        AddWorker(city, "res-yara", "Yara Ben Amar", 34, OccupationKind.Cashier, "home-forges-02", "apartment-east", "market-south", null, 21, "compact-yara");
        AddWorker(city, "res-mohamed", "Mohamed Keita", 42, OccupationKind.DeliveryDriver, "home-forges-02", "apartment-east", "market-south", null, 22, "van-mohamed");
        AddWorker(city, "res-antoine", "Antoine Rey", 23, OccupationKind.Mechanic, "home-lefevre", "house-east-01", "garage-industrial", null, 23, "motorcycle-antoine");
        AddWorker(city, "res-sofia", "Sofia Marin", 38, OccupationKind.CivilServant, "home-lefevre", "house-east-01", "city-hall", "org-city", 24, "compact-sofia");
        AddWorker(city, "res-kevin", "Kévin Marchal", 29, OccupationKind.HotelWorker, "home-diallo", "house-east-02", "hotel-centre", "org-hotel", 25, null);
        AddWorker(city, "res-lina", "Lina Ben Salem", 22, OccupationKind.Student, "home-diallo", "house-east-02", "school", "org-school", 26, "bicycle-lina");
        AddWorker(city, "res-jonas", "Jonas Meyer", 45, OccupationKind.FactoryWorker, "home-acacias-01", "apartment-west", "factory-industrial", "org-factory", 27, "van-jonas");
        AddWorker(city, "res-emma", "Emma Vidal", 33, OccupationKind.Teacher, "home-acacias-01", "apartment-west", "school", "org-school", 28, "compact-emma");
        AddWorker(city, "res-hugo", "Hugo Perrin", 37, OccupationKind.OfficeWorker, "home-acacias-02", "apartment-west", "office-centre", "org-city", 29, "compact-hugo");
        AddWorker(city, "res-inaya", "Inaya Ndiaye", 28, OccupationKind.Nurse, "home-acacias-02", "apartment-west", "hospital", "org-hospital", 30, null);
        AddWorker(city, "res-theo", "Théo Colin", 30, OccupationKind.Chef, "home-nguyen", "house-west-01", "restaurant-centre", null, 31, "bicycle-theo");
        AddWorker(city, "res-maya", "Maya Rossi", 24, OccupationKind.Cashier, "home-nguyen", "house-west-01", "supermarket-commercial", "org-supermarket", 32, "compact-maya");
        AddWorker(city, "res-lucas", "Lucas Petitjean", 19, OccupationKind.Student, "home-forges-01", "apartment-east", "school", "org-school", 33, "bicycle-lucas");
        AddWorker(city, "res-salome", "Salomé Durand", 40, OccupationKind.Shopkeeper, "home-forges-02", "apartment-east", "market-south", null, 34, null);
        AddWorker(city, "res-ibrahim", "Ibrahim Touré", 36, OccupationKind.Mechanic, "home-acacias-01", "apartment-west", "garage-industrial", null, 35, "van-ibrahim");
        AddWorker(city, "res-chi", "Chi Nguyen", 32, OccupationKind.Unemployed, "home-nguyen", "house-west-01", null, null, 36, null);

        AddVehicle(city, "compact-samir", "Citadine grise", VehicleKind.CompactCar, "res-samir", "apartment-east");
        AddVehicle(city, "bicycle-lea", "Vélo bleu", VehicleKind.Bicycle, "res-lea", "apartment-east");
        AddVehicle(city, "compact-yara", "Citadine orange", VehicleKind.CompactCar, "res-yara", "apartment-east");
        AddVehicle(city, "van-mohamed", "Fourgon blanc", VehicleKind.Van, "res-mohamed", "apartment-east");
        AddVehicle(city, "motorcycle-antoine", "Moto rouge", VehicleKind.Motorcycle, "res-antoine", "house-east-01");
        AddVehicle(city, "compact-sofia", "Citadine noire", VehicleKind.CompactCar, "res-sofia", "house-east-01");
        AddVehicle(city, "bicycle-lina", "Vélo jaune", VehicleKind.Bicycle, "res-lina", "house-east-02");
        AddVehicle(city, "van-jonas", "Fourgon bleu", VehicleKind.Van, "res-jonas", "apartment-west");
        AddVehicle(city, "compact-emma", "Citadine verte", VehicleKind.CompactCar, "res-emma", "apartment-west");
        AddVehicle(city, "compact-hugo", "Citadine blanche", VehicleKind.CompactCar, "res-hugo", "apartment-west");
        AddVehicle(city, "bicycle-theo", "Vélo gris", VehicleKind.Bicycle, "res-theo", "house-west-01");
        AddVehicle(city, "compact-maya", "Citadine violette", VehicleKind.CompactCar, "res-maya", "house-west-01");
        AddVehicle(city, "bicycle-lucas", "Vélo vert", VehicleKind.Bicycle, "res-lucas", "apartment-east");
        AddVehicle(city, "van-ibrahim", "Fourgon noir", VehicleKind.Van, "res-ibrahim", "apartment-west");
    }

    private static void AddCriminalEcosystem(CityWorld city)
    {
        Resident dealerEast = AddWorker(city, "res-dealer-east", "Nicolas Varga", 30, OccupationKind.Unemployed, "home-forges-02", "apartment-east", null, null, 41, "motorcycle-dealer-east");
        Resident dealerWest = AddWorker(city, "res-dealer-west", "Malik Rami", 35, OccupationKind.Unemployed, "home-acacias-02", "apartment-west", null, null, 42, "motorcycle-dealer-west");
        Resident pickpocketEast = AddWorker(city, "res-pickpocket-east", "Éric Lenoir", 27, OccupationKind.Unemployed, "home-forges-01", "apartment-east", null, null, 43, null);
        Resident pickpocketWest = AddWorker(city, "res-pickpocket-west", "Mina Kaba", 25, OccupationKind.Unemployed, "home-acacias-01", "apartment-west", null, null, 44, null);
        Resident gangLeader = AddWorker(city, "res-gang-leader", "Viktor Sanz", 43, OccupationKind.Unemployed, "home-nguyen", "house-west-01", null, null, 45, "sedan-gang-leader");
        Resident gangMember = AddWorker(city, "res-gang-member", "Jo Costa", 32, OccupationKind.Unemployed, "home-diallo", "house-east-02", null, null, 46, "motorcycle-gang-member");
        Resident rivalMember = AddWorker(city, "res-rival-member", "Nora Bell", 38, OccupationKind.Unemployed, "home-lefevre", "house-east-01", null, null, 47, null);

        ConfigureCriminal(dealerEast, NpcArchetype.Dealer, 0.18f, 0.14f, 0.03f, 0.58f, 0.35f, "nightclub-east");
        ConfigureCriminal(dealerWest, NpcArchetype.Dealer, 0.22f, 0.18f, 0.04f, 0.52f, 0.45f, "market-south");
        ConfigureCriminal(pickpocketEast, NpcArchetype.Pickpocket, 0.06f, 0.08f, 0.01f, 0.4f, 0.2f, "parking-centre");
        ConfigureCriminal(pickpocketWest, NpcArchetype.Pickpocket, 0.08f, 0.1f, 0.01f, 0.35f, 0.25f, "parking-centre");
        ConfigureCriminal(gangLeader, NpcArchetype.GangLeader, 0.2f, 0.22f, 0.05f, 0.4f, 0.85f, "nightclub-east");
        ConfigureCriminal(gangMember, NpcArchetype.GangMember, 0.16f, 0.18f, 0.5f, 0.32f, 0.65f, "nightclub-east");
        ConfigureCriminal(rivalMember, NpcArchetype.GangMember, 0.2f, 0.2f, 0.05f, 0.35f, 0.75f, "pawnshop-industrial");

        AddVehicle(city, "motorcycle-dealer-east", "Moto de livraison", VehicleKind.Motorcycle, dealerEast.Id, dealerEast.HomeBuildingId);
        AddVehicle(city, "motorcycle-dealer-west", "Moto noire", VehicleKind.Motorcycle, dealerWest.Id, dealerWest.HomeBuildingId);
        AddVehicle(city, "sedan-gang-leader", "Berline sombre", VehicleKind.Sedan, gangLeader.Id, gangLeader.HomeBuildingId);
        AddVehicle(city, "motorcycle-gang-member", "Moto grise", VehicleKind.Motorcycle, gangMember.Id, gangMember.HomeBuildingId);

        var eastGroup = new CriminalGroup("gang-east", "Les Transitaires", 0.78f);
        eastGroup.MemberIds.AddRange(new[] { dealerEast.Id, gangLeader.Id, gangMember.Id });
        eastGroup.OwnedBuildingIds.AddRange(new[] { "nightclub-east", "abandoned-warehouse" });
        city.Add(eastGroup);
        var westGroup = new CriminalGroup("gang-west", "Le Cercle des Quais", 0.72f);
        westGroup.MemberIds.AddRange(new[] { dealerWest.Id, rivalMember.Id });
        westGroup.OwnedBuildingIds.Add("pawnshop-industrial");
        city.Add(westGroup);
        city.Buildings["nightclub-east"].ControllingGroupId = eastGroup.Id;
        city.Buildings["abandoned-warehouse"].ControllingGroupId = eastGroup.Id;
        city.Buildings["pawnshop-industrial"].ControllingGroupId = westGroup.Id;

        var eastPoint = new CrimePoint("crimepoint-east-nightclub", "nightclub-east", CrimePointKind.DrugMarket, eastGroup.Id);
        eastPoint.SellerIds.Add(dealerEast.Id);
        city.Add(eastPoint);
        var westPoint = new CrimePoint("crimepoint-west-market", "market-south", CrimePointKind.DrugMarket, westGroup.Id);
        westPoint.SellerIds.Add(dealerWest.Id);
        city.Add(westPoint);
        var pickpocketPoint = new CrimePoint("crimepoint-parking", "parking-centre", CrimePointKind.PickpocketZone, westGroup.Id);
        pickpocketPoint.SellerIds.AddRange(new[] { pickpocketEast.Id, pickpocketWest.Id });
        city.Add(pickpocketPoint);
    }

    private static void ConfigureCriminal(Resident resident, NpcArchetype archetype, float speeding, float signalViolation, float accident, float crime, float aggression, string activityLocation)
    {
        resident.Archetype = archetype;
        resident.Deviance.SpeedingProbability = speeding;
        resident.Deviance.SignalViolationProbability = signalViolation;
        resident.Deviance.AccidentProbability = accident;
        resident.Deviance.CrimeActivityProbability = crime;
        resident.Deviance.AggressionProbability = aggression;
        resident.Deviance.Clamp();
        resident.Schedule.Add(new ScheduleEntry(WeekdayMask.EveryDay, 20 * 60, 23 * 60, ActivityKind.FreeTime, activityLocation));
        resident.RoutineLocationIds.Add(activityLocation);
    }

    private static void BuildSchedule(Resident resident)
    {
        const WeekdayMask weekdays = WeekdayMask.Weekdays;
        const WeekdayMask weekend = WeekdayMask.Weekend;
        resident.Schedule.Add(new ScheduleEntry(WeekdayMask.EveryDay, 0, 6 * 60 + 30, ActivityKind.Sleep, resident.HomeBuildingId));
        resident.Schedule.Add(new ScheduleEntry(WeekdayMask.EveryDay, 6 * 60 + 30, 7 * 60, ActivityKind.WakeUp, resident.HomeBuildingId));
        resident.Schedule.Add(new ScheduleEntry(WeekdayMask.EveryDay, 7 * 60, 7 * 60 + 30, ActivityKind.Breakfast, resident.HomeBuildingId));
        resident.Schedule.Add(new ScheduleEntry(WeekdayMask.EveryDay, 19 * 60, 20 * 60, ActivityKind.Dinner, resident.HomeBuildingId));
        resident.Schedule.Add(new ScheduleEntry(WeekdayMask.EveryDay, 22 * 60, 24 * 60, ActivityKind.Sleep, resident.HomeBuildingId));
        resident.Schedule.Add(new ScheduleEntry(weekend, 9 * 60, 10 * 60, ActivityKind.GroceryShopping, "supermarket-commercial", resident.HomeBuildingId));
        resident.Schedule.Add(new ScheduleEntry(weekend, 14 * 60, 17 * 60, ActivityKind.Recreation, "central-park", resident.HomeBuildingId));

        switch (resident.Occupation)
        {
            case OccupationKind.Student:
                AddWorkday(resident, weekdays, 8 * 60, 16 * 60, ActivityKind.Study, "school");
                break;
            case OccupationKind.Retired:
                resident.Schedule.Add(new ScheduleEntry(weekdays, 10 * 60, 12 * 60, ActivityKind.Recreation, "central-park"));
                resident.Schedule.Add(new ScheduleEntry(weekdays, 15 * 60, 16 * 60, ActivityKind.GroceryShopping, "supermarket-commercial"));
                break;
            case OccupationKind.Unemployed:
                resident.Schedule.Add(new ScheduleEntry(weekdays, 10 * 60, 11 * 60, ActivityKind.Errand, "city-hall"));
                resident.Schedule.Add(new ScheduleEntry(weekdays, 14 * 60, 17 * 60, ActivityKind.FreeTime, "central-park"));
                break;
            case OccupationKind.PoliceOfficer:
            case OccupationKind.Firefighter:
                AddWorkday(resident, weekdays, 7 * 60, 19 * 60, ActivityKind.OnCall, resident.WorkplaceBuildingId!);
                resident.Schedule.Add(new ScheduleEntry(weekend, 7 * 60, 19 * 60, ActivityKind.OnCall, resident.WorkplaceBuildingId!));
                break;
            default:
                if (resident.WorkplaceBuildingId is not null)
                    AddWorkday(resident, weekdays, 8 * 60, 17 * 60, ActivityKind.Work, resident.WorkplaceBuildingId);
                break;
        }
        resident.Schedule.Add(new ScheduleEntry(weekdays, 12 * 60, 13 * 60, ActivityKind.Lunch, resident.WorkplaceBuildingId ?? "restaurant-centre", "restaurant-centre"));
        resident.Schedule.Add(new ScheduleEntry(weekdays, 17 * 60 + 30, 18 * 60 + 30, ActivityKind.GroceryShopping, "supermarket-commercial", resident.HomeBuildingId));
    }

    private static void AddWorkday(Resident resident, WeekdayMask days, int start, int end, ActivityKind activity, string location)
    {
        resident.Schedule.Add(new ScheduleEntry(days, start - 30, start, ActivityKind.Commute, location, resident.HomeBuildingId));
        resident.Schedule.Add(new ScheduleEntry(days, start, end, activity, location));
        resident.Schedule.Add(new ScheduleEntry(days, end, end + 30, ActivityKind.Commute, resident.HomeBuildingId, location));
    }

    private static void AddVehicle(CityWorld city, string id, string model, VehicleKind kind, string ownerId, string homeId)
    {
        var vehicle = new Vehicle(id, model, kind, ownerId, homeId) { CurrentLocationId = homeId };
        city.Add(vehicle);
        city.Residents[ownerId].VehicleId = id;
        city.Buildings[homeId].VehicleIds.Add(id);
    }

    private static void AddRelation(CityWorld city, string id, string source, string target, RelationshipKind kind, int strength)
    {
        city.Add(new Relationship(id, source, target, kind, strength));
        city.Residents[source].RelationshipIds.Add(id);
        city.Residents[target].RelationshipIds.Add(id);
    }

    private static void AddObject(CityWorld city, string id, string name, string type, string locationId, decimal value)
    {
        city.Add(new CityObject(id, name, type, locationId, value, true));
        city.Buildings[locationId].ObjectIds.Add(id);
    }

    private static void AddDevice(CityWorld city, string id, string name, SecurityDeviceKind kind, string buildingId, SecurityLevel level)
    {
        city.Add(new SecurityDevice(id, name, kind, buildingId, level));
        city.Buildings[buildingId].SecurityDeviceIds.Add(id);
    }
}
