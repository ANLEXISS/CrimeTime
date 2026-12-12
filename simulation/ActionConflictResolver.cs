namespace CrimeTime.Simulation;

public sealed class ActionConflictResolver
{
    private readonly HashSet<string> _occupiedLocations = new(StringComparer.Ordinal);
    private readonly HashSet<string> _calledTargets = new(StringComparer.Ordinal);
    private int _investigations;

    public ConflictResult Resolve(NpcProfile npc, ProposedAction action)
    {
        if (action.Kind is (NpcActionKind.CallPerson or NpcActionKind.ReportAbsence) && action.TargetNpcId is not null && !_calledTargets.Add(action.TargetNpcId))
            return new(ActionResolution.Delayed, action with { Kind = NpcActionKind.Wait, Reason = "La personne est déjà appelée par un collègue" }, "Appel retardé");
        if (action.Kind == NpcActionKind.OccupyLocation && action.TargetLocationId is not null && !_occupiedLocations.Add(action.TargetLocationId))
            return new(ActionResolution.Transformed, action with { Kind = NpcActionKind.Wait, Reason = "Lieu déjà occupé" }, "Occupation transformée en attente");
        if (action.Kind == NpcActionKind.Investigate && _investigations >= 1)
            return new(ActionResolution.Refused, action with { Kind = NpcActionKind.Wait, Reason = "Un autre garde enquête déjà" }, "Enquête refusée");
        if (action.Kind == NpcActionKind.Investigate) _investigations++;
        return new(ActionResolution.Accepted, action, "Action compatible avec les réservations courantes");
    }
}
