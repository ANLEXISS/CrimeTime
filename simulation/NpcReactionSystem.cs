namespace CrimeTime.Simulation;

public enum NpcReactionKind
{
    Ignore,
    Observe,
    Flee,
    ProtectSelf,
    SeekHelp,
    NotifyAuthorities,
    AssistTarget,
    Investigate,
    AvoidLocation,
    ExploitOpportunity,
    ConfrontThreat
}

public sealed record NpcReactionBrainState(
    float[][] HiddenWeights,
    float[][] OutputWeights,
    int Evaluations,
    int LearningUpdates);

/// <summary>
/// Small generic scorer for reaction candidates. It never creates an action
/// outside the candidates supplied by the world rules.
/// </summary>
public sealed class NpcReactionBrain
{
    private const int InputCount = 12;
    private const int HiddenCount = 6;
    private readonly float[,] _hidden = new float[HiddenCount, InputCount];
    private readonly float[,] _output = new float[Enum.GetValues<NpcReactionKind>().Length, HiddenCount];

    public NpcReactionBrain()
    {
        _hidden[0, 0] = 1f;
        _hidden[1, 1] = 1f;
        _hidden[2, 2] = 1f;
        _hidden[3, 3] = 1f;
        _hidden[4, 4] = 1f;
        _hidden[5, 5] = 0.6f;
        _hidden[5, 6] = 0.3f;
        _hidden[5, 7] = 0.2f;
        _hidden[5, 9] = 0.25f;
        _hidden[5, 10] = 0.35f;
        _hidden[5, 11] = 0.45f;

        SetOutput(NpcReactionKind.Flee, 0, 1.2f, 3, 0.7f);
        SetOutput(NpcReactionKind.ProtectSelf, 1, 1.2f, 5, 0.8f);
        SetOutput(NpcReactionKind.SeekHelp, 3, 1f, 0, 0.5f);
        SetOutput(NpcReactionKind.NotifyAuthorities, 3, 0.8f, 0, 0.6f, 5, 0.5f);
        SetOutput(NpcReactionKind.AssistTarget, 1, 0.7f, 4, 1f);
        SetOutput(NpcReactionKind.Investigate, 0, 0.35f, 3, 0.35f);
        SetOutput(NpcReactionKind.AvoidLocation, 0, 1f);
        SetOutput(NpcReactionKind.ExploitOpportunity, 2, 1.1f);
        SetOutput(NpcReactionKind.ConfrontThreat, 0, 0.65f, 5, 0.7f);
        SetOutput(NpcReactionKind.Observe, 4, 0.4f);
    }

    public int Evaluations { get; private set; }
    public int LearningUpdates { get; private set; }

    public float Score(IReadOnlyList<float> features, NpcReactionKind kind)
    {
        if (features.Count != InputCount) throw new ArgumentException($"Le cerveau attend {InputCount} caractéristiques.", nameof(features));
        Evaluations++;
        float[] hidden = Hidden(features);
        float[] probabilities = Probabilities(hidden);
        return probabilities[(int)kind];
    }

    public void Learn(IReadOnlyList<float> features, NpcReactionKind selectedReaction, float reward)
    {
        if (features.Count != InputCount) throw new ArgumentException($"Le cerveau attend {InputCount} caractéristiques.", nameof(features));
        float update = Math.Clamp(reward, -1f, 1f) * 0.005f;
        for (int hiddenIndex = 0; hiddenIndex < HiddenCount; hiddenIndex++)
            for (int inputIndex = 0; inputIndex < InputCount; inputIndex++)
                _hidden[hiddenIndex, inputIndex] += update * features[inputIndex] / HiddenCount;
        _output[(int)selectedReaction, 0] += update;
        LearningUpdates++;
    }

    public NpcReactionBrainState CaptureState()
        => new(
            Enumerable.Range(0, HiddenCount).Select(row => Enumerable.Range(0, InputCount).Select(column => _hidden[row, column]).ToArray()).ToArray(),
            Enumerable.Range(0, _output.GetLength(0)).Select(row => Enumerable.Range(0, HiddenCount).Select(column => _output[row, column]).ToArray()).ToArray(),
            Evaluations,
            LearningUpdates);

