namespace CrimeTime.Simulation;

public enum TransitionKind
{
    Wait,
    CallPhone,
    ContactHousehold,
    NotifyManager,
    RequestPolice,
    MoveToScheduledLocation,
    Investigate,
    EnterBuilding,
    SecureObject,
    Extract
}

public sealed record WorldObservation(
    string ActorId,
    int TotalMinute,
    string CurrentLocationId,
    IReadOnlyList<string> Facts,
    IReadOnlyList<float> Features,
    string Signature);

public sealed record TransitionCandidate(
    string Id,
    TransitionKind Kind,
    string ActorId,
    string? TargetId,
    IReadOnlyList<string> Preconditions,
    float Urgency,
    float Risk,
    string Explanation);

public sealed record JunctionDecision(
    TransitionCandidate Candidate,
    float Score,
    float Confidence,
    string Explanation,
    IReadOnlyList<float> OutputVector);

public sealed record TransitionExecution(
    bool Accepted,
    WorldEvent? Event,
    string Explanation);

public sealed class WorldObservationReader
{
    public WorldObservation Read(CityWorld city, WorldClock clock, string actorId, AbsenceResponseSystem? absences = null)
    {
        if (!city.Residents.TryGetValue(actorId, out Resident? actor))
            throw new ArgumentException($"Acteur inconnu : {actorId}.", nameof(actorId));

        List<string> facts = new();
        ScheduleEntry? activity = actor.Schedule.Find(clock.Weekday, clock.MinuteOfDay);
        if (activity is not null) facts.Add($"activity:{activity.Activity}");
        if (actor.Incapacitated) facts.Add("actor:incapacitated");
        if (actor.Handcuffed) facts.Add("actor:handcuffed");
        if (actor.PhoneEnabled) facts.Add("actor:phone-enabled");
        if (actor.CurrentLocationId is not null) facts.Add($"location:{actor.CurrentLocationId}");

        int knownAbsences = absences?.Cases.Values.Count(item => item.Stage is not AbsenceResponseStage.Resolved and not AbsenceResponseStage.Closed) ?? 0;
        int expectedWorkersMissing = city.Residents.Values.Count(resident =>
        {
            ScheduleEntry? entry = resident.Schedule.Find(clock.Weekday, clock.MinuteOfDay);
            return entry is not null && entry.Activity is ActivityKind.Work or ActivityKind.OnCall
                && resident.WorkplaceBuildingId is not null && resident.CurrentLocationId != resident.WorkplaceBuildingId;
        });
        facts.Add($"world:buildings:{city.Buildings.Count}");
        facts.Add($"world:missing-workers:{expectedWorkersMissing}");
        facts.Add($"world:open-buildings:{city.Buildings.Values.Count(building => IsOpen(building, clock.MinuteOfDay))}");
        facts.Add($"world:active-devices:{city.SecurityDevices.Values.Count(device => device.Active && !device.Bypassed)}");
        facts.Add($"world:known-absences:{knownAbsences}");

        float[] features =
        {
            clock.MinuteOfDay / 1440f,
            actor.Energy / 100f,
            actor.Stress / 100f,
            actor.Suspicion / 100f,
            actor.RespondsToCalls ? 1f : 0f,
            actor.CurrentLocationId == activity?.LocationId ? 1f : 0f,
            Math.Clamp(expectedWorkersMissing / 10f, 0f, 1f),
            Math.Clamp(knownAbsences / 10f, 0f, 1f),
            Math.Clamp(city.SecurityDevices.Values.Count(device => device.Active && !device.Bypassed) / 20f, 0f, 1f)
        };
        string signature = string.Join('|', actorId, clock.TotalMinutes, facts.OrderBy(value => value, StringComparer.Ordinal));
        return new WorldObservation(actorId, clock.TotalMinutes, actor.CurrentLocationId ?? actor.HomeBuildingId, facts, features, signature);
    }

