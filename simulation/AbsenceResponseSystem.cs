namespace CrimeTime.Simulation;

public enum AbsenceResponseStage
{
    Detected,
    ColleagueCalledPhone,
    HouseholdContacted,
    ManagementNotified,
    PoliceRequested,
    Resolved,
    Closed
}

public sealed class AbsenceCase
{
    public AbsenceCase(string id, string residentId, string workplaceId, int detectedMinute)
    {
        Id = id;
        ResidentId = residentId;
        WorkplaceId = workplaceId;
        DetectedMinute = detectedMinute;
    }

    public string Id { get; }
    public string ResidentId { get; }
    public string WorkplaceId { get; }
    public int DetectedMinute { get; }
    public AbsenceResponseStage Stage { get; set; } = AbsenceResponseStage.Detected;
    public string? LastCallerId { get; set; }
    public SecurityIncident? PoliceIncident { get; set; }
}

public sealed class AbsenceResponseSystem
{
    private readonly Dictionary<string, AbsenceCase> _cases = new(StringComparer.Ordinal);
    private int _nextCase;

    public IReadOnlyDictionary<string, AbsenceCase> Cases => _cases;
    public List<WorldEvent> Events { get; } = new();

    public void Update(CityWorld city, WorldClock clock, PublicSafetySystem safety)
    {
        foreach (var resident in city.Residents.Values)
        {
            if (resident.WorkplaceBuildingId is null || resident.HasReportedAbsence || resident.AwayFromCity || resident.PresenceState == ResidentPresenceState.Traveling) continue;
            var schedule = resident.Schedule.Find(clock.Weekday, clock.MinuteOfDay);
            bool expectedAtWork = schedule is not null && schedule.Activity is ActivityKind.Work or ActivityKind.OnCall;
            if (!expectedAtWork) continue;
            if (resident.CurrentLocationId == resident.WorkplaceBuildingId)
            {
                if (_cases.TryGetValue(resident.Id, out var returnedCase)
                    && returnedCase.Stage is not AbsenceResponseStage.Resolved and not AbsenceResponseStage.Closed)
                {
                    returnedCase.Stage = AbsenceResponseStage.Resolved;
                    Record(clock, "absence_resolved", resident.Id, $"{resident.Name} est finalement présent sur son lieu de travail.", LatestEventFor(resident.Id)?.EventId);
                }
                continue;
            }

            if (!_cases.TryGetValue(resident.Id, out var absenceCase))
            {
                absenceCase = new AbsenceCase($"absence-{++_nextCase}", resident.Id, resident.WorkplaceBuildingId, clock.TotalMinutes);
                _cases.Add(resident.Id, absenceCase);
                Record(clock, "absence_detected", resident.Id, $"{resident.Name} est attendu à {resident.WorkplaceBuildingId}.");
            }
            else if (resident.CurrentLocationId == resident.WorkplaceBuildingId
                && absenceCase.Stage is not AbsenceResponseStage.Resolved and not AbsenceResponseStage.Closed)
            {
                absenceCase.Stage = AbsenceResponseStage.Resolved;
                Record(clock, "absence_resolved", resident.Id, $"{resident.Name} est finalement présent sur son lieu de travail.", LatestEventFor(resident.Id)?.EventId);
            }
        }
    }

    private WorldEvent Record(WorldClock clock, string type, string targetId, string description, string? parentEventId = null)
    {
        WorldEvent worldEvent = new(Events.Count + 1, clock.Day, clock.MinuteOfDay, type, "absence-system", targetId, description, false)
        {
            EventId = $"absence-event-{Events.Count + 1}",
            ParentEventId = parentEventId,
            CausalChainId = $"absence-{targetId}"
        };
        Events.Add(worldEvent);
        return worldEvent;
    }

    private WorldEvent? LatestEventFor(string targetId)
        => Events.LastOrDefault(worldEvent => worldEvent.TargetNpcId == targetId);

    public void Restore(IEnumerable<AbsenceCase> cases, IEnumerable<WorldEvent> events)
    {
        _cases.Clear();
        foreach (AbsenceCase absenceCase in cases) _cases[absenceCase.ResidentId] = absenceCase;
        Events.Clear();
        Events.AddRange(events);
        _nextCase = _cases.Values
            .Select(absenceCase => int.TryParse(absenceCase.Id.Split('-').LastOrDefault(), out int number) ? number : 0)
            .DefaultIfEmpty()
            .Max();
    }
}
