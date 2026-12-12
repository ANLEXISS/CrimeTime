namespace CrimeTime.Simulation;

public enum IncidentState
{
    Reported,
    Dispatched,
    Arrived,
    Closed
}

public sealed class SecurityIncident
{
    public SecurityIncident(string id, string sourceOperationId, string buildingId, int reportedMinute, int responseDelayMinutes, string? parentEventId = null, string? causalChainId = null)
    {
        Id = id;
        SourceOperationId = sourceOperationId;
        BuildingId = buildingId;
        ReportedMinute = reportedMinute;
        ResponseDueMinute = reportedMinute + responseDelayMinutes;
        ParentEventId = parentEventId;
        CausalChainId = causalChainId;
    }

    public string Id { get; }
    public string SourceOperationId { get; }
    public string BuildingId { get; }
    public int ReportedMinute { get; }
    public int ResponseDueMinute { get; }
    public int? ArrivalMinute { get; private set; }
    public IncidentState State { get; private set; } = IncidentState.Reported;
    public string? ParentEventId { get; }
    public string? CausalChainId { get; }

    public void Dispatch() => State = IncidentState.Dispatched;
    public void Arrive(int minute)
    {
        State = IncidentState.Arrived;
        ArrivalMinute = minute;
    }
    public void Close() => State = IncidentState.Closed;

    public static SecurityIncident Restore(string id, string sourceOperationId, string buildingId, int reportedMinute, int responseDueMinute, int? arrivalMinute, IncidentState state, string? parentEventId = null, string? causalChainId = null)
    {
        var incident = new SecurityIncident(id, sourceOperationId, buildingId, reportedMinute, Math.Max(0, responseDueMinute - reportedMinute), parentEventId, causalChainId);
        if (state >= IncidentState.Dispatched) incident.Dispatch();
        if (state >= IncidentState.Arrived) incident.Arrive(arrivalMinute ?? responseDueMinute + 5);
        if (state == IncidentState.Closed) incident.Close();
        return incident;
    }
}

public sealed class PublicSafetySystem
{
    private int _nextIncident;
    public List<SecurityIncident> Incidents { get; } = new();

    public SecurityIncident? ReportAlarm(OperationRun operation, int minuteOfDay)
    {
        if (!operation.AlarmRaised) return null;
        var incident = CreateIncident(operation.Plan.Id, operation.Plan.TargetBuildingId, minuteOfDay, 5);
        Incidents.Add(incident);
        return incident;
    }

    public SecurityIncident ReportWelfareConcern(string sourceId, string buildingId, int minuteOfDay, string reason, string? parentEventId = null, string? causalChainId = null)
    {
        var incident = CreateIncident(sourceId, buildingId, minuteOfDay, 10, parentEventId, causalChainId);
        Incidents.Add(incident);
        return incident;
    }

    public void Advance(int minuteOfDay)
    {
        foreach (var incident in Incidents)
        {
            if (incident.State == IncidentState.Reported && minuteOfDay >= incident.ResponseDueMinute)
                incident.Dispatch();
            if (incident.State == IncidentState.Dispatched && minuteOfDay >= incident.ResponseDueMinute + 5)
                incident.Arrive(minuteOfDay);
        }
    }

    public void Close(string incidentId)
    {
        var incident = Incidents.FirstOrDefault(item => item.Id == incidentId);
        if (incident is not null && incident.State == IncidentState.Arrived) incident.Close();
    }

    public void Restore(IEnumerable<SecurityIncident> incidents)
    {
        Incidents.Clear();
        Incidents.AddRange(incidents);
        _nextIncident = Incidents
            .Select(incident => int.TryParse(incident.Id.Split('-').LastOrDefault(), out int number) ? number : 0)
            .DefaultIfEmpty()
            .Max();
    }

    private SecurityIncident CreateIncident(string sourceId, string buildingId, int minuteOfDay, int responseDelay, string? parentEventId = null, string? causalChainId = null)
        => new($"incident-{++_nextIncident}", sourceId, buildingId, minuteOfDay, responseDelay, parentEventId, causalChainId);
}
