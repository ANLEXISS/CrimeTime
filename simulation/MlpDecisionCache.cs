namespace CrimeTime.Simulation;

public sealed class MlpDecisionCache
{
    private readonly Dictionary<string, DecisionResult> _entries = new(StringComparer.Ordinal);
    public int Hits { get; private set; }
    public int Misses { get; private set; }

    public DecisionResult? TryGet(SharedDecisionContext context, int now)
    {
        if (_entries.TryGetValue(context.Signature, out DecisionResult? result) && result.ValidUntilMinute >= now && context.AvailableActions.Contains(result.Action.Kind))
        {
            Hits++;
            return result;
        }
        Misses++;
        _entries.Remove(context.Signature);
        return null;
    }

    public void Store(DecisionResult result) => _entries[result.ContextSignature] = result;

    public void Invalidate(Func<DecisionResult, bool> predicate)
    {
        foreach (string key in _entries.Where(pair => predicate(pair.Value)).Select(pair => pair.Key).ToArray()) _entries.Remove(key);
    }
}
