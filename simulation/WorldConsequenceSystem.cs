namespace CrimeTime.Simulation;

/// <summary>
/// Applies the state effects emitted by the causal event system. The causal
/// system decides when a consequence exists; this system is responsible for
/// changing the world exactly once and recording that change.
/// </summary>
public sealed class WorldConsequenceSystem
{
    private readonly IReadOnlyList<IWorldActionRule> _actionRules = new[]
    {
        (IWorldActionRule)new NpcAbsenceActionRule(),
        (IWorldActionRule)new TransitionWorldActionRule(),
        (IWorldActionRule)new NpcReactionWorldRule()
    };
    private readonly HashSet<string> _appliedEventKeys = new(StringComparer.Ordinal);
    private long _eventSequence;

    public List<WorldEvent> Events { get; } = new();
    public IReadOnlyCollection<string> AppliedEventKeys => _appliedEventKeys;
    public long EventSequence => _eventSequence;

    public IReadOnlyList<WorldEvent> Apply(CityWorld city, PublicSafetySystem safety, WorldEvent worldEvent, int now)
        => Apply(city, safety, null, worldEvent, now, null);

    public IReadOnlyList<WorldEvent> Apply(CityWorld city, PublicSafetySystem safety, PoliceTrackingSystem? tracking, WorldEvent worldEvent, int now)
        => Apply(city, safety, tracking, worldEvent, now, null);

    public IReadOnlyList<WorldEvent> Apply(
        CityWorld city,
        PublicSafetySystem safety,
        PoliceTrackingSystem? tracking,
        WorldEvent worldEvent,
        int now,
        AbsenceResponseSystem? absences)
    {
        string eventKey = string.IsNullOrWhiteSpace(worldEvent.EventId)
            ? $"{worldEvent.Day}:{worldEvent.MinuteOfDay}:{worldEvent.Type}:{worldEvent.SourceNpcId}:{worldEvent.TargetNpcId}:{worldEvent.LocationId}:{worldEvent.Description}"
            : worldEvent.EventId;
        if (!_appliedEventKeys.Add(eventKey)) return Array.Empty<WorldEvent>();

        worldEvent = WorldActionCompatibility.Normalize(worldEvent);
        List<WorldEvent> applied = new();
        IWorldActionRule? actionRule = _actionRules.FirstOrDefault(rule => rule.Handles(worldEvent));
        if (actionRule is not null)
        {
            WorldRuleEvaluation evaluation = actionRule.Evaluate(new WorldRuleContext(city, absences, safety, tracking, now), worldEvent);
            if (!evaluation.Accepted)
            {
                applied.Add(Record(now, "action_refused", "world-rules", worldEvent.SourceNpcId,
                    $"L'intention {worldEvent.Type} est refusée : {evaluation.Explanation}", worldEvent.LocationId, worldEvent));
            }
            else
            {
                foreach (WorldEffect effect in evaluation.Effects)
                    applied.AddRange(ApplyEffect(city, safety, tracking, effect, worldEvent, now, absences));
            }
            Events.AddRange(applied);
            return applied;
        }

        switch (worldEvent.Type)
        {
            case "economic_stress":
                if (TryResident(city, worldEvent.TargetNpcId ?? worldEvent.SourceNpcId, out Resident stressed))
                {
                    int increase = Math.Max(1, (int)MathF.Round(12f * Math.Clamp(stressed.Behavior.StressSensitivity, 0f, 1f)));
                    stressed.Stress = Math.Clamp(stressed.Stress + increase, 0, 100);
                    stressed.Adaptation.RecordDisruption(now, "conséquence économique d'une pénurie");
                    applied.Add(Record(now, "state_economic_stress_applied", "world-consequences", stressed.Id,
                        $"Le stress de {stressed.Name} augmente de {increase} après une pénurie persistante.", stressed.CurrentLocationId, worldEvent));
                }
                break;

            case "rent_notice_due":
                if (TryResident(city, worldEvent.TargetNpcId ?? worldEvent.SourceNpcId, out Resident tenant))
                {
                    tenant.Stress = Math.Clamp(tenant.Stress + 8, 0, 100);
                    tenant.Adaptation.RecordPlanAdjustment(now, "avis de loyer");
                    applied.Add(Record(now, "state_rent_notice_applied", "world-consequences", tenant.Id,
                        $"Un avis de loyer est désormais dû pour {tenant.Name}.", tenant.HomeBuildingId, worldEvent));
                }
                break;

            case "emergency_dispatch_requested":
                string incidentLocation = string.IsNullOrWhiteSpace(worldEvent.LocationId) ? "public-road" : worldEvent.LocationId;
                SecurityIncident incident = safety.ReportWelfareConcern(worldEvent.SourceNpcId, incidentLocation, now % 1440,
                    "Dispatch d'urgence produit par une conséquence causale.", worldEvent.EventId, worldEvent.CausalChainId);
                applied.Add(Record(now, "state_emergency_dispatch_created", "world-consequences", incident.Id,
                    $"Une intervention d'urgence est créée pour {incidentLocation}.", incidentLocation, worldEvent));
                break;

            case "victim_alerted":
                if (TryResident(city, worldEvent.TargetNpcId ?? worldEvent.SourceNpcId, out Resident alerted))
                {
                    alerted.Suspicion = Math.Clamp(alerted.Suspicion + 15, 0, 100);
                    alerted.Stress = Math.Clamp(alerted.Stress + 5, 0, 100);
                    applied.Add(Record(now, "state_vigilance_increased", "world-consequences", alerted.Id,
                        $"{alerted.Name} devient plus vigilant après une tentative de vol.", alerted.CurrentLocationId, worldEvent));
                }
                break;

            case "territory_heat_increased":
                CrimePoint? point = city.CrimePoints.Values
                    .Where(item => item.Active && (item.BuildingId == worldEvent.LocationId || item.SellerIds.Contains(worldEvent.TargetNpcId ?? string.Empty)))
                    .OrderBy(item => item.Id, StringComparer.Ordinal)
                    .FirstOrDefault();
                if (point is not null)
                {
                    point.Heat = Math.Clamp(point.Heat + 0.15f, 0f, 1f);
                    applied.Add(Record(now, "state_territory_heat_applied", "world-consequences", point.Id,
                        $"La chaleur du point criminel {point.Id} augmente après une attaque territoriale.", point.BuildingId, worldEvent));
                }
                break;

        }

        Events.AddRange(applied);
        return applied;
    }

