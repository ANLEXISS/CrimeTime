namespace CrimeTime.Simulation;

/// <summary>
/// An intention produced by a decision system. It contains no state change.
/// The proposal is deliberately expressed in generic terms so the same
/// pipeline can later receive player, NPC or institutional intentions.
/// </summary>
public sealed record WorldActionProposal(
    string ActionType,
    string EventType,
    string ActorId,
    string? TargetId,
    string? LocationId,
    IReadOnlyDictionary<string, string> Parameters,
    float Confidence,
    int CreatedAtMinute,
    int ValidUntilMinute,
    string ObservationSignature,
    string Description,
    bool PublicInformation = false,
    string? ParentEventId = null,
    string? CausalChainId = null);

public sealed record WorldActionExecution(
    bool Accepted,
    WorldEvent? Event,
    string Explanation,
    WorldActionProposal Proposal);

/// <summary>
/// Converts an intention into an immutable event after structural validation.
/// It never writes to the city. Consequences are owned by world rules.
/// </summary>
public sealed class WorldActionPipeline
{
    public WorldActionExecution Submit(CityWorld city, WorldClock clock, WorldActionProposal proposal, long sequence)
    {
        if (string.IsNullOrWhiteSpace(proposal.ActionType))
            return Refuse(proposal, "Le type d'action est vide.");
        if (string.IsNullOrWhiteSpace(proposal.EventType))
            return Refuse(proposal, "Le type d'événement est vide.");
        if (!city.Residents.TryGetValue(proposal.ActorId, out Resident? actor))
            return Refuse(proposal, $"Acteur inconnu : {proposal.ActorId}.");
        if (actor.Incapacitated || actor.Handcuffed || actor.AwayFromCity)
            return Refuse(proposal, "L'acteur ne peut pas agir dans son état courant.");
        if (proposal.ValidUntilMinute < proposal.CreatedAtMinute)
            return Refuse(proposal, "La fenêtre de validité de l'action est incohérente.");
        if (clock.TotalMinutes < proposal.CreatedAtMinute || clock.TotalMinutes > proposal.ValidUntilMinute)
            return Refuse(proposal, "La proposition n'est plus valide à l'heure courante.");

        if (proposal.ActionType == "npc.intent")
        {
            if (!proposal.Parameters.TryGetValue("intent", out string? intent)
                || !Enum.TryParse<NpcIntent>(intent, true, out _))
                return Refuse(proposal, "Une intention PNJ valide est requise.");
            if (proposal.TargetId is not null && !city.Residents.ContainsKey(proposal.TargetId))
                return Refuse(proposal, $"Cible PNJ inconnue : {proposal.TargetId}.");
        }

        Dictionary<string, string> parameters = new(proposal.Parameters, StringComparer.Ordinal);
        WorldEvent worldEvent = new(sequence, clock.Day, clock.MinuteOfDay, proposal.EventType,
            proposal.ActorId, proposal.TargetId, proposal.Description, proposal.PublicInformation)
        {
            EventId = $"action-{sequence}",
            LocationId = proposal.LocationId,
            ActionType = proposal.ActionType,
            ActionParameters = parameters,
            ObservationSignature = proposal.ObservationSignature,
            ParentEventId = proposal.ParentEventId,
            CausalChainId = proposal.CausalChainId
        };
        return new(true, worldEvent, "L'intention est enregistrée; les règles du monde détermineront ses effets.", proposal);
    }

    private static WorldActionExecution Refuse(WorldActionProposal proposal, string explanation)
        => new(false, null, explanation, proposal);
}

public sealed record WorldEffect(
    string Type,
    string SourceNpcId,
    string? TargetNpcId,
    string? LocationId,
    string Description,
    IReadOnlyDictionary<string, string> Parameters);

public sealed record WorldRuleEvaluation(
    bool Accepted,
    string Explanation,
    IReadOnlyList<WorldEffect> Effects);

public sealed record WorldRuleContext(
    CityWorld City,
    AbsenceResponseSystem? Absences,
    PublicSafetySystem Safety,
    PoliceTrackingSystem? Tracking,
    int Now);