    public void RestoreState(NpcReactionBrainState state)
    {
        if (state.HiddenWeights.Length != HiddenCount || state.HiddenWeights.Any(row => row.Length != InputCount)) throw new ArgumentException("Dimensions cachées incompatibles.", nameof(state));
        if (state.OutputWeights.Length != _output.GetLength(0) || state.OutputWeights.Any(row => row.Length != HiddenCount)) throw new ArgumentException("Dimensions de sortie incompatibles.", nameof(state));
        for (int row = 0; row < HiddenCount; row++)
            for (int column = 0; column < InputCount; column++) _hidden[row, column] = state.HiddenWeights[row][column];
        for (int row = 0; row < _output.GetLength(0); row++)
            for (int column = 0; column < HiddenCount; column++) _output[row, column] = state.OutputWeights[row][column];
        Evaluations = state.Evaluations;
        LearningUpdates = state.LearningUpdates;
    }

    private float[] Hidden(IReadOnlyList<float> features)
    {
        float[] hidden = new float[HiddenCount];
        for (int row = 0; row < HiddenCount; row++)
        {
            for (int column = 0; column < InputCount; column++) hidden[row] += features[column] * _hidden[row, column];
            hidden[row] = MathF.Tanh(hidden[row]);
        }
        return hidden;
    }

    private float[] Probabilities(float[] hidden)
    {
        float[] logits = new float[_output.GetLength(0)];
        for (int row = 0; row < logits.Length; row++)
            for (int column = 0; column < HiddenCount; column++) logits[row] += _output[row, column] * hidden[column];
        float maximum = logits.Max();
        float[] exponentials = logits.Select(value => MathF.Exp(value - maximum)).ToArray();
        float total = exponentials.Sum();
        return exponentials.Select(value => value / total).ToArray();
    }

    private void SetOutput(NpcReactionKind kind, params float[] pairs)
    {
        for (int index = 0; index + 1 < pairs.Length; index += 2)
            _output[(int)kind, (int)pairs[index]] = pairs[index + 1];
    }
}

public sealed class NpcReactionValidator
{
    public bool CanExecute(CityWorld city, Resident observer, NpcEventPerception perception, NpcReactionKind kind, out string reason)
    {
        reason = string.Empty;
        if (observer.AwayFromCity || observer.Incapacitated || observer.Handcuffed)
        {
            reason = "Le PNJ ne peut pas agir dans son état actuel.";
            return false;
        }
        if (kind is NpcReactionKind.SeekHelp or NpcReactionKind.NotifyAuthorities && !observer.PhoneEnabled)
        {
            reason = "Un téléphone actif est nécessaire pour demander de l'aide.";
            return false;
        }
        if (kind is NpcReactionKind.Flee or NpcReactionKind.AvoidLocation && string.IsNullOrWhiteSpace(perception.Event.LocationId))
        {
            reason = "Aucun lieu exploitable n'est associé au danger.";
            return false;
        }
        if (kind is NpcReactionKind.AssistTarget or NpcReactionKind.ProtectSelf && perception.Event.TargetNpcId is null && !perception.IsTarget)
        {
            reason = "Aucune cible n'est identifiable pour cette réaction.";
            return false;
        }
        if (kind == NpcReactionKind.ExploitOpportunity && observer.Archetype == NpcArchetype.Civilian)
        {
            reason = "Le profil du PNJ ne permet pas d'exploiter cette opportunité.";
            return false;
        }
        if (kind == NpcReactionKind.ConfrontThreat && observer.Deviance.AggressionProbability < 0.5f)
        {
            reason = "L'agressivité disponible est insuffisante pour confronter la menace.";
            return false;
        }
        return true;
    }
}

public sealed record NpcEventSemantics(
    IReadOnlyList<string> Tags,
    float Threat,
    float Harm,
    float Opportunity,
    float Urgency,
    float PublicSafety);

public sealed record NpcEventPerception(
    string ObserverId,
    WorldEvent Event,
    IReadOnlyList<string> Tags,
    float Visibility,
    float Reliability,
    bool IsSource,
    bool IsTarget,
    bool IsCoLocated,
    bool IsKnownThroughMemory);

