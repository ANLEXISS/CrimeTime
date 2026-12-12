namespace CrimeTime.Simulation;

/// <summary>
/// Compact sample used for one model update. Raw samples are short-lived.
/// </summary>
public sealed record MlpExperience(
    long Id,
    string ModelId,
    int CreatedAtMinute,
    float[] Features,
    int ActionIndex,
    float Reward);

/// <summary>
/// Aggregate kept after samples have been applied to a model. It is an audit
/// summary, not a replacement for facts or causal world events.
/// </summary>
public sealed record MlpTrainingArchiveBucket(
    string ModelId,
    int ActionIndex,
    long SampleCount,
    long PositiveSamples,
    long NegativeSamples,
    double RewardSum,
    float[] MeanFeatures,
    int LastMinute);

public sealed record MlpTrainingBufferState(
    string ModelId,
    int FeatureCount,
    int MaxPending,
    long NextExperienceId,
    long RecordedCount,
    long TrainedCount,
    MlpTrainingArchiveBucket[] Archives,
    MlpExperience[] Pending);

/// <summary>
/// Bounded replay buffer. Once a sample is trained, only an aggregate bucket
/// remains, which prevents the learning history from growing indefinitely.
/// </summary>
public sealed class MlpTrainingBuffer
{
    private readonly Queue<MlpExperience> _pending = new();
    private readonly Dictionary<(string ModelId, int ActionIndex), MlpTrainingArchiveBucket> _archives = new();
    private long _nextExperienceId;

    public MlpTrainingBuffer(string modelId, int featureCount, int maxPending = 256)
    {
        if (string.IsNullOrWhiteSpace(modelId)) throw new ArgumentException("L'identifiant du modèle est vide.", nameof(modelId));
        if (featureCount <= 0) throw new ArgumentOutOfRangeException(nameof(featureCount));
        if (maxPending <= 0) throw new ArgumentOutOfRangeException(nameof(maxPending));
        ModelId = modelId;
        FeatureCount = featureCount;
        MaxPending = maxPending;
    }

    public string ModelId { get; }
    public int FeatureCount { get; }
    public int MaxPending { get; }
    public long RecordedCount { get; private set; }
    public long TrainedCount { get; private set; }
    public int PendingCount => _pending.Count;
    public long ArchivedCount => _archives.Values.Sum(item => item.SampleCount);
    public IReadOnlyCollection<MlpTrainingArchiveBucket> Archives => _archives.Values;

    public void Record(int createdAtMinute, IReadOnlyList<float> features, int actionIndex, float reward)
    {
        Validate(features, reward);
        _pending.Enqueue(new MlpExperience(++_nextExperienceId, ModelId, createdAtMinute, features.ToArray(), actionIndex, Math.Clamp(reward, -1f, 1f)));
        RecordedCount++;
        while (_pending.Count > MaxPending)
            _pending.Dequeue();
    }

    public int TrainPending(int maxBatch, Action<IReadOnlyList<float>, int, float> trainer)
    {
        if (maxBatch <= 0) throw new ArgumentOutOfRangeException(nameof(maxBatch));
        ArgumentNullException.ThrowIfNull(trainer);
        int trained = 0;
        while (trained < maxBatch && _pending.Count > 0)
        {
            MlpExperience experience = _pending.Dequeue();
            trainer(experience.Features, experience.ActionIndex, experience.Reward);
            Archive(experience);
            TrainedCount++;
            trained++;
        }
        return trained;
    }

    public int RecordAndTrain(int createdAtMinute, IReadOnlyList<float> features, int actionIndex, float reward, Action<IReadOnlyList<float>, int, float> trainer)
    {
        Record(createdAtMinute, features, actionIndex, reward);
        return TrainPending(1, trainer);
    }

    public MlpTrainingBufferState CaptureState()
        => new(
            ModelId,
            FeatureCount,
            MaxPending,
            _nextExperienceId,
            RecordedCount,
            TrainedCount,
            _archives.Values.Select(Clone).ToArray(),
            _pending.Select(item => item with { Features = item.Features.ToArray() }).ToArray());

    public void RestoreState(MlpTrainingBufferState state)
    {
        if (!string.Equals(state.ModelId, ModelId, StringComparison.Ordinal) || state.FeatureCount != FeatureCount)
            throw new ArgumentException("L'état d'apprentissage ne correspond pas au modèle.", nameof(state));
        _pending.Clear();
        _archives.Clear();
        foreach (MlpExperience experience in state.Pending ?? Array.Empty<MlpExperience>())
        {
            Validate(experience.Features, experience.Reward);
            if (experience.Features.Length != FeatureCount) throw new ArgumentException("Dimension d'expérience incompatible.", nameof(state));
            _pending.Enqueue(experience with { Features = experience.Features.ToArray() });
        }
        foreach (MlpTrainingArchiveBucket archive in state.Archives ?? Array.Empty<MlpTrainingArchiveBucket>())
        {
            if (archive.MeanFeatures.Length != FeatureCount) throw new ArgumentException("Dimension d'archive incompatible.", nameof(state));
            _archives[(archive.ModelId, archive.ActionIndex)] = Clone(archive);
        }
        _nextExperienceId = state.NextExperienceId;
        RecordedCount = state.RecordedCount;
        TrainedCount = state.TrainedCount;
    }

    private void Archive(MlpExperience experience)
    {
        var key = (experience.ModelId, experience.ActionIndex);
        if (!_archives.TryGetValue(key, out MlpTrainingArchiveBucket? bucket))
        {
            bucket = new MlpTrainingArchiveBucket(
                experience.ModelId,
                experience.ActionIndex,
                0,
                0,
                0,
                0,
                new float[FeatureCount],
                experience.CreatedAtMinute);
        }

        long count = bucket.SampleCount + 1;
        float[] mean = bucket.MeanFeatures.ToArray();
        for (int index = 0; index < mean.Length; index++)
            mean[index] += (experience.Features[index] - mean[index]) / count;
        _archives[key] = bucket with
        {
            SampleCount = count,
            PositiveSamples = bucket.PositiveSamples + (experience.Reward > 0f ? 1 : 0),
            NegativeSamples = bucket.NegativeSamples + (experience.Reward < 0f ? 1 : 0),
            RewardSum = bucket.RewardSum + experience.Reward,
            MeanFeatures = mean,
            LastMinute = Math.Max(bucket.LastMinute, experience.CreatedAtMinute)
        };
    }

    private void Validate(IReadOnlyList<float> features, float reward)
    {
        if (features.Count != FeatureCount) throw new ArgumentException($"Le modèle {ModelId} attend {FeatureCount} caractéristiques.", nameof(features));
        if (features.Any(value => float.IsNaN(value) || float.IsInfinity(value))) throw new ArgumentException("Une caractéristique n'est pas finie.", nameof(features));
        if (float.IsNaN(reward) || float.IsInfinity(reward)) throw new ArgumentException("La récompense n'est pas finie.", nameof(reward));
    }

    private static MlpTrainingArchiveBucket Clone(MlpTrainingArchiveBucket archive)
        => archive with { MeanFeatures = archive.MeanFeatures.ToArray() };
}