internal static class WorldActionCompatibility
{
    public static WorldEvent Normalize(WorldEvent worldEvent)
    {
        if (worldEvent.ActionType is not null) return worldEvent;
        if (worldEvent.Type.StartsWith("npc_intent_", StringComparison.Ordinal)
            && Enum.TryParse(worldEvent.Type["npc_intent_".Length..], true, out NpcIntent intent))
        {
            return worldEvent with
            {
                ActionType = "npc.intent",
                ActionParameters = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["intent"] = intent.ToString()
                }
            };
        }
        if (worldEvent.Type == "social_help"
            || worldEvent.Type.StartsWith("npc_reaction_", StringComparison.Ordinal))
        {
            string value = worldEvent.Type == "social_help"
                ? nameof(NpcReactionKind.AssistTarget)
                : worldEvent.Type["npc_reaction_".Length..];
            if (Enum.TryParse(value, true, out NpcReactionKind reaction))
            {
                return worldEvent with
                {
                    ActionType = "npc.reaction",
                    ActionParameters = new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        ["reaction"] = reaction.ToString()
                    }
                };
            }
        }
        if (worldEvent.Type.StartsWith("transition_", StringComparison.Ordinal)
            && Enum.TryParse(worldEvent.Type["transition_".Length..], true, out TransitionKind transition))
        {
            return worldEvent with
            {
                ActionType = "transition",
                ActionParameters = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["transition"] = transition.ToString()
                }
            };
        }
        return worldEvent;
    }
}

public interface IWorldActionRule
{
    bool Handles(WorldEvent worldEvent);

    WorldRuleEvaluation Evaluate(WorldRuleContext context, WorldEvent worldEvent);
}

/// <summary>
/// Data-driven world rule for the first NPC action family. The MLP only says
/// what the NPC intends to do; this rule checks the current absence stage and
/// emits an effect descriptor. It does not mutate the absence itself.
/// </summary>
public sealed class NpcAbsenceActionRule : IWorldActionRule
{
    private sealed record Transition(AbsenceResponseStage Required, AbsenceResponseStage Next);

    private static readonly IReadOnlyDictionary<NpcIntent, Transition> Transitions
        = new Dictionary<NpcIntent, Transition>
        {
            [NpcIntent.AttemptContact] = new(AbsenceResponseStage.Detected, AbsenceResponseStage.ColleagueCalledPhone),
            [NpcIntent.ContactHousehold] = new(AbsenceResponseStage.ColleagueCalledPhone, AbsenceResponseStage.HouseholdContacted),
            [NpcIntent.NotifySupervisor] = new(AbsenceResponseStage.HouseholdContacted, AbsenceResponseStage.ManagementNotified),
            [NpcIntent.RequestWelfareCheck] = new(AbsenceResponseStage.ManagementNotified, AbsenceResponseStage.PoliceRequested)
        };

    public bool Handles(WorldEvent worldEvent)
        => worldEvent.ActionType == "npc.intent"
            && worldEvent.Type.StartsWith("npc_intent_", StringComparison.Ordinal);

    public WorldRuleEvaluation Evaluate(WorldRuleContext context, WorldEvent worldEvent)
    {
        if (context.Absences is null)
            return Refuse("Aucun système d'absence n'est disponible pour cette intention.");
        if (worldEvent.TargetNpcId is null)
            return Refuse("Une intention d'absence doit viser un résident.");
        if (!worldEvent.ActionParameters.TryGetValue("intent", out string? value)
            || !Enum.TryParse(value, true, out NpcIntent intent)
            || !Transitions.TryGetValue(intent, out Transition? transition))
            return Refuse("L'intention ne correspond à aucune règle d'absence.");

        AbsenceCase? absence = context.Absences.Cases.Values
            .FirstOrDefault(item => item.ResidentId == worldEvent.TargetNpcId
                && item.Stage is not AbsenceResponseStage.Resolved and not AbsenceResponseStage.Closed);
        if (absence is null)
            return Refuse("Aucune absence active ne correspond à cette intention.");
        if (absence.Stage != transition.Required)
            return Refuse($"La progression exige l'état {transition.Required}; état courant : {absence.Stage}.");

        WorldEffect effect = new(
            "advance_absence_response",
            worldEvent.SourceNpcId,
            worldEvent.TargetNpcId,
            absence.WorkplaceId,
            $"La règle d'absence applique l'intention {intent} à {worldEvent.TargetNpcId}.",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["intent"] = intent.ToString(),
                ["required-stage"] = transition.Required.ToString(),
                ["next-stage"] = transition.Next.ToString()
            });
        return new(true, "L'intention respecte les règles de progression de l'absence.", new[] { effect });
    }

    private static WorldRuleEvaluation Refuse(string explanation)
        => new(false, explanation, Array.Empty<WorldEffect>());
}