public sealed record NpcEventAppraisal(
    float Threat,
    float Harm,
    float Opportunity,
    float Urgency,
    float SocialRelevance,
    float Confidence,
    string Explanation);

public sealed record NpcReactionCandidate(
    NpcReactionKind Kind,
    float Score,
    string Reason);

public sealed record NpcReactionDecision(
    string ObserverId,
    string EventId,
    string EventType,
    NpcEventPerception Perception,
    NpcEventAppraisal Appraisal,
    NpcReactionKind SelectedReaction,
    float SelectedScore,
    IReadOnlyList<NpcReactionCandidate> Candidates,
    int DecidedAtMinute);

/// <summary>
/// Gives every resident an individual interpretation of a visible world fact.
/// The event itself is shared; visibility, reliability, appraisal and reaction
/// are private to the observing resident.
/// </summary>
public sealed class NpcReactionSystem
{
    private sealed record PendingLearning(
        string ObserverId,
        NpcReactionKind Reaction,
        float[] Features,
        string? LocationId,
        int DueMinute);

    private readonly HashSet<string> _observedEventKeys = new(StringComparer.Ordinal);
    private readonly NpcReactionValidator _validator = new();
    private readonly List<PendingLearning> _pendingLearning = new();
    private long _eventSequence;
    private int _lastLearningCleanupMinute = int.MinValue;

    public List<NpcReactionDecision> Decisions { get; } = new();
    public List<WorldEvent> Events { get; } = new();
    public NpcReactionBrain Brain { get; } = new();
    public MlpTrainingBuffer Training { get; } = new("npc-reaction", 12);
    public int Evaluations { get; private set; }
    public int PendingLearningCount => _pendingLearning.Count;
    public long EventSequence => _eventSequence;
    public IReadOnlyCollection<string> ObservedEventKeys => _observedEventKeys;

    public IReadOnlyList<NpcReactionDecision> Observe(CityWorld city, NpcKnowledgeSystem knowledge, WorldEvent worldEvent, int now)
    {
        ResolveLearning(city, worldEvent, now);
        string eventKey = string.IsNullOrWhiteSpace(worldEvent.EventId)
            ? $"{worldEvent.Day}:{worldEvent.MinuteOfDay}:{worldEvent.Type}:{worldEvent.SourceNpcId}:{worldEvent.TargetNpcId}:{worldEvent.LocationId}:{worldEvent.Description}"
            : worldEvent.EventId;
        if (!_observedEventKeys.Add(eventKey)) return Array.Empty<NpcReactionDecision>();

        NpcEventSemantics semantics = SemanticsFor(city, worldEvent);
        if (semantics.Tags.Count == 0) return Array.Empty<NpcReactionDecision>();

        List<NpcReactionDecision> decisions = new();
        foreach (Resident observer in city.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            NpcEventPerception? perception = Perceive(city, knowledge, observer, worldEvent, semantics);
            if (perception is null) continue;
            Evaluations++;

            NpcEventAppraisal appraisal = Appraise(city, observer, perception, semantics);
            float[] features = FeaturesFor(observer, perception, appraisal);
            NpcReactionCandidate[] candidates = GenerateCandidates(city, observer, perception, appraisal)
                .Select(candidate =>
                {
                    float brainScore = Brain.Score(features, candidate.Kind);
                    float score = Clamp01(candidate.Score * 0.65f + brainScore * 0.35f);
                    return candidate with { Score = score, Reason = $"{candidate.Reason} Score MLP={brainScore:0.00}." };
                })
                .Where(candidate => _validator.CanExecute(city, observer, perception, candidate.Kind, out _))
                .ToArray();
            if (candidates.Length == 0) continue;
            NpcReactionCandidate selected = candidates.OrderByDescending(item => item.Score).ThenBy(item => item.Kind).First();
            if (selected.Kind == NpcReactionKind.Ignore || selected.Score < 0.55f) continue;

            NpcReactionDecision decision = new(
                observer.Id,
                eventKey,
                worldEvent.Type,
                perception,
                appraisal,
                selected.Kind,
                selected.Score,
                candidates,
                now);
            decisions.Add(decision);
            Decisions.Add(decision);
            Events.Add(CreateReactionEvent(city, observer, worldEvent, decision, now));
            _pendingLearning.Add(new PendingLearning(observer.Id, selected.Kind, features.ToArray(), worldEvent.LocationId, now + 30));
        }
        if (_pendingLearning.Count > 512)
            _pendingLearning.RemoveRange(0, _pendingLearning.Count - 512);
        return decisions;
    }

