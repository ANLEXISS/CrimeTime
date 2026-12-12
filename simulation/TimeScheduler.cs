namespace CrimeTime.Simulation;

public sealed class TimeScheduler
{
    private readonly Dictionary<string, NpcProfile> _profiles = new(StringComparer.Ordinal);
    private readonly HashSet<string> _importantPeriods = new(StringComparer.Ordinal) { "Matin", "Soir" };
    public void Register(NpcProfile profile) => _profiles[profile.Id] = profile;
    public void AttachTo(WorldClock clock) => clock.PeriodChanged += period =>
    {
        if (_importantPeriods.Contains(period))
        {
            foreach (string npcId in _profiles.Keys.ToArray()) Schedule(npcId, clock.TotalMinutes);
        }
    };
    public void AddImportantPeriod(string period) => _importantPeriods.Add(period);
    public IEnumerable<NpcProfile> Due(int now) => _profiles.Values.Where(p => p.NextDecisionMinute <= now).OrderByDescending(p => p.PersonalPriority).ThenBy(p => p.Id);
    public void Schedule(string npcId, int nextMinute)
    {
        NpcProfile profile = _profiles[npcId];
        _profiles[npcId] = profile with { NextDecisionMinute = nextMinute };
    }
    public void Notify(string npcId, int now, int priorityBoost)
    {
        NpcProfile profile = _profiles[npcId];
        _profiles[npcId] = profile with { NextDecisionMinute = now, PersonalPriority = profile.PersonalPriority + priorityBoost };
    }
}
