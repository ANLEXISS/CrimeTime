namespace CrimeTime.Simulation;

public sealed record NpcProfile(
    string Id,
    string Name,
    string SectionId,
    string Personality,
    int Fatigue,
    int Suspicion,
    int PersonalPriority,
    int Seed,
    int NextDecisionMinute);

public sealed class IndividualDecisionVariation
{
    public (ProposedAction Action, int DelayMinutes) Apply(NpcProfile npc, DecisionResult sharedDecision, int now)
    {
        int offset = StableHash(npc.Seed, npc.Id, now) % 6;
        int delay = Math.Clamp(2 + offset + npc.Fatigue / 30, 2, 15);
        ProposedAction action = sharedDecision.Action;
        if (npc.Suspicion >= 7 && action.Kind == NpcActionKind.Wait)
            action = action with { Kind = NpcActionKind.Investigate, Reason = "La suspicion personnelle domine l'orientation partagée" };
        else if (npc.PersonalPriority <= 2 && action.Kind == NpcActionKind.ReportAbsence)
            action = new ProposedAction(NpcActionKind.Wait, Reason: "Priorité personnelle faible, attente avant signalement");
        return (action, delay);
    }

    private static int StableHash(int seed, string id, int minute)
    {
        unchecked
        {
            uint hash = 2166136261u;
            hash = (hash ^ (uint)seed) * 16777619u;
            hash = (hash ^ (uint)minute) * 16777619u;
            foreach (char character in id)
                hash = (hash ^ character) * 16777619u;
            return (int)(hash % int.MaxValue);
        }
    }
}