    public void Learn(CityWorld city, NpcReactionDecision decision, float reward)
    {
        if (!city.Residents.TryGetValue(decision.ObserverId, out Resident? observer)) return;
        IReadOnlyList<float> features = FeaturesFor(observer, decision.Perception, decision.Appraisal);
        Training.RecordAndTrain(
            decision.DecidedAtMinute,
            features,
            (int)decision.SelectedReaction,
            reward,
            (sample, action, value) => Brain.Learn(sample, (NpcReactionKind)action, value));
    }

    public void Restore(
        IEnumerable<NpcReactionDecision> decisions,
        IEnumerable<WorldEvent> events,
        IEnumerable<string> observedEventKeys,
        int evaluations,
        long eventSequence)
    {
        Decisions.Clear();
        Decisions.AddRange(decisions);
        Events.Clear();
        Events.AddRange(events);
        _observedEventKeys.Clear();
        foreach (string key in observedEventKeys) _observedEventKeys.Add(key);
        _pendingLearning.Clear();
        Evaluations = Math.Max(0, evaluations);
        _eventSequence = eventSequence;
    }

    private void ResolveLearning(CityWorld city, WorldEvent worldEvent, int now)
    {
        if (_pendingLearning.Count == 0) return;
        bool outcomeEvent = worldEvent.Type == "action_refused" || worldEvent.Type.StartsWith("state_", StringComparison.Ordinal);
        if (!outcomeEvent)
        {
            if (_lastLearningCleanupMinute == int.MinValue || now - _lastLearningCleanupMinute >= 5)
            {
                _pendingLearning.RemoveAll(pending => now >= pending.DueMinute);
                _lastLearningCleanupMinute = now;
            }
            return;
        }
        List<PendingLearning> resolved = new();
        foreach (PendingLearning pending in _pendingLearning)
        {
            float? reward = null;
            if (worldEvent.Type == "action_refused"
                && (worldEvent.SourceNpcId == pending.ObserverId || worldEvent.TargetNpcId == pending.ObserverId))
                reward = -1f;
            else if (worldEvent.Type.StartsWith("state_", StringComparison.Ordinal)
                && (worldEvent.TargetNpcId == pending.ObserverId
                    || (pending.LocationId is not null && pending.LocationId == worldEvent.LocationId
                        && pending.Reaction is NpcReactionKind.NotifyAuthorities or NpcReactionKind.Investigate)))
                reward = 1f;
            else if (now >= pending.DueMinute)
                resolved.Add(pending);

            if (reward is float value)
            {
                Training.RecordAndTrain(
                    now,
                    pending.Features,
                    (int)pending.Reaction,
                    value,
                    (sample, action, result) => Brain.Learn(sample, (NpcReactionKind)action, result));
                resolved.Add(pending);
            }
        }

        foreach (PendingLearning pending in resolved) _pendingLearning.Remove(pending);
    }

    private static NpcEventPerception? Perceive(CityWorld city, NpcKnowledgeSystem knowledge, Resident observer, WorldEvent worldEvent, NpcEventSemantics semantics)
    {
        if (observer.AwayFromCity || observer.Incapacitated || observer.Handcuffed) return null;

        bool isSource = worldEvent.SourceNpcId == observer.Id;
        bool isTarget = worldEvent.TargetNpcId == observer.Id;
        if (isSource && !isTarget) return null;
        bool coLocated = worldEvent.LocationId is not null && observer.CurrentLocationId == worldEvent.LocationId;
        bool knownThroughMemory = knowledge.For(observer.Id).Any(memory => SameFact(memory.Event, worldEvent));
        bool visible = worldEvent.PublicInformation || isSource || isTarget || coLocated || knownThroughMemory;
        if (!visible) return null;

        float visibility = isTarget || isSource ? 1f : coLocated ? 0.9f : worldEvent.PublicInformation ? 0.65f : 0.45f;
        float reliability = knownThroughMemory ? 0.8f : isTarget || isSource ? 0.95f : coLocated ? 0.75f : 0.55f;
        return new(observer.Id, worldEvent, semantics.Tags, visibility, reliability, isSource, isTarget, coLocated, knownThroughMemory);
    }

