namespace CrimeTime.Simulation;

public sealed class NpcTurnController
{
    private readonly WorldClock _clock;
    private readonly TimeScheduler _scheduler;
    private readonly MlpDecisionCache _cache;
    private readonly IndividualDecisionVariation _variation;
    private readonly ActionConflictResolver _conflicts;
    private readonly Dictionary<string, NpcSection> _sections;
    private long _sequence;
    private int _mlpCalls;

    public NpcTurnController(WorldClock clock, TimeScheduler scheduler, MlpDecisionCache cache, IndividualDecisionVariation variation, ActionConflictResolver conflicts, Dictionary<string, NpcSection> sections)
    {
        _clock = clock; _scheduler = scheduler; _cache = cache; _variation = variation; _conflicts = conflicts; _sections = sections;
    }

    public int MlpCalls => _mlpCalls;
    public List<string> Journal { get; } = new();
    public event Action<NpcProfile, ConflictResult, WorldEvent>? ActionExecuted;

    public void RunDue(IEnumerable<NpcProfile> dueProfiles)
    {
        NpcProfile[] profiles = dueProfiles.ToArray();
        Dictionary<string, SharedDecisionContext> contexts = profiles
            .GroupBy(profile => profile.SectionId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => SharedDecisionContext.Build(_clock, _sections[group.Key], new[] { "bureau ouvert", "absence observable" }, new[] { NpcActionKind.Wait, NpcActionKind.CallPerson, NpcActionKind.Investigate, NpcActionKind.ReportAbsence }), StringComparer.Ordinal);
        foreach (NpcProfile npc in profiles) RunTurn(npc, contexts[npc.SectionId]);
    }

    public void InvalidateFor(WorldEvent worldEvent)
    {
        _cache.Invalidate(result => result.Action.TargetNpcId == worldEvent.TargetNpcId || worldEvent.Type.Contains("absence", StringComparison.OrdinalIgnoreCase));
        foreach (NpcSection section in _sections.Values) section.AddEvent(worldEvent);
    }

    private void RunTurn(NpcProfile npc, SharedDecisionContext context)
    {
        NpcSection section = _sections[npc.SectionId];
        DecisionResult? cached = _cache.TryGet(context, _clock.TotalMinutes);
        DecisionResult decision = cached ?? CreateMlpDecision(context, npc, section);
        (ProposedAction varied, int delay) = _variation.Apply(npc, decision, _clock.TotalMinutes);
        ConflictResult conflict = _conflicts.Resolve(npc, varied);
        Journal.Add($"{_clock.FormatTime()} {npc.Name}: contexte {context.Signature}, {(cached is null ? "MLP" : "cache")}, action={conflict.Action.Kind}, résultat={conflict.Resolution}");
        if (conflict.Resolution is ActionResolution.Accepted or ActionResolution.Transformed)
        {
            WorldEvent worldEvent = new(++_sequence, _clock.Day, _clock.MinuteOfDay, "npc_action", npc.Id, conflict.Action.TargetNpcId, $"{conflict.Action.Kind}:{conflict.Action.Reason}");
            section.RegisterAction(conflict.Action.Kind);
            ActionExecuted?.Invoke(npc, conflict, worldEvent);
            InvalidateFor(worldEvent);
        }
        _scheduler.Schedule(npc.Id, _clock.TotalMinutes + delay);
    }

    private DecisionResult CreateMlpDecision(SharedDecisionContext context, NpcProfile npc, NpcSection section)
    {
        _mlpCalls++;
        bool absenceKnown = section.RecentEvents.Any(e => e.Type == "absence" && e.TargetNpcId is not null);
        ProposedAction action = absenceKnown
            ? new ProposedAction(NpcActionKind.ReportAbsence, TargetNpcId: "employee-absent", Reason: "Absence visible dans la section")
            : new ProposedAction(NpcActionKind.Wait, Reason: "Aucun signal nécessitant une action");
        IReadOnlyDictionary<NpcActionKind, double> scores = new Dictionary<NpcActionKind, double> { [NpcActionKind.Wait] = absenceKnown ? 0.2 : 0.9, [NpcActionKind.ReportAbsence] = absenceKnown ? 0.8 : 0.1 };
        DecisionResult result = new(action, scores, 0.8, "Orientation calculée à partir du contexte partagé", _clock.TotalMinutes, _clock.TotalMinutes + 20, context.Signature);
        _cache.Store(result);
        return result;
    }
}
