namespace CrimeTime.Simulation;

public enum NpcIntent
{
    MaintainRoutine,
    ObserveAnomaly,
    AttemptContact,
    ContactHousehold,
    NotifySupervisor,
    RequestWelfareCheck
}

public sealed record NpcPerception(
    string NpcId,
    string? WorkplaceId,
    string? ObservedTargetId,
    AbsenceResponseStage? ObservedAbsenceStage,
    IReadOnlyList<string> Facts,
    IReadOnlyList<float> Features);

public sealed record NpcInference(
    NpcIntent Intent,
    float AnomalyProbability,
    float ErrorProbability,
    float ConcernProbability,
    float Confidence,
    IReadOnlyDictionary<NpcIntent, float> IntentProbabilities);

public sealed record CognitiveAction(
    string NpcId,
    NpcIntent Intent,
    string? TargetId,
    NpcInference Inference,
    WorldEvent Event);

public sealed class NpcPerceptionReader
{
    public NpcPerception Read(CityWorld city, WorldClock clock, Resident npc, AbsenceResponseSystem absences, NpcKnowledgeSystem? knowledge = null)
    {
        AbsenceCase? absence = absences.Cases.Values
            .Where(item => item.Stage is not AbsenceResponseStage.Resolved and not AbsenceResponseStage.Closed)
            .Where(item => city.Residents.TryGetValue(item.ResidentId, out Resident? target)
                && (target.WorkplaceBuildingId == npc.WorkplaceBuildingId
                    || (target.EmployerOrganizationId is not null
                        && city.Organizations.TryGetValue(target.EmployerOrganizationId, out Organization? organization)
                        && organization.ManagerResidentId == npc.Id))
                && (knowledge is null || knowledge.Knows(npc.Id, "absence_detected", item.ResidentId))
                && item.ResidentId != npc.Id)
            .OrderByDescending(item => item.Stage)
            .FirstOrDefault();

        int colleagues = npc.WorkplaceBuildingId is not null && city.Buildings.TryGetValue(npc.WorkplaceBuildingId, out CityBuilding? workplace)
            ? workplace.EmployeeIds.Count(id => id != npc.Id)
            : 0;
        float absenceLevel = absence is null ? 0f : ((int)absence.Stage + 1) / (float)AbsenceResponseStage.PoliceRequested;
        float socialAccess = absence is null ? 0f : city.Relationships.Values.Any(relation =>
            relation.SourceResidentId == npc.Id && relation.TargetResidentId == absence.ResidentId) ? 1f : 0.25f;
        NpcMemory[] knownMemories = knowledge?.For(npc.Id).Where(memory => memory.Reliability > 0.1f).ToArray() ?? Array.Empty<NpcMemory>();
        NpcKnowledgeArchiveSummary archived = knowledge?.SummaryFor(npc.Id) ?? new NpcKnowledgeArchiveSummary(npc.Id, 0, 0, 0, 0);
        int flowMemories = knownMemories.Count(memory => memory.Event.Type is "person_arrived_location" or "person_left_location") + archived.ArchivedFlowObservations;
        int paidInformation = knownMemories.Count(memory => memory.Event.Type == "paid_information") + archived.ArchivedPaidInformation;
        float memorySignal = Math.Clamp(flowMemories / 10f + paidInformation / 5f, 0f, 1f);
        List<string> facts = new()
        {
            $"npc:occupation:{npc.Occupation}",
            $"npc:location:{npc.CurrentLocationId}",
            $"npc:stress:{npc.Stress}",
            $"npc:energy:{npc.Energy}",
            $"workplace:colleagues:{colleagues}",
            $"absence:stage:{absence?.Stage.ToString() ?? "none"}"
        };
        if (absence is not null) facts.Add($"absence:target:{absence.ResidentId}");
        facts.Add($"memory:reliable:{knownMemories.Length}");
        facts.Add($"memory:archived:{archived.ArchivedMemories}");
        facts.Add($"memory:flow:{flowMemories}");
        facts.Add($"memory:paid-information:{paidInformation}");

        float[] features =
        {
            absence is null ? 0f : 1f,
            absenceLevel,
            npc.Stress / 100f,
            npc.Energy / 100f,
            Math.Clamp(colleagues / 10f, 0f, 1f),
            Math.Clamp(socialAccess + memorySignal * 0.25f, 0f, 1f),
            npc.RespondsToCalls ? 1f : 0f,
            clock.MinuteOfDay / 1440f
        };
        return new(npc.Id, npc.WorkplaceBuildingId, absence?.ResidentId, absence?.Stage, facts, features);
    }
}

public sealed class NpcMlpBrain
{
    private readonly float[,] _hidden =
    {
        { 1.1f, 0.8f, 0.2f, -0.1f, 0.1f, 0.2f, 0.1f, 0.0f },
        { 0.4f, 1.3f, 0.3f, -0.2f, 0.0f, 0.4f, 0.2f, 0.0f },
        { 0.2f, 0.5f, 0.8f, -0.4f, 0.2f, 0.1f, 0.0f, 0.1f },
        { 0.1f, 0.4f, -0.2f, 0.3f, 0.1f, 0.7f, 0.1f, 0.0f }
    };

