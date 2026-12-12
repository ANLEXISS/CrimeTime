namespace CrimeTime.Simulation;

public sealed record SocialImpactRule(
    string EventType,
    int TargetOpinionDelta,
    int TargetTrustDelta,
    int TargetRespectDelta,
    int TargetFearDelta,
    int SourceOpinionDelta,
    int SourceTrustDelta,
    int SourceRespectDelta,
    int SourceFearDelta);

public sealed record SocialChange(
    string RelationId,
    string EventType,
    string SourceResidentId,
    string TargetResidentId,
    int OpinionBefore,
    int OpinionAfter,
    int TrustBefore,
    int TrustAfter,
    int RespectBefore,
    int RespectAfter,
    int FearBefore,
    int FearAfter,
    string Reason);

/// <summary>
/// Applies social consequences from world events. Game systems only publish
/// facts; they do not edit opinions directly. This keeps the same mechanism
/// usable for work, family, crime, commerce and emergency situations.
/// </summary>
public sealed class SocialSimulation
{
    private readonly Dictionary<string, SocialImpactRule> _rules = new(StringComparer.Ordinal)
    {
        ["npc_intent_AttemptContact"] = new("npc_intent_AttemptContact", 4, 3, 1, 0, 2, 1, 0, 0),
        ["npc_intent_ContactHousehold"] = new("npc_intent_ContactHousehold", 6, 5, 1, 0, 2, 2, 0, 0),
        ["npc_intent_NotifySupervisor"] = new("npc_intent_NotifySupervisor", -12, -8, 1, 0, 1, 1, 2, 0),
        ["npc_intent_RequestWelfareCheck"] = new("npc_intent_RequestWelfareCheck", -8, -3, 2, 0, 2, 1, 2, 0),
        ["social_help"] = new("social_help", 8, 10, 4, -2, 6, 8, 3, -1),
        ["social_betrayal"] = new("social_betrayal", -20, -25, -5, 0, -8, -10, -2, 0),
        ["social_threat"] = new("social_threat", -12, -15, -2, 18, -6, -8, -1, 8),
        ["social_apology"] = new("social_apology", 10, 12, 2, -2, 8, 10, 2, -1)
    };

    private long _eventSequence;

    public List<WorldEvent> Events { get; } = new();
    public IReadOnlyDictionary<string, SocialImpactRule> Rules => _rules;
    public long EventSequence => _eventSequence;

    public IReadOnlyList<SocialChange> ApplyEvent(CityWorld city, WorldEvent worldEvent, int now)
    {
        if (worldEvent.Type == "social_opinion_changed") return Array.Empty<SocialChange>();
        if (worldEvent.TargetNpcId is null
            || !city.Residents.ContainsKey(worldEvent.SourceNpcId)
            || !city.Residents.ContainsKey(worldEvent.TargetNpcId)
            || worldEvent.SourceNpcId == worldEvent.TargetNpcId) return Array.Empty<SocialChange>();

        SocialImpactRule? rule = ResolveRule(worldEvent.Type);
        if (rule is null) return Array.Empty<SocialChange>();

        SocialRelationState targetView = city.EnsureSocialRelation(worldEvent.TargetNpcId, worldEvent.SourceNpcId);
        SocialRelationState sourceView = city.EnsureSocialRelation(worldEvent.SourceNpcId, worldEvent.TargetNpcId);
        List<SocialChange> changes = new();
        changes.Add(ApplyOne(targetView, worldEvent, now, rule.TargetOpinionDelta, rule.TargetTrustDelta, rule.TargetRespectDelta, rule.TargetFearDelta,
            $"{worldEvent.Type}: opinion de {worldEvent.TargetNpcId} envers {worldEvent.SourceNpcId}"));
        changes.Add(ApplyOne(sourceView, worldEvent, now, rule.SourceOpinionDelta, rule.SourceTrustDelta, rule.SourceRespectDelta, rule.SourceFearDelta,
            $"{worldEvent.Type}: opinion de {worldEvent.SourceNpcId} envers {worldEvent.TargetNpcId}"));
        return changes;
    }