    private static NpcEventAppraisal Appraise(CityWorld city, Resident observer, NpcEventPerception perception, NpcEventSemantics semantics)
    {
        SocialRelationState? sourceRelation = city.Residents.ContainsKey(perception.Event.SourceNpcId)
            ? city.FindSocialRelation(observer.Id, perception.Event.SourceNpcId)
            : null;
        SocialRelationState? targetRelation = perception.Event.TargetNpcId is not null && city.Residents.ContainsKey(perception.Event.TargetNpcId)
            ? city.FindSocialRelation(observer.Id, perception.Event.TargetNpcId)
            : null;

        float relationFear = Math.Max(0, sourceRelation?.Fear ?? 0) / 100f;
        float relationTrust = Math.Max(0, targetRelation?.Trust ?? 0) / 100f;
        float directRelevance = perception.IsTarget ? 1f : perception.IsSource ? 0.8f : perception.IsCoLocated ? 0.65f : 0.25f;
        float stress = observer.Stress / 100f;
        float threat = Clamp01(semantics.Threat * perception.Visibility * (0.8f + relationFear * 0.3f) + (perception.IsTarget ? 0.18f : 0f));
        float harm = Clamp01(semantics.Harm * perception.Visibility + (perception.IsTarget ? 0.2f : 0f));
        float opportunity = Clamp01(semantics.Opportunity * (1f + observer.Deviance.CrimeActivityProbability * 0.35f));
        float urgency = Clamp01(semantics.Urgency * perception.Visibility + stress * 0.1f);
        float socialRelevance = Clamp01(directRelevance * 0.65f + relationTrust * 0.25f + (targetRelation is not null ? 0.1f : 0f));
        float confidence = Clamp01(perception.Visibility * 0.55f + perception.Reliability * 0.45f);
        string explanation = $"visibilité={perception.Visibility:0.00}, fiabilité={perception.Reliability:0.00}, menace={threat:0.00}, dommage={harm:0.00}, urgence={urgency:0.00}";
        return new(threat, harm, opportunity, urgency, socialRelevance, confidence, explanation);
    }