    private readonly float[,] _output =
    {
        { 0.1f, 0.0f, 0.2f, 0.1f },
        { 0.5f, 0.7f, -0.1f, -0.2f },
        { 0.8f, 0.9f, 0.0f, -0.1f },
        { 0.6f, 0.8f, 0.0f, -0.1f },
        { 0.4f, 0.8f, 0.1f, 0.0f },
        { 0.2f, 0.6f, 0.2f, 0.1f }
    };

    public int Evaluations { get; private set; }
    public int LearningUpdates { get; private set; }

    public NpcMlpBrainState CaptureState()
    {
        return new NpcMlpBrainState(
            Enumerable.Range(0, _hidden.GetLength(0)).Select(row => Enumerable.Range(0, _hidden.GetLength(1)).Select(column => _hidden[row, column]).ToArray()).ToArray(),
            Enumerable.Range(0, _output.GetLength(0)).Select(row => Enumerable.Range(0, _output.GetLength(1)).Select(column => _output[row, column]).ToArray()).ToArray(),
            Evaluations,
            LearningUpdates);
    }

    public void RestoreState(NpcMlpBrainState state)
    {
        if (state.HiddenWeights.Length != _hidden.GetLength(0) || state.HiddenWeights.Any(row => row.Length != _hidden.GetLength(1))) throw new ArgumentException("Dimensions des poids cachés incompatibles.", nameof(state));
        if (state.OutputWeights.Length != _output.GetLength(0) || state.OutputWeights.Any(row => row.Length != _output.GetLength(1))) throw new ArgumentException("Dimensions des poids de sortie incompatibles.", nameof(state));
        for (int row = 0; row < _hidden.GetLength(0); row++)
            for (int column = 0; column < _hidden.GetLength(1); column++) _hidden[row, column] = state.HiddenWeights[row][column];
        for (int row = 0; row < _output.GetLength(0); row++)
            for (int column = 0; column < _output.GetLength(1); column++) _output[row, column] = state.OutputWeights[row][column];
        Evaluations = state.Evaluations;
        LearningUpdates = state.LearningUpdates;
    }

    public NpcInference Infer(NpcPerception perception)
    {
        Evaluations++;
        float[] hidden = new float[_hidden.GetLength(0)];
        for (int h = 0; h < hidden.Length; h++)
        {
            for (int input = 0; input < perception.Features.Count; input++) hidden[h] += perception.Features[input] * _hidden[h, input];
            hidden[h] = MathF.Tanh(hidden[h]);
        }

        float anomaly = Sigmoid(perception.Features[0] * 3f + perception.Features[1] * 1.5f + hidden[0] * 0.8f - 1.8f);
        float error = Sigmoid(perception.Features[0] * 1.5f + hidden[2] * 1.2f - 1.1f);
        float concern = Sigmoid(perception.Features[0] * 2.5f + perception.Features[1] * 1.5f + hidden[1] * 0.8f - 1.5f);
        float[] logits = new float[_output.GetLength(0)];
        for (int intent = 0; intent < logits.Length; intent++)
            for (int h = 0; h < hidden.Length; h++) logits[intent] += _output[intent, h] * hidden[h];
        // Les poids initiaux donnent au cerveau une progression naturelle :
        // observer, tenter de joindre, puis escalader lorsque l'absence dure.
        float absenceProgress = perception.Features[1];
        logits[(int)NpcIntent.AttemptContact] += MathF.Max(0f, 0.45f - absenceProgress) * 3f;
        logits[(int)NpcIntent.ContactHousehold] += MathF.Max(0f, 1f - MathF.Abs(absenceProgress - 0.5f) * 5f) * 2f;
        logits[(int)NpcIntent.NotifySupervisor] += MathF.Max(0f, absenceProgress - 0.55f) * 3f;
        logits[(int)NpcIntent.RequestWelfareCheck] += MathF.Max(0f, absenceProgress - 0.7f) * 6f;
        float[] probabilities = Softmax(logits);
        NpcIntent selected = (NpcIntent)Array.IndexOf(probabilities, probabilities.Max());
        return new(selected, anomaly, error, concern, probabilities.Max(), Enum.GetValues<NpcIntent>().ToDictionary(intent => intent, intent => probabilities[(int)intent]));
    }

    public void Learn(NpcPerception perception, NpcInference inference, float reward)
    {
        float update = Math.Clamp(reward, -1f, 1f) * 0.01f;
        for (int h = 0; h < _hidden.GetLength(0); h++)
            for (int input = 0; input < perception.Features.Count; input++) _hidden[h, input] += update * perception.Features[input];
        LearningUpdates++;
    }

    private static float Sigmoid(float value) => 1f / (1f + MathF.Exp(-value));

