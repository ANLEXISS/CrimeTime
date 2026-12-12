using CrimeTime.Simulation;

IReadOnlyList<SimulationTestResult> testResults = SimulationTestSuite.RunAll();
Console.WriteLine("--- Tests de simulation ---");
foreach (SimulationTestResult result in testResults)
    Console.WriteLine($"{(result.Passed ? "PASS" : "FAIL")} — {result.Name}: {result.Detail}");
Console.WriteLine($"Tests: {testResults.Count(result => result.Passed)}/{testResults.Count} réussis");
if (testResults.Any(result => !result.Passed)) Environment.ExitCode = 1;
Console.WriteLine();

CityWorld city = SeedCity.Create();
IReadOnlyList<string> cityErrors = city.Validate();
Console.WriteLine("--- CrimeTime petite ville ---");
Console.WriteLine($"Bâtiments: {city.Buildings.Count}, habitants: {city.Residents.Count}, foyers: {city.Households.Count}");
Console.WriteLine($"Organisations: {city.Organizations.Count}, véhicules: {city.Vehicles.Count}, objets gameplay: {city.Objects.Count}");
Console.WriteLine($"Relations: {city.Relationships.Count}, validation: {(cityErrors.Count == 0 ? "OK" : $"{cityErrors.Count} erreur(s)")}");
Resident alice = city.Residents["res-alice"];
ScheduleEntry? aliceAtWork = alice.Schedule.Find(WeekdayMask.Monday, 9 * 60);
Console.WriteLine($"09:00 — {alice.Name}: {aliceAtWork?.Activity} à {aliceAtWork?.LocationId}");
Console.WriteLine();

WorldClock clock = new();
clock.Advance(8 * 60);
TimeScheduler scheduler = new();
MlpDecisionCache cache = new();
Dictionary<string, NpcSection> sections = new()
{
    ["office"] = new NpcSection("office", "bureau", "Matin", "employés", new[] { "maintenir le service" })
};
NpcProfile[] employees =
{
    new("alice", "Alice", "office", "prudente", 10, 2, 5, 11, clock.TotalMinutes),
    new("bruno", "Bruno", "office", "pressé", 5, 1, 5, 22, clock.TotalMinutes),
    new("claire", "Claire", "office", "curieuse", 20, 6, 5, 33, clock.TotalMinutes),
    new("david", "David", "office", "distrait", 0, 0, 2, 44, clock.TotalMinutes)
};
foreach (NpcProfile employee in employees) scheduler.Register(employee);
scheduler.AttachTo(clock);
NpcTurnController controller = new(clock, scheduler, cache, new IndividualDecisionVariation(), new ActionConflictResolver(), sections);

Console.WriteLine("--- CrimeTime simulation temporelle ---");
Console.WriteLine($"{clock.FormatTime()} : début de journée, les employés doivent réfléchir");
WorldEvent absence = new(1, clock.Day, clock.MinuteOfDay, "absence", "system", "employee-absent", "Employé absent sans congé");
controller.InvalidateFor(absence);
controller.RunDue(scheduler.Due(clock.TotalMinutes));

foreach (int step in new[] { 5, 5, 5, 5 })
{
    clock.Advance(step);
    controller.RunDue(scheduler.Due(clock.TotalMinutes));
}

Console.WriteLine("--- journal ---");
foreach (string line in controller.Journal) Console.WriteLine(line);
Console.WriteLine($"Tours observés: {controller.Journal.Count}");
Console.WriteLine($"Appels MLP: {controller.MlpCalls}, cache hits: {cache.Hits}, cache misses: {cache.Misses}");
Console.WriteLine("Nouvelle information : l'absence est confirmée par le manager");
WorldEvent confirmation = new(2, clock.Day, clock.MinuteOfDay, "absence_confirmed", "manager", "employee-absent", "Absence confirmée publiquement");
controller.InvalidateFor(confirmation);
foreach (NpcProfile employee in employees) scheduler.Notify(employee.Id, clock.TotalMinutes, 1);
controller.RunDue(scheduler.Due(clock.TotalMinutes));
Console.WriteLine($"Cache après invalidation : hits={cache.Hits}, misses={cache.Misses}, MLP={controller.MlpCalls}");