    public bool SetRelation(CityWorld city, string sourceResidentId, string targetResidentId, string property, int value, int now, out string message)
    {
        message = string.Empty;
        if (!city.Residents.ContainsKey(sourceResidentId) || !city.Residents.ContainsKey(targetResidentId))
        {
            message = "PNJ source ou cible inconnu.";
            return false;
        }
        if (sourceResidentId == targetResidentId)
        {
            message = "Une relation sociale doit relier deux PNJ différents.";
            return false;
        }
        SocialRelationState relation = city.EnsureSocialRelation(sourceResidentId, targetResidentId);
        int opinion = relation.Opinion;
        int trust = relation.Trust;
        int respect = relation.Respect;
        int fear = relation.Fear;
        switch (property.ToLowerInvariant())
        {
            case "opinion": opinion = Math.Clamp(value, -100, 100); break;
            case "trust": trust = Math.Clamp(value, -100, 100); break;
            case "respect": respect = Math.Clamp(value, -100, 100); break;
            case "fear": fear = Math.Clamp(value, -100, 100); break;
            default:
                message = $"État social inconnu : {property}.";
                return false;
        }
        relation.Restore(opinion, trust, respect, fear, relation.InteractionCount, now);
        message = $"Relation {sourceResidentId} -> {targetResidentId} : opinion={relation.Opinion}, confiance={relation.Trust}, respect={relation.Respect}, peur={relation.Fear}.";
        return true;
    }

    public void Restore(IEnumerable<WorldEvent> events, long eventSequence)
    {
        Events.Clear();
        Events.AddRange(events);
        _eventSequence = eventSequence;
    }

    private SocialChange ApplyOne(SocialRelationState relation, WorldEvent worldEvent, int now, int opinionDelta, int trustDelta, int respectDelta, int fearDelta, string reason)
    {
        int opinionBefore = relation.Opinion;
        int trustBefore = relation.Trust;
        int respectBefore = relation.Respect;
        int fearBefore = relation.Fear;
        relation.Apply(opinionDelta, trustDelta, respectDelta, fearDelta, now);
        SocialChange change = new(relation.Id, worldEvent.Type, relation.SourceResidentId, relation.TargetResidentId,
            opinionBefore, relation.Opinion, trustBefore, relation.Trust, respectBefore, relation.Respect,
            fearBefore, relation.Fear, reason);
        Events.Add(new WorldEvent(++_eventSequence, worldEvent.Day, worldEvent.MinuteOfDay, "social_opinion_changed",
            relation.SourceResidentId, relation.TargetResidentId,
            $"{relation.SourceResidentId} voit désormais {relation.TargetResidentId} avec opinion={relation.Opinion}, confiance={relation.Trust}, respect={relation.Respect}, peur={relation.Fear} ({reason}).", false)
        {
            ParentEventId = worldEvent.EventId,
            CausalChainId = worldEvent.CausalChainId
        });
        return change;
    }

    private SocialImpactRule? ResolveRule(string eventType)
    {
        if (_rules.TryGetValue(eventType, out SocialImpactRule? exact)) return exact;
        if (eventType.Contains("report", StringComparison.OrdinalIgnoreCase)
            || eventType.Contains("notify", StringComparison.OrdinalIgnoreCase)
            || eventType.Contains("request", StringComparison.OrdinalIgnoreCase))
            return new SocialImpactRule(eventType, -6, -4, 1, 0, 1, 1, 1, 0);
        if (eventType.Contains("help", StringComparison.OrdinalIgnoreCase)
            || eventType.Contains("support", StringComparison.OrdinalIgnoreCase)
            || eventType.Contains("contact", StringComparison.OrdinalIgnoreCase))
            return new SocialImpactRule(eventType, 5, 5, 1, 0, 3, 3, 1, 0);
        if (eventType.Contains("betray", StringComparison.OrdinalIgnoreCase)
            || eventType.Contains("steal", StringComparison.OrdinalIgnoreCase))
            return new SocialImpactRule(eventType, -15, -18, -3, 0, -5, -6, -1, 0);
        return null;
    }
}