    private static float[] Softmax(float[] values)
    {
        float maximum = values.Max();
        float[] exponentials = values.Select(value => MathF.Exp(value - maximum)).ToArray();
        float total = exponentials.Sum();
        return exponentials.Select(value => value / total).ToArray();
    }
}

public sealed record NpcMlpBrainState(float[][] HiddenWeights, float[][] OutputWeights, int Evaluations, int LearningUpdates);

public sealed class NpcCognitionEngine
{
    private readonly NpcPerceptionReader _reader = new();
    private readonly NpcMlpBrain _brain = new();
    private readonly WorldActionPipeline _actionPipeline;
    private long _sequence;
    private readonly Dictionary<string, int> _lastThinkMinute = new(StringComparer.Ordinal);

    public NpcCognitionEngine(WorldActionPipeline? actionPipeline = null)
    {
        _actionPipeline = actionPipeline ?? new WorldActionPipeline();
    }

    public NpcMlpBrain Brain => _brain;
    public WorldActionPipeline ActionPipeline => _actionPipeline;
    public List<CognitiveAction> Actions { get; } = new();
    public IReadOnlyDictionary<string, int> LastThinkMinutes => _lastThinkMinute;
    public long EventSequence => _sequence;

    public IReadOnlyList<CognitiveAction> Tick(CityWorld city, WorldClock clock, AbsenceResponseSystem absences, PublicSafetySystem safety, NpcKnowledgeSystem? knowledge = null)
    {
        List<CognitiveAction> actions = new();
        foreach (Resident npc in city.Residents.Values)
        {
            if (npc.WorkplaceBuildingId is null || npc.Incapacitated || npc.Handcuffed || npc.AwayFromCity) continue;
            if (_lastThinkMinute.TryGetValue(npc.Id, out int last) && clock.TotalMinutes - last < 5) continue;
            _lastThinkMinute[npc.Id] = clock.TotalMinutes;
            NpcPerception perception = _reader.Read(city, clock, npc, absences, knowledge);
            if (perception.ObservedAbsenceStage is AbsenceResponseStage.PoliceRequested or AbsenceResponseStage.Resolved or AbsenceResponseStage.Closed) continue;
            NpcInference inference = _brain.Infer(perception);
            if (perception.ObservedTargetId is null && inference.AnomalyProbability < 0.55f) continue;
            CognitiveAction? action = Execute(npc, perception, inference, city, clock, absences);
            if (action is not null)
            {
                actions.Add(action);
                Actions.Add(action);
            }
        }
        return actions;
    }

    public void Restore(IEnumerable<CognitiveAction> actions, IReadOnlyDictionary<string, int> lastThinkMinutes, long eventSequence)
    {
        Actions.Clear();
        Actions.AddRange(actions);
        _lastThinkMinute.Clear();
        foreach (KeyValuePair<string, int> item in lastThinkMinutes) _lastThinkMinute[item.Key] = item.Value;
        _sequence = eventSequence;
    }

    private CognitiveAction? Execute(Resident npc, NpcPerception perception, NpcInference inference, CityWorld city, WorldClock clock, AbsenceResponseSystem absences)
    {
        string target = perception.ObservedTargetId ?? perception.WorkplaceId ?? npc.CurrentLocationId ?? npc.Id;
        string description = inference.Intent switch
        {
            NpcIntent.AttemptContact => $"{npc.Name} tente de contacter {target} après une anomalie perçue.",
            NpcIntent.ContactHousehold => $"{npc.Name} contacte le domicile de {target} après une tentative restée sans réponse.",
            NpcIntent.NotifySupervisor => $"{npc.Name} transmet une inquiétude à la hiérarchie concernant {target}.",
            NpcIntent.RequestWelfareCheck => $"{npc.Name} estime nécessaire une vérification de sécurité concernant {target}.",
            NpcIntent.ObserveAnomaly => $"{npc.Name} observe une anomalie concernant {target}.",
            _ => $"{npc.Name} poursuit sa routine malgré les données observées."
        };
        int createdAt = clock.TotalMinutes;
        WorldEvent? cause = perception.ObservedTargetId is null
            ? null
            : absences.Events.LastOrDefault(worldEvent => worldEvent.TargetNpcId == perception.ObservedTargetId);
        WorldActionProposal proposal = new(
            "npc.intent",
            $"npc_intent_{inference.Intent}",
            npc.Id,
            perception.ObservedTargetId,
            npc.CurrentLocationId,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["intent"] = inference.Intent.ToString(),
                ["target"] = perception.ObservedTargetId ?? string.Empty
            },
            inference.Confidence,
            createdAt,
            createdAt,
            string.Join('|', perception.NpcId, createdAt, perception.Facts.OrderBy(item => item, StringComparer.Ordinal)),
            description,
            false,
            cause?.EventId,
            cause?.CausalChainId);
        WorldActionExecution execution = _actionPipeline.Submit(city, clock, proposal, ++_sequence);
        if (!execution.Accepted || execution.Event is null) return null;
        return new(npc.Id, inference.Intent, perception.ObservedTargetId, inference, execution.Event);
    }
}
