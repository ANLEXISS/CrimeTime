namespace CrimeTime.Simulation;

public sealed record WorldRunSnapshot(
    int TotalMinute,
    string ClockLabel,
    int ResidentsInCity,
    int ResidentsAway,
    int ResidentsTraveling,
    int OccupiedLocations,
    int FlowEvents,
    int RoutineEvents,
    int Purchases,
    int CognitiveActions,
    int ReactionEvaluations,
    int NpcReactions,
    int AppliedConsequences,
    int AbsenceCases,
    int SecurityIncidents,
    int InstitutionRequests,
    int InstitutionResolved,
    int InstitutionDispatches,
    int InstitutionPatrols,
    int BusyInstitutionUnits,
    int InformationTransactions,
    int DevianceActions,
    int TrafficViolations,
    int TrafficAccidents,
    int CriminalActions,
    int TerritoryConflicts,
    int WagePayments,
    int RentPayments,
    int FoodPurchases,
    int DrugSales,
    int FoodShortages,
    int AdaptedResidents,
    int MissedActivities,
    int DelayedDepartures,
    int Disruptions,
    int ActiveNpcMemories,
    int ArchivedNpcMemories,
    long MlpTrainingUpdates,
    long MlpArchivedExperiences,
    int HotMemorySegments,
    int ColdMemorySegments,
    int PinnedMemorySegments,
    int LoadedMemorySegmentEvents,
    long LinkedSegmentLoads,
    IReadOnlyList<string> BusiestLocations)
{
    public string Format()
    {
        string places = BusiestLocations.Count == 0 ? "aucun lieu" : string.Join(", ", BusiestLocations);
        return $"{ClockLabel} | ville={ResidentsInCity} | extérieur={ResidentsAway} | en déplacement={ResidentsTraveling} | lieux occupés={OccupiedLocations} | flux={FlowEvents} | routines={RoutineEvents} | achats={Purchases} | cognition={CognitiveActions} | évaluations-réaction={ReactionEvaluations} | réactions={NpcReactions} | conséquences={AppliedConsequences} | absences={AbsenceCases} | incidents={SecurityIncidents} | demandes-institutionnelles={InstitutionRequests} | résolues={InstitutionResolved} | dispatch={InstitutionDispatches} | patrouilles={InstitutionPatrols} | unités-occupées={BusyInstitutionUnits} | infos={InformationTransactions} | déviance={DevianceActions} | infractions={TrafficViolations} | accidents={TrafficAccidents} | criminalité={CriminalActions} | conflits={TerritoryConflicts} | salaires={WagePayments} | loyers={RentPayments} | courses-éco={FoodPurchases} | ventes-drogue={DrugSales} | pénuries={FoodShortages} | adaptations={AdaptedResidents} | manquées={MissedActivities} | retards={DelayedDepartures} | perturbations={Disruptions} | memoires-actives={ActiveNpcMemories} | memoires-archivees={ArchivedNpcMemories} | apprentissage={MlpTrainingUpdates} | experiences-archivees={MlpArchivedExperiences} | segments-chauds={HotMemorySegments} | segments-froids={ColdMemorySegments} | segments-epingles={PinnedMemorySegments} | evenements-charges={LoadedMemorySegmentEvents} | chargements-lies={LinkedSegmentLoads} | fréquentés={places}";
    }
}

/// <summary>
/// Advances the world without player commands. It is intentionally headless:
/// reports are derived from the same world state that the future visual layer
/// will consume.
/// </summary>
public sealed class WorldAutonomousRunner
{
    public WorldAutonomousRunner(int seed = 1337)
    {
        Runtime = new CitySimulationRuntime(seed, true);
    }

    public CitySimulationRuntime Runtime { get; }

    public IReadOnlyList<WorldRunSnapshot> Run(int minutes, int reportEveryMinutes = 60)
    {
        if (minutes < 0) throw new ArgumentOutOfRangeException(nameof(minutes));
        if (reportEveryMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(reportEveryMinutes));

        List<WorldRunSnapshot> reports = new();
        if (minutes == 0)
        {
            reports.Add(Capture());
            return reports;
        }

        for (int minute = 1; minute <= minutes; minute++)
        {
            Runtime.Tick();
            EnsureValidState();
            if (minute % reportEveryMinutes == 0 || minute == minutes)
                reports.Add(Capture());
        }
        return reports;
    }

    public IEnumerable<string> RunFormatted(int minutes, int reportEveryMinutes = 60)
        => Run(minutes, reportEveryMinutes).Select(snapshot => snapshot.Format());