    private static NpcReactionCandidate[] GenerateCandidates(CityWorld city, Resident observer, NpcEventPerception perception, NpcEventAppraisal appraisal)
    {
        List<NpcReactionCandidate> candidates = new()
        {
            new(NpcReactionKind.Ignore, 0.25f + observer.Energy / 1000f, "Aucune action immédiate n'est jugée nécessaire.")
        };

        bool authorityAlreadyNotified = perception.Tags.Contains("authority_response", StringComparer.Ordinal);
        bool authorityRole = observer.Occupation is OccupationKind.PoliceOfficer or OccupationKind.Firefighter or OccupationKind.Doctor or OccupationKind.Nurse;
        if (authorityAlreadyNotified)
        {
            if (authorityRole)
                candidates.Add(new(NpcReactionKind.Investigate, 0.35f + appraisal.Urgency * 0.35f, "Le PNJ vérifie une intervention déjà demandée."));
            return candidates.ToArray();
        }

        if (appraisal.Threat > 0.25f)
        {
            float fear = city.Residents.ContainsKey(perception.Event.SourceNpcId)
                ? Math.Max(0, city.FindSocialRelation(observer.Id, perception.Event.SourceNpcId)?.Fear ?? 0) / 100f
                : 0.2f;
            candidates.Add(new(NpcReactionKind.Flee, Clamp01(appraisal.Threat * (0.45f + fear * 0.35f)), "La menace rend le retrait préférable."));
            candidates.Add(new(NpcReactionKind.AvoidLocation, Clamp01(appraisal.Threat * 0.55f), "Le lieu devient temporairement défavorable."));
        }

        if (perception.IsTarget && appraisal.Harm > 0.2f)
        {
            candidates.Add(new(NpcReactionKind.ProtectSelf, Clamp01(0.35f + appraisal.Harm * 0.55f + observer.Stress / 500f), "Le PNJ est directement concerné et protège sa propre situation."));
            if (observer.PhoneEnabled)
                candidates.Add(new(NpcReactionKind.SeekHelp, Clamp01(0.25f + appraisal.Urgency * 0.55f), "La situation personnelle justifie une demande d'aide."));
        }

        if (appraisal.Urgency > 0.35f && observer.PhoneEnabled)
            candidates.Add(new(NpcReactionKind.SeekHelp, Clamp01(0.2f + appraisal.Urgency * 0.55f + appraisal.Threat * 0.2f), "L'urgence justifie de solliciter une aide extérieure."));

        if (authorityRole || appraisal.Threat > 0.7f && appraisal.Urgency > 0.5f)
            candidates.Add(new(NpcReactionKind.NotifyAuthorities, Clamp01(0.25f + appraisal.Threat * 0.3f + appraisal.Urgency * 0.4f + (authorityRole ? 0.2f : 0f)), "Le rôle ou le niveau de danger favorise le signalement."));

        if (appraisal.Harm > 0.45f && !perception.IsTarget)
        {
            float helpScore = 0.15f + appraisal.Harm * 0.28f + appraisal.SocialRelevance * 0.3f - observer.Stress * 0.12f / 100f;
            candidates.Add(new(NpcReactionKind.AssistTarget, Clamp01(helpScore), "Une aide à la cible est envisageable selon la proximité sociale."));
        }

        if (appraisal.Threat < 0.65f || observer.Occupation == OccupationKind.PoliceOfficer)
            candidates.Add(new(NpcReactionKind.Investigate, Clamp01(0.15f + appraisal.Urgency * 0.2f + observer.Suspicion / 250f + (observer.Occupation == OccupationKind.PoliceOfficer ? 0.25f : 0f)), "Le PNJ cherche à réduire l'incertitude."));

        if (appraisal.Opportunity > 0.35f && observer.Archetype != NpcArchetype.Civilian)
            candidates.Add(new(NpcReactionKind.ExploitOpportunity, Clamp01(0.2f + appraisal.Opportunity * 0.6f), "La situation peut servir les objectifs du PNJ."));

        if (perception.Event.Type.Contains("territory", StringComparison.OrdinalIgnoreCase)
            && observer.Archetype is NpcArchetype.GangMember or NpcArchetype.GangLeader
            && observer.Deviance.AggressionProbability > 0.5f)
            candidates.Add(new(NpcReactionKind.ConfrontThreat, Clamp01(0.2f + observer.Deviance.AggressionProbability * 0.55f + appraisal.Threat * 0.2f), "Le rôle criminel et l'agressivité favorisent la confrontation."));

        return candidates.ToArray();
    }

    private static float[] FeaturesFor(Resident observer, NpcEventPerception perception, NpcEventAppraisal appraisal)
        => new[]
        {
            appraisal.Threat,
            appraisal.Harm,
            appraisal.Opportunity,
            appraisal.Urgency,
            appraisal.SocialRelevance,
            appraisal.Confidence,
            perception.Visibility,
            perception.Reliability,
            observer.Stress / 100f,
            observer.Energy / 100f,
            observer.Occupation is OccupationKind.PoliceOfficer or OccupationKind.Firefighter or OccupationKind.Doctor or OccupationKind.Nurse ? 1f : 0f,
            perception.IsTarget ? 1f : 0f
        };