    private static bool IsOpen(CityBuilding building, int minute)
        => building.OpenToPublic && (building.OpeningMinute <= building.ClosingMinute
            ? minute >= building.OpeningMinute && minute < building.ClosingMinute
            : minute >= building.OpeningMinute || minute < building.ClosingMinute);
}

public sealed class TransitionGenerator
{
    public IReadOnlyList<TransitionCandidate> Generate(CityWorld city, WorldClock clock, WorldObservation observation, AbsenceResponseSystem? absences = null)
    {
        if (!city.Residents.TryGetValue(observation.ActorId, out Resident? actor)) return Array.Empty<TransitionCandidate>();
        List<TransitionCandidate> candidates = new()
        {
            new("wait", TransitionKind.Wait, actor.Id, null, Array.Empty<string>(), 0.05f, 0f, "Conserver son état et observer le monde.")
        };

        ScheduleEntry? activity = actor.Schedule.Find(clock.Weekday, clock.MinuteOfDay);
        if (!actor.Incapacitated && !actor.Handcuffed && activity is not null && actor.CurrentLocationId != activity.LocationId)
            candidates.Add(new("routine:" + activity.LocationId, TransitionKind.MoveToScheduledLocation, actor.Id, activity.LocationId, new[] { "actor:mobile" }, 0.4f, 0.05f, $"Rejoindre le lieu prévu pour {activity.Activity}."));

        foreach (Relationship relationship in city.Relationships.Values.Where(item => item.SourceResidentId == actor.Id))
        {
            if (!city.Residents.TryGetValue(relationship.TargetResidentId, out Resident? target)) continue;
            if (!target.RespondsToCalls)
                candidates.Add(new($"call:{target.Id}", TransitionKind.CallPhone, actor.Id, target.Id, new[] { "actor:phone-enabled" }, 0.35f, 0.1f, $"Tenter de joindre {target.Name}, sans garantie de réponse."));
            else if (target.CurrentLocationId != target.WorkplaceBuildingId)
                candidates.Add(new($"call:{target.Id}", TransitionKind.CallPhone, actor.Id, target.Id, new[] { "actor:phone-enabled" }, 0.15f, 0.02f, $"Vérifier la situation de {target.Name}."));
        }

        foreach (AbsenceCase absence in absences?.Cases.Values ?? Array.Empty<AbsenceCase>())
        {
            if (absence.Stage is AbsenceResponseStage.Resolved or AbsenceResponseStage.Closed || absence.ResidentId == actor.Id) continue;
            if (!city.Residents.TryGetValue(absence.ResidentId, out Resident? absent)) continue;
            if (absence.Stage == AbsenceResponseStage.Detected)
                candidates.Add(new($"call-absence:{absent.Id}", TransitionKind.CallPhone, actor.Id, absent.Id, new[] { "absence:detected", "actor:phone-enabled" }, 0.75f, 0.05f, "L'absence est observable, un appel est possible."));
            if (absence.Stage == AbsenceResponseStage.ColleagueCalledPhone)
                candidates.Add(new($"household:{absent.HouseholdId}", TransitionKind.ContactHousehold, actor.Id, absent.HouseholdId, new[] { "absence:unresolved" }, 0.7f, 0.1f, "L'appel n'a pas résolu l'absence; contacter le domicile."));
            if (absence.Stage == AbsenceResponseStage.HouseholdContacted)
                candidates.Add(new($"manager:{absent.WorkplaceBuildingId}", TransitionKind.NotifyManager, actor.Id, absent.WorkplaceBuildingId, new[] { "absence:unresolved" }, 0.8f, 0.15f, "La situation devient un problème de travail à signaler."));
            if (absence.Stage == AbsenceResponseStage.ManagementNotified)
                candidates.Add(new($"police:{absent.WorkplaceBuildingId}", TransitionKind.RequestPolice, actor.Id, absent.WorkplaceBuildingId, new[] { "absence:unresolved" }, 0.95f, 0.25f, "Demander une vérification de sécurité après les contacts restés sans réponse."));
        }

        return candidates;
    }
}