    public WorldRunSnapshot Capture()
    {
        int residentsAway = Runtime.City.Residents.Values.Count(resident => resident.AwayFromCity);
        int residentsTraveling = Runtime.City.Residents.Values.Count(resident => resident.PresenceState == ResidentPresenceState.Traveling);
        IReadOnlyDictionary<string, int> occupancy = Runtime.Flows.OccupancyCounts(Runtime.City);
        string[] busiestLocations = occupancy
            .OrderByDescending(item => item.Value)
            .ThenBy(item => item.Key, StringComparer.Ordinal)
            .Take(5)
            .Select(item => $"{item.Key}({item.Value})")
            .ToArray();
        int missedActivities = Runtime.City.Residents.Values.Sum(resident => resident.Adaptation.MissedActivities);
        int delayedDepartures = Runtime.City.Residents.Values.Sum(resident => resident.Adaptation.DelayedDepartures);
        int disruptions = Runtime.City.Residents.Values.Sum(resident => resident.Adaptation.Disruptions);
        int devianceActions = Runtime.Deviance.Events.Count;
        int trafficViolations = Runtime.Deviance.Events.Count(worldEvent => worldEvent.Type is "traffic_speeding" or "traffic_signal_violation");
        int trafficAccidents = Runtime.Deviance.Events.Count(worldEvent => worldEvent.Type == "traffic_accident");
        int criminalActions = Runtime.Deviance.Events.Count(worldEvent => worldEvent.Type is "pickpocket_attempt" or "gang_patrol")
            + Runtime.Economy.Events.Count(worldEvent => worldEvent.Type == "drug_sale");
        int territoryConflicts = Runtime.Deviance.Events.Count(worldEvent => worldEvent.Type == "territory_attack");
        int wagePayments = Runtime.Economy.Events.Count(worldEvent => worldEvent.Type == "wage_paid");
        int rentPayments = Runtime.Economy.Events.Count(worldEvent => worldEvent.Type == "rent_paid");
        int foodPurchases = Runtime.Economy.FoodPurchases.Count;
        int drugSales = Runtime.Economy.Events.Count(worldEvent => worldEvent.Type == "drug_sale");
        int foodShortages = Runtime.Economy.Events.Count(worldEvent => worldEvent.Type == "food_shortage");
        int institutionRequests = Runtime.Institutions.Requests.Count;
        int institutionResolved = Runtime.Institutions.Requests.Count(request => request.State == InstitutionRequestState.Resolved);
        int institutionDispatches = Runtime.Institutions.Events.Count(worldEvent => worldEvent.Type == "institution_unit_dispatched");
        int institutionPatrols = Runtime.Institutions.Events.Count(worldEvent => worldEvent.Type == "institution_patrol_started");
        int busyInstitutionUnits = Runtime.Institutions.Units.Count(unit => unit.IsBusy || unit.State == InstitutionUnitState.Patrolling);
        return new WorldRunSnapshot(
            Runtime.Clock.TotalMinutes,
            Runtime.Clock.FormatTime(),
            Runtime.City.Residents.Count - residentsAway,
            residentsAway,
            residentsTraveling,
            occupancy.Count,
            Runtime.Flows.Events.Count,
            Runtime.Routines.Events.Count,
            Runtime.Routines.Purchases.Count,
            Runtime.Cognition.Actions.Count,
            Runtime.Reactions.Evaluations,
            Runtime.Reactions.Decisions.Count,
            Runtime.Consequences.Events.Count,
            Runtime.Absence.Cases.Count,
            Runtime.Safety.Incidents.Count,
            institutionRequests,
            institutionResolved,
            institutionDispatches,
            institutionPatrols,
            busyInstitutionUnits,
            Runtime.InformationMarket.Transactions.Count,
            devianceActions,
            trafficViolations,
            trafficAccidents,
            criminalActions,
            territoryConflicts,
            wagePayments,
            rentPayments,
            foodPurchases,
            drugSales,
            foodShortages,
            Runtime.City.Residents.Values.Count(resident => resident.Adaptation.MissedActivities > 0 || resident.Adaptation.DelayedDepartures > 0 || resident.Adaptation.Disruptions > 0),
            missedActivities,
            delayedDepartures,
            disruptions,
            Runtime.Knowledge.ActiveMemoryCount,
            Runtime.Knowledge.ArchivedMemoryCount,
            Runtime.Reactions.Brain.LearningUpdates,
            Runtime.Reactions.Training.ArchivedCount,
            Runtime.MemorySegments.HotSegmentCount,
            Runtime.MemorySegments.ColdSegmentCount,
            Runtime.MemorySegments.PinnedSegmentCount,
            Runtime.MemorySegments.LoadedEventCount,
            Runtime.MemorySegments.LinkedSegmentLoads,
            busiestLocations);
    }

    public IReadOnlyList<string> ValidateState()
    {
        List<string> errors = Runtime.City.Validate().ToList();
        errors.AddRange(Runtime.Institutions.Validate(Runtime.City));
        foreach (Resident resident in Runtime.City.Residents.Values)
        {
            if (resident.PersonalCash < 0m) errors.Add($"{resident.Id}: argent négatif");
            if (resident.Stress is < 0 or > 100) errors.Add($"{resident.Id}: stress hors limites");
            if (resident.Suspicion is < 0 or > 100) errors.Add($"{resident.Id}: suspicion hors limites");
        }
        foreach (SocialRelationState relation in Runtime.City.SocialRelations.Values)
        {
            if (relation.Opinion is < -100 or > 100 || relation.Trust is < -100 or > 100 || relation.Respect is < -100 or > 100 || relation.Fear is < -100 or > 100)
                errors.Add($"{relation.Id}: état social hors limites");
        }
        foreach (CrimePoint point in Runtime.City.CrimePoints.Values)
        {
            if (point.Heat is < 0f or > 1f || point.Stock < 0) errors.Add($"{point.Id}: état criminel hors limites");
        }
        return errors;
    }

    private void EnsureValidState()
    {
        IReadOnlyList<string> errors = ValidateState();
        if (errors.Count > 0) throw new InvalidOperationException($"Invariant(s) du monde violé(s) : {string.Join(" | ", errors.Take(5))}");
    }
}