    private WorldEvent CreateReactionEvent(CityWorld city, Resident observer, WorldEvent sourceEvent, NpcReactionDecision decision, int now)
    {
        string? targetId = city.Residents.ContainsKey(sourceEvent.SourceNpcId) && sourceEvent.SourceNpcId != observer.Id
            ? sourceEvent.SourceNpcId
            : sourceEvent.TargetNpcId is not null && city.Residents.ContainsKey(sourceEvent.TargetNpcId) && sourceEvent.TargetNpcId != observer.Id
                ? sourceEvent.TargetNpcId
                : null;
        string type = decision.SelectedReaction == NpcReactionKind.AssistTarget
            ? "social_help"
            : $"npc_reaction_{decision.SelectedReaction.ToString().ToLowerInvariant()}";
        string description = $"{observer.Name} choisit {decision.SelectedReaction} après avoir perçu {sourceEvent.Type} ({decision.Appraisal.Explanation}).";
        return new WorldEvent(++_eventSequence, now / 1440 + 1, now % 1440, type, observer.Id, targetId, description,
            decision.SelectedReaction is NpcReactionKind.NotifyAuthorities or NpcReactionKind.SeekHelp)
        {
            LocationId = sourceEvent.LocationId,
            ParentEventId = string.IsNullOrWhiteSpace(sourceEvent.EventId) ? null : sourceEvent.EventId,
            CausalChainId = sourceEvent.CausalChainId,
            ActionType = "npc.reaction",
            ActionParameters = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["reaction"] = decision.SelectedReaction.ToString(),
                ["perceived-event"] = sourceEvent.Type
            },
            ObservationSignature = $"{observer.Id}|{sourceEvent.EventId}|{sourceEvent.Type}|{sourceEvent.LocationId}"
        };
    }

    private static NpcEventSemantics SemanticsFor(CityWorld city, WorldEvent worldEvent)
    {
        string type = worldEvent.Type.ToLowerInvariant();
        if (city.EventSemantics.TryGetValue(worldEvent.Type, out NpcEventSemantics? defined)) return defined;
        if (type.StartsWith("npc_reaction_") || type.StartsWith("state_") || type == "social_opinion_changed") return EmptySemantics;
        if (type == "emergency_dispatch_requested") return new(new[] { "public_safety", "authority_response" }, 0.55f, 0.45f, 0.02f, 0.65f, 1f);
        if (type.Contains("accident")) return new(new[] { "threat", "public_safety" }, 0.92f, 0.75f, 0.02f, 0.95f, 1f);
        if (type.Contains("pickpocket") || type.Contains("steal") || type.Contains("robbery")) return new(new[] { "crime", "property", "threat" }, 0.72f, 0.65f, 0.2f, 0.72f, 0.35f);
        if (type.Contains("territory") || type.Contains("attack") || type.Contains("threat")) return new(new[] { "conflict", "threat", "territory" }, 0.82f, 0.62f, 0.4f, 0.75f, 0.3f);
        if (type.Contains("absence") || type.Contains("missing") || type.Contains("anomaly")) return new(new[] { "anomaly", "social" }, 0.25f, 0.1f, 0.05f, 0.45f, 0.2f);
        if (type.Contains("shortage") || type.Contains("rent_missed") || type.Contains("stress")) return new(new[] { "need", "economic" }, 0.18f, 0.2f, 0.1f, 0.5f, 0.1f);
        if (type.Contains("betray") || type.Contains("help") || type.Contains("support")) return new(new[] { "social" }, 0.2f, type.Contains("betray") ? 0.7f : 0.05f, 0.15f, 0.45f, 0.2f);
        return worldEvent.PublicInformation ? new(new[] { "public_event" }, 0.08f, 0.02f, 0.02f, 0.2f, 1f) : EmptySemantics;
    }

    private static readonly NpcEventSemantics EmptySemantics = new(Array.Empty<string>(), 0f, 0f, 0f, 0f, 0f);

    private static bool SameFact(WorldEvent first, WorldEvent second)
        => (!string.IsNullOrWhiteSpace(first.EventId) && first.EventId == second.EventId)
            || (first.Type == second.Type
                && first.SourceNpcId == second.SourceNpcId
                && first.TargetNpcId == second.TargetNpcId
                && first.LocationId == second.LocationId
                && first.Day == second.Day
                && first.MinuteOfDay == second.MinuteOfDay);

    private static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
}