public sealed class MlpJunctionPolicy
{
    private readonly float[,] _hiddenWeights =
    {
        { 0.2f, 0.5f, -0.2f, 0.1f, 0.4f, 0.2f, 0.3f, 0.6f, -0.1f },
        { 0.1f, -0.4f, 0.5f, 0.2f, 0.1f, 0.1f, 0.6f, 0.3f, 0.2f },
        { -0.2f, 0.1f, 0.3f, 0.5f, 0.2f, -0.1f, 0.1f, 0.7f, 0.4f },
        { 0.3f, 0.2f, -0.1f, 0.2f, 0.3f, 0.4f, 0.4f, 0.2f, 0.1f }
    };

    public int Evaluations { get; private set; }
    public int LearningUpdates { get; private set; }

    public MlpJunctionPolicyState CaptureState()
        => new(Enumerable.Range(0, _hiddenWeights.GetLength(0)).Select(row => Enumerable.Range(0, _hiddenWeights.GetLength(1)).Select(column => _hiddenWeights[row, column]).ToArray()).ToArray(), Evaluations, LearningUpdates);

    public void RestoreState(MlpJunctionPolicyState state)
    {
        if (state.HiddenWeights.Length != _hiddenWeights.GetLength(0) || state.HiddenWeights.Any(row => row.Length != _hiddenWeights.GetLength(1))) throw new ArgumentException("Dimensions des poids de jonction incompatibles.", nameof(state));
        for (int row = 0; row < _hiddenWeights.GetLength(0); row++)
            for (int column = 0; column < _hiddenWeights.GetLength(1); column++) _hiddenWeights[row, column] = state.HiddenWeights[row][column];
        Evaluations = state.Evaluations;
        LearningUpdates = state.LearningUpdates;
    }

    public JunctionDecision Choose(WorldObservation observation, IReadOnlyList<TransitionCandidate> candidates)
    {
        if (candidates.Count == 0) throw new InvalidOperationException("Aucune transition candidate.");
        Evaluations++;
        float[] hidden = new float[_hiddenWeights.GetLength(0)];
        for (int h = 0; h < hidden.Length; h++)
            for (int input = 0; input < observation.Features.Count; input++) hidden[h] += observation.Features[input] * _hiddenWeights[h, input];
        for (int h = 0; h < hidden.Length; h++) hidden[h] = MathF.Tanh(hidden[h]);

        TransitionCandidate selected = candidates
            .OrderByDescending(candidate => Score(candidate, hidden))
            .ThenBy(candidate => candidate.Id, StringComparer.Ordinal)
            .First();
        float score = Score(selected, hidden);
        float second = candidates.Where(candidate => candidate != selected).Select(candidate => Score(candidate, hidden)).DefaultIfEmpty(score - 1f).Max();
        float confidence = Math.Clamp(0.5f + (score - second) / 2f, 0.05f, 0.99f);
        return new(selected, score, confidence, $"Transition sélectionnée parmi {candidates.Count} possibilités compatibles.", hidden);
    }

    public void Learn(WorldObservation observation, JunctionDecision decision, float reward)
    {
        float delta = Math.Clamp(reward, -1f, 1f) * 0.01f;
        for (int h = 0; h < _hiddenWeights.GetLength(0); h++)
            for (int input = 0; input < observation.Features.Count; input++) _hiddenWeights[h, input] += delta * observation.Features[input] * (h + 1) / _hiddenWeights.GetLength(0);
        LearningUpdates++;
    }

    private static float Score(TransitionCandidate candidate, IReadOnlyList<float> hidden)
        => candidate.Urgency * 1.8f - candidate.Risk * 0.8f + hidden[0] * candidate.Urgency + hidden[1] * (1f - candidate.Risk) + hidden[2] * (candidate.Kind == TransitionKind.Wait ? 0.15f : 0.4f) + hidden[3] * 0.05f;
}

public sealed record MlpJunctionPolicyState(float[][] HiddenWeights, int Evaluations, int LearningUpdates);