    private IReadOnlyList<WorldEvent> ApplyEffect(
        CityWorld city,
        PublicSafetySystem safety,
        PoliceTrackingSystem? tracking,
        WorldEffect effect,
        WorldEvent parent,
        int now,
        AbsenceResponseSystem? absences)
    {
        if (effect.Type == "reaction_route_avoidance")
        {
            if (!city.Residents.TryGetValue(effect.SourceNpcId, out Resident? fleeing)) return Array.Empty<WorldEvent>();
            fleeing.Stress = Math.Clamp(fleeing.Stress + 3, 0, 100);
            if (!string.IsNullOrWhiteSpace(effect.LocationId))
                fleeing.AvoidedLocationsUntil[effect.LocationId] = Math.Max(fleeing.AvoidedLocationsUntil.GetValueOrDefault(effect.LocationId), now + 120);
            fleeing.Adaptation.RecordPlanAdjustment(now, "réaction de retrait face à un danger");
            return new[]
            {
                Record(now, "state_route_avoidance_applied", "world-effects", fleeing.Id,
                    $"{fleeing.Name} adapte son plan pour éviter la zone perçue comme dangereuse.", effect.LocationId, parent)
            };
        }
        if (effect.Type == "reaction_self_protection")
        {
            if (!city.Residents.TryGetValue(effect.SourceNpcId, out Resident? protecting)) return Array.Empty<WorldEvent>();
            protecting.Suspicion = Math.Clamp(protecting.Suspicion + 5, 0, 100);
            protecting.Adaptation.RecordPlanAdjustment(now, "protection personnelle");
            return new[]
            {
                Record(now, "state_self_protection_applied", "world-effects", protecting.Id,
                    $"{protecting.Name} renforce sa vigilance après une menace directe.", protecting.CurrentLocationId, parent)
            };
        }
        if (effect.Type == "reaction_authority_report")
        {
            string reportLocation = string.IsNullOrWhiteSpace(effect.LocationId) ? "public-road" : effect.LocationId;
            bool alreadyReported = safety.Incidents.Any(item => item.BuildingId == reportLocation && now - item.ReportedMinute is >= 0 and < 10);
            if (alreadyReported) return Array.Empty<WorldEvent>();
            SecurityIncident reported = safety.ReportWelfareConcern(effect.SourceNpcId, reportLocation, now % 1440,
                "Un PNJ signale une menace perçue.", parent.EventId, parent.CausalChainId);
            return new[]
            {
                Record(now, "state_authority_reported", "world-effects", reported.Id,
                    $"Un signalement de PNJ est enregistré pour {reportLocation}.", reportLocation, parent)
            };
        }
        if (effect.Type == "reaction_investigation")
        {
            string subjectId = parent.TargetNpcId ?? parent.SourceNpcId;
            string investigationLocation = string.IsNullOrWhiteSpace(effect.LocationId) ? "unknown" : effect.LocationId;
            tracking?.Report(subjectId, investigationLocation, now, effect.SourceNpcId, 0.75f);
            return new[]
            {
                Record(now, "state_investigation_started", "world-effects", subjectId,
                    $"Une enquête commence sur {subjectId} près de {investigationLocation}.", investigationLocation, parent)
            };
        }
        if (effect.Type == "reaction_seek_help")
        {
            if (!city.Residents.TryGetValue(effect.SourceNpcId, out Resident? asking)) return Array.Empty<WorldEvent>();
            asking.Stress = Math.Clamp(asking.Stress - 2, 0, 100);
            return new[]
            {
                Record(now, "state_help_requested", "world-effects", asking.Id,
                    $"{asking.Name} demande de l'aide et réduit momentanément son sentiment d'isolement.", asking.CurrentLocationId, parent)
            };
        }
        if (effect.Type == "move_resident")
        {
            if (effect.SourceNpcId is null || effect.TargetNpcId is null
                || !city.Residents.TryGetValue(effect.SourceNpcId, out Resident? resident)
                || !city.Buildings.ContainsKey(effect.TargetNpcId)
                || resident.Incapacitated || resident.Handcuffed || resident.AwayFromCity)
            {
                return new[]
                {
                    Record(now, "action_refused", "world-rules", effect.SourceNpcId,
                        "Le déplacement n'est plus possible au moment de l'application.", effect.LocationId, parent)
                };
            }

            resident.CurrentLocationId = effect.TargetNpcId;
            resident.LocationManualOverride = false;
            return new[]
            {
                Record(now, "state_resident_moved", "world-effects", resident.Id,
                    effect.Description, effect.TargetNpcId, parent)
            };
        }
        if (effect.Type != "advance_absence_response" || absences is null || effect.TargetNpcId is null)
            return Array.Empty<WorldEvent>();
        if (absences.Cases.Values.FirstOrDefault(item => item.ResidentId == effect.TargetNpcId) is not AbsenceCase absence
            || !effect.Parameters.TryGetValue("required-stage", out string? requiredValue)
            || !effect.Parameters.TryGetValue("next-stage", out string? nextValue)
            || !Enum.TryParse(requiredValue, true, out AbsenceResponseStage requiredStage)
            || !Enum.TryParse(nextValue, true, out AbsenceResponseStage nextStage)
            || absence.Stage != requiredStage)
        {
            return new[]
            {
                Record(now, "action_refused", "world-rules", effect.SourceNpcId,
                    "L'état du monde a changé avant l'application de l'effet.", effect.LocationId, parent)
            };
        }

        absence.Stage = nextStage;
        if (effect.Parameters.TryGetValue("intent", out string? intentValue)
            && Enum.TryParse(intentValue, true, out NpcIntent intent)
            && intent == NpcIntent.AttemptContact)
        {
            absence.LastCallerId = effect.SourceNpcId;
            if (city.Residents.TryGetValue(absence.ResidentId, out Resident? target) && target.RespondsToCalls)
                absence.Stage = AbsenceResponseStage.Resolved;
        }
        if (effect.Parameters.TryGetValue("intent", out intentValue)
            && Enum.TryParse(intentValue, true, out intent)
            && intent == NpcIntent.RequestWelfareCheck)
        {
            absence.PoliceIncident ??= safety.ReportWelfareConcern(absence.Id, absence.WorkplaceId, now % 1440,
                $"Vérification demandée par {effect.SourceNpcId}.", parent.EventId, parent.CausalChainId);
        }

        string stateType = absence.Stage == AbsenceResponseStage.Resolved
            ? "state_absence_resolved"
            : "state_absence_response_applied";
        return new[]
        {
            Record(now, stateType, "world-effects", absence.ResidentId,
                $"La règle du monde fait progresser l'absence de {absence.ResidentId} vers {absence.Stage}.", absence.WorkplaceId, parent)
        };
    }

    public void Restore(IEnumerable<WorldEvent> events, IEnumerable<string> appliedEventKeys, long eventSequence)
    {
        Events.Clear();
        Events.AddRange(events);
        _appliedEventKeys.Clear();
        foreach (string key in appliedEventKeys) _appliedEventKeys.Add(key);
        _eventSequence = eventSequence;
    }

    private WorldEvent Record(int now, string type, string sourceId, string? targetId, string description, string? locationId, WorldEvent parent)
        => new(++_eventSequence, now / 1440 + 1, now % 1440, type, sourceId, targetId, description, false)
        {
            LocationId = locationId,
            ParentEventId = string.IsNullOrWhiteSpace(parent.EventId) ? null : parent.EventId,
            CausalChainId = parent.CausalChainId
        };

    private static bool TryResident(CityWorld city, string? id, out Resident resident)
    {
        if (id is not null && city.Residents.TryGetValue(id, out resident!)) return true;
        resident = null!;
        return false;
    }
}
