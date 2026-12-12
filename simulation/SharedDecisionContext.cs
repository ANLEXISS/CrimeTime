using System.Security.Cryptography;
using System.Text;

namespace CrimeTime.Simulation;

public sealed class SharedDecisionContext
{
    private SharedDecisionContext(
        int minute,
        string locationId,
        string period,
        IReadOnlyList<string> recentEvents,
        IReadOnlyList<string> visibleFacts,
        IReadOnlyList<string> publicInformation,
        IReadOnlyList<NpcActionKind> actionsAlreadyDone,
        IReadOnlyList<NpcActionKind> availableActions,
        int alertLevel)
    {
        Minute = minute;
        LocationId = locationId;
        Period = period;
        RecentEvents = recentEvents;
        VisibleFacts = visibleFacts;
        PublicInformation = publicInformation;
        ActionsAlreadyDone = actionsAlreadyDone;
        AvailableActions = availableActions;
        AlertLevel = alertLevel;
        Signature = ComputeSignature();
    }

    public int Minute { get; }
    public string LocationId { get; }
    public string Period { get; }
    public IReadOnlyList<string> RecentEvents { get; }
    public IReadOnlyList<string> VisibleFacts { get; }
    public IReadOnlyList<string> PublicInformation { get; }
    public IReadOnlyList<NpcActionKind> ActionsAlreadyDone { get; }
    public IReadOnlyList<NpcActionKind> AvailableActions { get; }
    public int AlertLevel { get; }
    public string Signature { get; }

    public static SharedDecisionContext Build(WorldClock clock, NpcSection section, IEnumerable<string> visibleFacts, IEnumerable<NpcActionKind> availableActions)
    {
        return new SharedDecisionContext(
            clock.TotalMinutes,
            section.LocationId,
            section.Period,
            section.RecentEvents.Select(e => $"{e.Type}:{e.Description}").OrderBy(x => x).ToArray(),
            visibleFacts.OrderBy(x => x).ToArray(),
            section.PublicInformation.OrderBy(x => x).ToArray(),
            section.ActionsTriggered.OrderBy(x => x).ToArray(),
            availableActions.OrderBy(x => x).ToArray(),
            section.AlertLevel);
    }

    private string ComputeSignature()
    {
        string canonical = string.Join('|', Minute, LocationId, Period, AlertLevel,
            string.Join(',', RecentEvents), string.Join(',', VisibleFacts), string.Join(',', PublicInformation),
            string.Join(',', ActionsAlreadyDone), string.Join(',', AvailableActions));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))[..16];
    }
}