public sealed class TransitionValidator
{
    public bool IsValid(CityWorld city, WorldClock clock, TransitionCandidate candidate, WorldObservation observation, out string reason)
    {
        reason = "Transition compatible avec l'observation courante.";
        if (candidate.ActorId != observation.ActorId) { reason = "L'acteur de la transition ne correspond pas à l'observation."; return false; }
        if (candidate.Kind == TransitionKind.CallPhone && (candidate.TargetId is null || !city.Residents.TryGetValue(candidate.TargetId, out Resident? target) || !target.PhoneEnabled)) { reason = "La cible n'a pas de téléphone actif."; return false; }
        if (candidate.Kind == TransitionKind.MoveToScheduledLocation && city.Buildings.ContainsKey(candidate.TargetId ?? "") == false) { reason = "Le lieu de routine n'existe pas."; return false; }
        if (candidate.Kind == TransitionKind.RequestPolice && !city.Buildings.ContainsKey(candidate.TargetId ?? "")) { reason = "Le lieu du signalement n'existe pas."; return false; }
        return true;
    }
}

public sealed class TransitionExecutor
{
    private readonly WorldActionPipeline _actionPipeline;
    private long _sequence;
    public long EventSequence => _sequence;

    public TransitionExecutor(WorldActionPipeline? actionPipeline = null)
    {
        _actionPipeline = actionPipeline ?? new WorldActionPipeline();
    }

    public void RestoreSequence(long sequence)
    {
        if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        _sequence = sequence;
    }

    public TransitionExecution Execute(CityWorld city, WorldClock clock, TransitionCandidate candidate, TransitionValidator validator, WorldObservation observation)
    {
        if (!validator.IsValid(city, clock, candidate, observation, out string reason)) return new(false, null, reason);
        int now = clock.TotalMinutes;
        WorldActionProposal proposal = new(
            "transition",
            $"transition_{candidate.Kind}",
            candidate.ActorId,
            candidate.TargetId,
            observation.CurrentLocationId,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["transition"] = candidate.Kind.ToString(),
                ["candidate-id"] = candidate.Id
            },
            1f,
            now,
            now,
            observation.Signature,
            candidate.Explanation);
        WorldActionExecution execution = _actionPipeline.Submit(city, clock, proposal, ++_sequence);
        return new(execution.Accepted, execution.Event, execution.Explanation);
    }
}

public sealed class TransitionJunctionEngine
{
    private readonly WorldObservationReader _reader = new();
    private readonly TransitionGenerator _generator = new();
    private readonly MlpJunctionPolicy _policy = new();
    private readonly TransitionValidator _validator = new();
    private readonly TransitionExecutor _executor;

    public TransitionJunctionEngine(WorldActionPipeline? actionPipeline = null)
    {
        _executor = new TransitionExecutor(actionPipeline);
    }

    public MlpJunctionPolicy Policy => _policy;
    public List<WorldEvent> Events { get; } = new();
    public long EventSequence => _executor.EventSequence;

    public void Restore(IEnumerable<WorldEvent> events, MlpJunctionPolicyState policyState, long eventSequence)
    {
        Events.Clear();
        Events.AddRange(events);
        _policy.RestoreState(policyState);
        _executor.RestoreSequence(eventSequence);
    }

    public JunctionDecision Think(CityWorld city, WorldClock clock, string actorId, AbsenceResponseSystem? absences = null)
    {
        WorldObservation observation = _reader.Read(city, clock, actorId, absences);
        return _policy.Choose(observation, _generator.Generate(city, clock, observation, absences));
    }

    public TransitionExecution ThinkAndExecute(CityWorld city, WorldClock clock, string actorId, AbsenceResponseSystem? absences = null)
    {
        WorldObservation observation = _reader.Read(city, clock, actorId, absences);
        JunctionDecision decision = _policy.Choose(observation, _generator.Generate(city, clock, observation, absences));
        TransitionExecution execution = _executor.Execute(city, clock, decision.Candidate, _validator, observation);
        if (execution.Event is not null) Events.Add(execution.Event);
        return execution;
    }
}
