namespace CrimeTime.Simulation;

public sealed class PlayerCapabilities
{
    public HashSet<AccessMethod> AccessMethods { get; } = new();
    public HashSet<string> KnownCredentialIds { get; } = new();
    public HashSet<string> BypassedDeviceIds { get; } = new();
    public bool LeavesTrace { get; set; } = true;
}

public sealed record AccessEvaluation(
    bool Allowed,
    bool AlarmRaised,
    bool EvidenceCreated,
    string Explanation);

public static class GameplayRules
{
    public static AccessEvaluation EvaluateAccess(
        CityWorld city,
        string buildingId,
        AccessMethod method,
        int minuteOfDay,
        PlayerCapabilities capabilities)
    {
        if (!city.Buildings.TryGetValue(buildingId, out var building))
            return new(false, false, false, "Bâtiment inconnu.");
        if (!capabilities.AccessMethods.Contains(method))
            return new(false, false, false, "Le joueur ne possède pas cette méthode d'accès.");

        return method switch
        {
            AccessMethod.PublicAccess => PublicAccess(building, minuteOfDay),
            AccessMethod.EmployeeCredential => capabilities.KnownCredentialIds.Contains(building.Id)
                ? new(true, false, false, "Accès avec un identifiant professionnel.")
                : new(false, false, false, "L'identifiant connu ne correspond pas à ce bâtiment."),
            AccessMethod.SocialEngineering => SocialEngineering(city, building),
            AccessMethod.Disguise => new(true, false, true, "Le déguisement permet l'accès mais crée un risque d'identification."),
            AccessMethod.Lockpicking => TechnicalEntry(city, building, "Serrure contournée."),
            AccessMethod.ServiceEntry => TechnicalEntry(city, building, "Entrée de service utilisée."),
            AccessMethod.Force => new(true, true, true, "Entrée forcée : alarme et traces probables."),
            AccessMethod.SurveillanceBlindSpot => BlindSpot(city, building, capabilities),
            _ => new(false, false, false, "Méthode d'accès inconnue.")
        };
    }

    private static AccessEvaluation PublicAccess(CityBuilding building, int minuteOfDay)
        => building.OpenToPublic && (building.OpeningMinute <= building.ClosingMinute
            ? minuteOfDay >= building.OpeningMinute && minuteOfDay < building.ClosingMinute
            : minuteOfDay >= building.OpeningMinute || minuteOfDay < building.ClosingMinute)
            ? new(true, false, false, "Accès public pendant les horaires d'ouverture.")
            : new(false, false, false, "Le bâtiment est fermé au public.");

    private static AccessEvaluation SocialEngineering(CityWorld city, CityBuilding building)
    {
        bool employeePresent = city.Residents.Values.Any(resident =>
            resident.WorkplaceBuildingId == building.Id &&
            resident.Schedule.Entries.Any(entry => entry.Activity is ActivityKind.Work or ActivityKind.OnCall));
        return employeePresent
            ? new(true, false, true, "Un employé présent peut être convaincu ou imité.")
            : new(false, false, false, "Aucun employé pertinent n'est disponible pour cette approche.");
    }

    private static AccessEvaluation TechnicalEntry(CityWorld city, CityBuilding building, string explanation)
    {
        bool hasLock = city.SecurityDevices.Values.Any(device => device.BuildingId == building.Id && device.Kind == SecurityDeviceKind.Lock);
        return hasLock
            ? new(true, false, true, explanation)
            : new(false, false, false, "Aucune serrure exploitable n'est définie pour cette entrée.");
    }

    private static AccessEvaluation BlindSpot(CityWorld city, CityBuilding building, PlayerCapabilities capabilities)
    {
        var cameras = city.SecurityDevices.Values.Where(device => device.BuildingId == building.Id && device.Kind == SecurityDeviceKind.Camera).ToArray();
        bool bypassed = cameras.Length > 0 && cameras.All(camera => capabilities.BypassedDeviceIds.Contains(camera.Id));
        return bypassed
            ? new(true, false, false, "Toutes les caméras connues sont neutralisées ou contournées.")
            : new(false, false, false, "Une caméra active couvre encore l'approche.");
    }
}