public sealed class NpcReactionWorldRule : IWorldActionRule
{
    private static readonly IReadOnlyDictionary<NpcReactionKind, string> EffectTypes
        = new Dictionary<NpcReactionKind, string>
        {
            [NpcReactionKind.Flee] = "reaction_route_avoidance",
            [NpcReactionKind.AvoidLocation] = "reaction_route_avoidance",
            [NpcReactionKind.ProtectSelf] = "reaction_self_protection",
            [NpcReactionKind.NotifyAuthorities] = "reaction_authority_report",
            [NpcReactionKind.Investigate] = "reaction_investigation",
            [NpcReactionKind.SeekHelp] = "reaction_seek_help"
        };

    public bool Handles(WorldEvent worldEvent)
        => worldEvent.ActionType == "npc.reaction"
            && (worldEvent.Type.StartsWith("npc_reaction_", StringComparison.Ordinal) || worldEvent.Type == "social_help");

    public WorldRuleEvaluation Evaluate(WorldRuleContext context, WorldEvent worldEvent)
    {
        if (!context.City.Residents.TryGetValue(worldEvent.SourceNpcId, out Resident? observer))
            return Refuse("Le PNJ qui réagit n'existe plus.");
        if (!worldEvent.ActionParameters.TryGetValue("reaction", out string? value)
            || !Enum.TryParse(value, true, out NpcReactionKind reaction))
            return Refuse("La réaction proposée est inconnue.");
        if (!EffectTypes.TryGetValue(reaction, out string? effectType))
            return new(true, "La réaction est enregistrée; elle ne produit pas encore de mutation matérielle.", Array.Empty<WorldEffect>());

        WorldEffect effect = new(
            effectType,
            observer.Id,
            worldEvent.TargetNpcId,
            worldEvent.LocationId,
            $"La règle de réaction applique {reaction} pour {observer.Name}.",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["reaction"] = reaction.ToString()
            });
        return new(true, "La réaction est compatible avec les faits observés.", new[] { effect });
    }

    private static WorldRuleEvaluation Refuse(string explanation)
        => new(false, explanation, Array.Empty<WorldEffect>());
}

public sealed class TransitionWorldActionRule : IWorldActionRule
{
    public bool Handles(WorldEvent worldEvent)
        => worldEvent.ActionType == "transition" && worldEvent.Type.StartsWith("transition_", StringComparison.Ordinal);

    public WorldRuleEvaluation Evaluate(WorldRuleContext context, WorldEvent worldEvent)
    {
        if (!worldEvent.ActionParameters.TryGetValue("transition", out string? value)
            || !Enum.TryParse(value, true, out TransitionKind transition))
            return Refuse("La transition proposée est inconnue.");
        if (!context.City.Residents.TryGetValue(worldEvent.SourceNpcId, out Resident? actor))
            return Refuse("L'acteur de la transition n'existe plus.");

        if (transition != TransitionKind.MoveToScheduledLocation)
            return new(true, "La transition est enregistrée; aucune mutation d'état n'est nécessaire pour ce type.", Array.Empty<WorldEffect>());
        if (worldEvent.TargetNpcId is null || !context.City.Buildings.ContainsKey(worldEvent.TargetNpcId))
            return Refuse("La destination de déplacement n'existe pas.");
        if (actor.Incapacitated || actor.Handcuffed || actor.AwayFromCity)
            return Refuse("L'acteur ne peut pas se déplacer dans son état courant.");

        WorldEffect effect = new(
            "move_resident",
            actor.Id,
            worldEvent.TargetNpcId,
            worldEvent.TargetNpcId,
            $"La règle de mobilité déplace {actor.Name} vers {worldEvent.TargetNpcId}.",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["transition"] = transition.ToString()
            });
        return new(true, "Le déplacement respecte les contraintes du monde.", new[] { effect });
    }

    private static WorldRuleEvaluation Refuse(string explanation)
        => new(false, explanation, Array.Empty<WorldEffect>());
}
