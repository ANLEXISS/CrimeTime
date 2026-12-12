namespace CrimeTime.Simulation;

public sealed class NpcSection
{
    private readonly List<WorldEvent> _recentEvents = new();
    private readonly HashSet<string> _publicInformation = new(StringComparer.Ordinal);
    private readonly HashSet<NpcActionKind> _actionsTriggered = new();

    public NpcSection(string id, string locationId, string period, string role, IEnumerable<string> commonGoals)
    {
        Id = id;
        LocationId = locationId;
        Period = period;
        Role = role;
        CommonGoals = commonGoals.ToArray();
    }

    public string Id { get; }
    public string LocationId { get; }
    public string Period { get; private set; }
    public string Role { get; }
    public IReadOnlyList<string> CommonGoals { get; }
    public int AlertLevel { get; private set; }
    public IReadOnlyList<WorldEvent> RecentEvents => _recentEvents;
    public IReadOnlyCollection<string> PublicInformation => _publicInformation;
    public IReadOnlyCollection<NpcActionKind> ActionsTriggered => _actionsTriggered;

    public void SetPeriod(string period) => Period = period;
    public void AddEvent(WorldEvent worldEvent)
    {
        _recentEvents.Add(worldEvent);
        if (_recentEvents.Count > 12) _recentEvents.RemoveAt(0);
        if (worldEvent.PublicInformation) _publicInformation.Add(worldEvent.Description);
        if (worldEvent.Type.Contains("alert", StringComparison.OrdinalIgnoreCase)) AlertLevel = Math.Min(3, AlertLevel + 1);
    }

    public void RegisterAction(NpcActionKind action) => _actionsTriggered.Add(action);
}
