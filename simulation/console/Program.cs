using CrimeTime.Simulation;

if (args.Length > 0 && args[0].Equals("run-world", StringComparison.OrdinalIgnoreCase))
{
    int minutes = args.Length > 1 ? int.Parse(args[1]) : 24 * 60;
    int reportEvery = args.Length > 2 ? int.Parse(args[2]) : 60;
    int seed = args.Length > 3 ? int.Parse(args[3]) : 1337;
    var autonomousRunner = new WorldAutonomousRunner(seed);
    Console.WriteLine($"CrimeTime — exécution autonome | durée={minutes} min | rapport toutes les {reportEvery} min | graine={seed}");
    foreach (string report in autonomousRunner.RunFormatted(minutes, reportEvery)) Console.WriteLine(report);
    return;
}

if (args.Length > 0 && args[0].Equals("run-world-log", StringComparison.OrdinalIgnoreCase))
{
    int minutes = args.Length > 1 ? int.Parse(args[1]) : 7 * 24 * 60;
    string path = args.Length > 2 ? args[2] : "logs/world-7days.jsonl";
    int reportEvery = args.Length > 3 ? int.Parse(args[3]) : 60;
    int seed = args.Length > 4 ? int.Parse(args[4]) : 1337;
    var autonomousRunner = new WorldAutonomousRunner(seed);
    WorldTraceResult result = WorldSimulationTrace.RunAndWrite(autonomousRunner, minutes, path, reportEvery);
    Console.WriteLine($"Journal autonome écrit : {result.Path}");
    Console.WriteLine($"Lignes={result.Lines} | événements={result.Events} | ticks={result.Snapshots} | fin={autonomousRunner.Runtime.Clock.FormatTime()}");
    return;
}

var runtime = new CitySimulationRuntime();
Console.WriteLine("CrimeTime — console de simulation");
Console.WriteLine($"Horloge initiale : {runtime.Clock.FormatTime()}");
Console.WriteLine("Tapez 'help' pour les commandes, 'demo-absence' pour le scénario demandé.");

while (true)
{
    Console.Write($"[{runtime.Clock.FormatTime()}] > ");
    var line = Console.ReadLine();
    if (line is null) break;
    var command = line.Trim();
    if (command.Length == 0) continue;
    try
    {
        if (!Handle(command, runtime)) break;
    }
    catch (Exception exception)
    {
        Console.WriteLine($"Erreur : {exception.Message}");
    }
}

static bool Handle(string line, CitySimulationRuntime runtime)
{
    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    var command = parts[0].ToLowerInvariant();
    switch (command)
    {
        case "quit":
        case "exit":
            return false;
        case "help":
            PrintHelp();
            return true;
        case "advance":
            Require(parts, 2);
            runtime.Advance(int.Parse(parts[1]));
            Console.WriteLine($"Horloge : {runtime.Clock.FormatTime()}");
            return true;
        case "tick":
            var ticks = parts.Length > 1 ? int.Parse(parts[1]) : 1;
            for (var index = 0; index < ticks; index++)
            {
                var actions = runtime.Tick();
                Console.WriteLine($"{runtime.Clock.FormatTime()} | absence={runtime.Absence.Cases.Count} | demandes institutionnelles={runtime.Institutions.Requests.Count(item => item.State is not InstitutionRequestState.Resolved and not InstitutionRequestState.Cancelled)} | décisions={actions.Count}");
                foreach (var action in actions)
                    Console.WriteLine($"  {action.NpcId} -> {action.Intent} | anomalie={action.Inference.AnomalyProbability:0.00} | erreur={action.Inference.ErrorProbability:0.00} | inquiétude={action.Inference.ConcernProbability:0.00} | cible={action.TargetId ?? "-"}");
            }
            return true;
        case "status":
            Console.WriteLine($"{runtime.Clock.FormatTime()} | habitants={runtime.City.Residents.Count} | déviants={runtime.City.Residents.Values.Count(resident => resident.Archetype != NpcArchetype.Civilian)} | cas d'absence={runtime.Absence.Cases.Count} | incidents={runtime.Safety.Incidents.Count} | demandes institutionnelles={runtime.Institutions.Requests.Count} | unités occupées={runtime.Institutions.Units.Count(item => item.IsBusy)} | trajets={runtime.Traffic.Trips.Count} | achats={runtime.Routines.Purchases.Count + runtime.Economy.FoodPurchases.Count} | salaires={runtime.Economy.Events.Count(item => item.Type == "wage_paid")} | loyers={runtime.Economy.Events.Count(item => item.Type == "rent_paid")} | ventes-drogue={runtime.Economy.Events.Count(item => item.Type == "drug_sale")} | pénuries={runtime.Economy.Events.Count(item => item.Type == "food_shortage")} | flux={runtime.Flows.Events.Count} | déviance={runtime.Deviance.Events.Count} | infos vendues={runtime.InformationMarket.Transactions.Count} | réactions={runtime.Reactions.Decisions.Count} | conséquences appliquées={runtime.Consequences.Events.Count} | variabilité={runtime.Variability.Enabled}({runtime.Variability.Seed})");
            Console.WriteLine($"mémoire | actives={runtime.Knowledge.ActiveMemoryCount} | archivées={runtime.Knowledge.ArchivedMemoryCount} | apprentissage={runtime.Reactions.Brain.LearningUpdates} | expériences archivées={runtime.Reactions.Training.ArchivedCount} | segments chauds={runtime.MemorySegments.HotSegmentCount} | froids={runtime.MemorySegments.ColdSegmentCount} | épinglés={runtime.MemorySegments.PinnedSegmentCount} | événements chargés={runtime.MemorySegments.LoadedEventCount} | chaînes causales={runtime.CausalLedger.ChainCount}");
            return true;
        case "variability":
            Require(parts, 2);
            bool variabilityEnabled = parts[1].ToLowerInvariant() switch
            {
                "on" or "true" or "oui" => true,
                "off" or "false" or "non" => false,
                _ => throw new FormatException("Utilisez on ou off.")
            };
            int variabilitySeed = parts.Length > 2 ? int.Parse(parts[2]) : runtime.Variability.Seed;
            runtime.Variability.RestoreConfiguration(variabilitySeed, variabilityEnabled);
            Console.WriteLine($"Variabilité={(variabilityEnabled ? "active" : "inactive")} | graine={variabilitySeed}.");
            return true;
        case "save":
            Require(parts, 2);
            runtime.Save(parts[1]);
            Console.WriteLine($"Sauvegarde écrite : {Path.GetFullPath(parts[1])}");
            return true;
        case "load":
            Require(parts, 2);
            runtime.Load(parts[1]);
            Console.WriteLine($"Sauvegarde chargée : {runtime.Clock.FormatTime()} | événements={runtime.Events.Events.Count} | mémoires={runtime.Knowledge.ForAll().Count()}");
            return true;
        case "routine":
            foreach (var resident in runtime.City.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                var activity = resident.Schedule.Find(runtime.Clock.Weekday, runtime.Clock.MinuteOfDay);
                ScheduleEntry? priorityActivity = runtime.Economy.PriorityActivity(runtime.City, resident, runtime.Clock);
                Console.WriteLine($"{resident.Id} | archétype={resident.Archetype} | état={resident.PresenceState} | lieu={resident.CurrentLocationId} | activité={(priorityActivity ?? activity)?.Activity.ToString() ?? "Home"} | argent={resident.PersonalCash:0.00} € | salaire/jour={resident.Economy.DailyWage:0.00} € | nourriture={resident.Economy.FoodUnits}/{resident.Economy.FoodCapacity} | part-loyer={resident.Economy.WeeklyRentShare:0.00} € | arriéré={resident.Economy.RentArrears:0.00} € | inventaire={string.Join(',', resident.Inventory.Select(item => string.Concat(item.Key, ":", item.Value)))} | demande-drogue={resident.Economy.DrugDemandUnits} | observance={resident.Behavior.RoutineCompliance:0.00} | ponctualité={resident.Behavior.Punctuality:0.00} | excès vitesse={resident.Deviance.SpeedingProbability:0.00} | infractions={resident.Deviance.SignalViolationProbability:0.00} | ratés={resident.Adaptation.MissedActivities} | retards={resident.Adaptation.DelayedDepartures}");
            }
            return true;
        case "vacations":
            var vacationResidentId = parts.Length > 1 ? parts[1] : null;
            foreach (var resident in runtime.City.Residents.Values.Where(item => vacationResidentId is null || item.Id == vacationResidentId).OrderBy(item => item.Id, StringComparer.Ordinal))
                foreach (var vacation in resident.Vacations)
                    Console.WriteLine($"{resident.Id} | J{vacation.StartTotalMinute / 1440 + 1} à J{vacation.EndTotalMinute / 1440} | destination={vacation.DestinationId} | {vacation.Label}");
            return true;
        case "vacation-add":
            Require(parts, 5);
            if (!runtime.City.Residents.TryGetValue(parts[1], out var vacationResident)) throw new ArgumentException("Habitant inconnu.");
            int startDay = int.Parse(parts[2]);
            int endDay = int.Parse(parts[3]);
            vacationResident.Vacations.Add(new VacationPeriod((startDay - 1) * 1440, endDay * 1440, parts[4], parts.Length > 5 ? string.Join(' ', parts.Skip(5)) : "Congés"));
            Console.WriteLine($"Période de vacances ajoutée pour {vacationResident.Id}.");
            return true;
        case "vacation-clear":
            Require(parts, 2);
            if (!runtime.City.Residents.TryGetValue(parts[1], out var residentToClear)) throw new ArgumentException("Habitant inconnu.");
            residentToClear.Vacations.Clear();
            Console.WriteLine($"Vacances effacées pour {residentToClear.Id}.");
            return true;
        case "purchases":
            foreach (var purchase in runtime.Routines.Purchases.TakeLast(30))
                Console.WriteLine($"{runtime.Clock.FormatTime()} | {purchase.ResidentId} | {purchase.ItemId} | lieu={purchase.BuildingId} | montant={purchase.Amount:0.00} €");
            foreach (var purchase in runtime.Economy.FoodPurchases.TakeLast(30))
                Console.WriteLine($"{runtime.Clock.FormatTime()} | {purchase.ResidentId} | {purchase.ItemId} | lieu={purchase.BuildingId} | montant={purchase.Amount:0.00} €");
            return true;
        case "economy":
            foreach (Resident resident in runtime.City.Residents.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"{resident.Id} | argent={resident.PersonalCash:0.00} € | nourriture={resident.Economy.FoodUnits}/{resident.Economy.FoodCapacity} | seuil={resident.Economy.FoodRestockThreshold} | besoins={string.Join(',', resident.ProductThresholds.Select(item => string.Concat(item.Key, ":", item.Value)))} | inventaire={string.Join(',', resident.Inventory.Select(item => string.Concat(item.Key, ":", item.Value)))} | part-loyer={resident.Economy.WeeklyRentShare:0.00} € | arriérés={resident.Economy.RentArrears:0.00} €");
            foreach (Household household in runtime.City.Households.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"agrégat {household.Id} | nourriture={household.FoodUnits}/{household.FoodCapacity} | caisse-historique={household.Cash:0.00} € | loyer total={household.WeeklyRent:0.00} € | arriérés total={household.RentArrears:0.00} €");
            foreach (CrimePoint point in runtime.City.CrimePoints.Values.Where(item => item.Kind == CrimePointKind.DrugMarket).OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"{point.Id} | stock={point.Stock} | prix={point.UnitPrice:0.00} € | chaleur={point.Heat:0.00}");
            foreach (WorldEvent worldEvent in runtime.Economy.Events.TakeLast(30))
                Console.WriteLine($"J{worldEvent.Day} {worldEvent.MinuteOfDay / 60:00}h{worldEvent.MinuteOfDay % 60:00} | {worldEvent.Type} | source={worldEvent.SourceNpcId} | cible={worldEvent.TargetNpcId ?? "-"}");
            return true;
        case "need":
            Require(parts, 4);
            if (runtime.City.Residents.TryGetValue(parts[1], out Resident? needResident))
            {
                needResident.ProductThresholds[parts[2]] = int.Parse(parts[3]);
                Console.WriteLine($"Besoin enregistré : PNJ={needResident.Id} | produit={parts[2]} | seuil={parts[3]}.");
            }
            else if (runtime.City.Households.TryGetValue(parts[1], out Household? needHousehold))
            {
                needHousehold.ProductThresholds[parts[2]] = int.Parse(parts[3]);
                Console.WriteLine($"Besoin legacy enregistré : foyer={needHousehold.Id} | produit={parts[2]} | seuil={parts[3]}.");
            }
            else throw new ArgumentException("PNJ ou foyer inconnu.");
            return true;
        case "flow":
            var flowLocation = parts.Length > 1 ? parts[1] : null;
            var occupancy = runtime.Flows.OccupancyCounts(runtime.City);
            foreach (var item in occupancy.Where(item => flowLocation is null || item.Key == flowLocation).OrderBy(item => item.Key, StringComparer.Ordinal))
                Console.WriteLine($"{item.Key} | occupants={item.Value} | {string.Join(", ", runtime.Flows.OccupantsAt(runtime.City, item.Key))}");
            foreach (var worldEvent in runtime.Flows.Events.TakeLast(20).Where(item => flowLocation is null || item.LocationId == flowLocation))
                Console.WriteLine($"{runtime.Clock.FormatTime()} | {worldEvent.Type} | source={worldEvent.SourceNpcId} | lieu={worldEvent.LocationId}");
            return true;
        case "employment-end":
            Require(parts, 2);
            Console.WriteLine(runtime.EndEmployment(parts[1], out var employmentMessage) ? employmentMessage : $"Refus : {employmentMessage}");
            return true;
        case "info-offer":
            Require(parts, 5);
            decimal offerPrice = decimal.Parse(parts[4], System.Globalization.CultureInfo.InvariantCulture);
            string offerSummary = parts.Length > 5 ? string.Join(' ', parts.Skip(5)) : $"Information sur {parts[2]}";
            bool offerCreated = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, parts[1], parts[2], parts[3], offerSummary, offerPrice, out InformationOffer? createdOffer, out string offerError);
            Console.WriteLine(offerCreated ? $"Offre créée : {createdOffer!.Id} | vendeur={createdOffer.SellerId} | cible={createdOffer.TargetId} | prix={createdOffer.Price:0.00} € | fiabilité={createdOffer.Reliability:0.00}" : $"Refus : {offerError}");
            return true;
        case "info-offers":
            foreach (InformationOffer offer in runtime.InformationMarket.Offers.OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"{offer.Id} | {(offer.Available ? "disponible" : "vendue")} | vendeur={offer.SellerId} | cible={offer.TargetId} | sujet={offer.Topic} | prix={offer.Price:0.00} € | fiabilité={offer.Reliability:0.00} | {offer.Summary}");
            return true;
        case "info-buy":
            Require(parts, 3);
            Console.WriteLine(runtime.BuyInformation(parts[1], parts[2], out var buyMessage) ? buyMessage == string.Empty ? "Information achetée." : buyMessage : $"Refus : {buyMessage}");
            return true;
        case "route":
            Require(parts, 3);
            var route = runtime.Roads.FindRoute(parts[1], parts[2]);
            Console.WriteLine(route is null ? "Aucun itinéraire disponible." : $"{string.Join(" -> ", route.Locations)} | segments={string.Join(",", route.Segments)} | durée={route.EstimatedMinutes} min");
            return true;
        case "traffic":
            Require(parts, 3);
            if (!runtime.Roads.Segments.TryGetValue(parts[1], out var road)) throw new ArgumentException("Segment routier inconnu.");
            road.TrafficDensity = Math.Clamp(float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture), 0f, 1f);
            Console.WriteLine($"{road.Id} | trafic={road.TrafficDensity:0.00} | durée={road.CurrentTravelMinutes} min");
            return true;
        case "traffic-signs":
            var signSegment = parts.Length > 1 ? parts[1] : null;
            foreach (TrafficSign sign in runtime.Roads.TrafficSigns.Values.Where(item => signSegment is null || item.RoadSegmentId == signSegment).OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"{sign.Id} | segment={sign.RoadSegmentId} | contrôle={sign.ControlKind} | vitesse={sign.SpeedLimitKmh} km/h | état={sign.StateAt(runtime.Clock.TotalMinutes)}");
            return true;
        case "travel":
            Require(parts, 4);
            var trip = runtime.Traffic.Start(parts[1], parts[2], parts[3], runtime.Clock.TotalMinutes);
            Console.WriteLine(trip is null ? "Aucun itinéraire disponible." : $"Trajet démarré : {trip.VehicleId} | arrivée estimée dans {trip.Route.EstimatedMinutes} min");
            return true;
        case "track":
            Require(parts, 4);
            runtime.PoliceTracking.Report(parts[1], parts[2], runtime.Clock.TotalMinutes, "console", float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture));
            Console.WriteLine($"Dernier signalement enregistré : {parts[1]} à {parts[2]}.");
            return true;
        case "tracking":
            Require(parts, 2);
            var signal = runtime.PoliceTracking.Get(parts[1], runtime.Clock.TotalMinutes);
            Console.WriteLine(signal is null ? "Aucun signalement fiable." : $"{signal.SubjectId} | lieu={signal.LocationId} | source={signal.SourceId} | fiabilité={signal.Reliability:0.00} | âge={runtime.Clock.TotalMinutes - signal.ReportedAtMinute} min");
            return true;
        case "events":
            foreach (var stored in runtime.Events.Events.TakeLast(30))
                Console.WriteLine($"#{stored.GlobalSequence} | J{stored.Event.Day} {stored.Event.MinuteOfDay / 60:00}h{stored.Event.MinuteOfDay % 60:00} | {stored.Event.Type} | cible={stored.Event.TargetNpcId ?? "-"}");
            return true;
        case "inject":
            Require(parts, 6);
            bool publicEvent = parts[5].ToLowerInvariant() switch
            {
                "public" or "true" or "oui" => true,
                "private" or "false" or "non" => false,
                _ => throw new FormatException("La visibilité doit être public ou private.")
            };
            WorldEvent injected = runtime.InjectWorldEvent(
                parts[1],
                parts[2],
                parts[3] == "-" ? null : parts[3],
                parts[4] == "-" ? null : parts[4],
                publicEvent,
                parts.Length > 6 ? string.Join(' ', parts.Skip(6)) : $"Événement injecté : {parts[1]}");
            Console.WriteLine($"Événement injecté : {injected.Type} | source={injected.SourceNpcId} | cible={injected.TargetNpcId ?? "-"} | lieu={injected.LocationId ?? "-"} | visibilité={(injected.PublicInformation ? "publique" : "privée")}");
            return true;
        case "causality":
            Console.WriteLine($"règles={runtime.Causality.Rules.Count} | en attente={runtime.Causality.Pending.Count} | conséquences produites={runtime.Causality.Events.Count}");
            foreach (ScheduledCausalEvent scheduled in runtime.Causality.Pending.OrderBy(item => item.ExecuteAtMinute).ThenBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"attente {scheduled.Id} | exécution=J{scheduled.ExecuteAtMinute / 1440 + 1} {scheduled.ExecuteAtMinute % 1440 / 60:00}h{scheduled.ExecuteAtMinute % 60:00} | type={scheduled.Type} | parent={scheduled.ParentEventId} | chaîne={scheduled.CausalChainId} | source={scheduled.SourceNpcId} | cible={scheduled.TargetNpcId ?? "-"}");
            foreach (WorldEvent worldEvent in runtime.Causality.Events.TakeLast(30))
                Console.WriteLine($"produit J{worldEvent.Day} {worldEvent.MinuteOfDay / 60:00}h{worldEvent.MinuteOfDay % 60:00} | {worldEvent.Type} | event={worldEvent.EventId} | parent={worldEvent.ParentEventId ?? "-"} | chaîne={worldEvent.CausalChainId ?? "-"} | source={worldEvent.SourceNpcId} | cible={worldEvent.TargetNpcId ?? "-"}");
            return true;
        case "chain":
            Require(parts, 2);
            WorldCausalChainTrace trace = runtime.TraceCausalChain(parts[1]);
            Console.WriteLine($"chaîne={trace.ChainId} | événements={trace.Events.Count} | terminaux={trace.TerminalEvents.Count} | en attente={trace.PendingCauses.Count} | demandes ouvertes={trace.OpenInstitutionRequests.Count} | stabilisée={trace.IsSettled}");
            Console.WriteLine($"conséquences terminales : {(trace.TerminalEvents.Count == 0 ? "aucune" : string.Join(", ", trace.TerminalEvents.Select(item => item.Event.Type).Distinct(StringComparer.Ordinal)))}");
            foreach (StoredWorldEvent stored in trace.Events)
                Console.WriteLine($"#{stored.GlobalSequence} | {stored.Event.Type} | event={stored.Event.EventId} | parent={stored.Event.ParentEventId ?? "-"} | source={stored.Event.SourceNpcId} | cible={stored.Event.TargetNpcId ?? "-"} | lieu={stored.Event.LocationId ?? "-"}");
            foreach (ScheduledCausalEvent pending in trace.PendingCauses)
                Console.WriteLine($"attente {pending.Id} | type={pending.Type} | parent={pending.ParentEventId} | exécution=J{pending.ExecuteAtMinute / 1440 + 1} {pending.ExecuteAtMinute % 1440 / 60:00}h{pending.ExecuteAtMinute % 60:00}");
            foreach (InstitutionRequest request in trace.OpenInstitutionRequests)
                Console.WriteLine($"demande ouverte {request.Id} | service={request.Service} | gravité={request.Severity} | état={request.State} | lieu={request.LocationId}");
            return true;
        case "reactions":
            Console.WriteLine($"évaluations={runtime.Reactions.Evaluations} | décisions={runtime.Reactions.Decisions.Count} | événements={runtime.Reactions.Events.Count}");
            foreach (NpcReactionDecision reactionDecision in runtime.Reactions.Decisions.TakeLast(30))
                Console.WriteLine($"{runtime.Clock.FormatTime()} | {reactionDecision.ObserverId} | perçoit={reactionDecision.EventType} | réaction={reactionDecision.SelectedReaction} ({reactionDecision.SelectedScore:0.00}) | menace={reactionDecision.Appraisal.Threat:0.00} | urgence={reactionDecision.Appraisal.Urgency:0.00} | confiance={reactionDecision.Appraisal.Confidence:0.00} | choix={string.Join(", ", reactionDecision.Candidates.OrderByDescending(item => item.Score).Take(4).Select(item => $"{item.Kind}:{item.Score:0.00}"))}");
            return true;
        case "institutions":
            foreach (InstitutionUnit unit in runtime.Institutions.Units.OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"unité {unit.Id} | service={unit.Service} | niveau={unit.ResponseTier} | seuil={unit.MinimumSeverity} | état={unit.State} | lieu={unit.CurrentLocationId} | véhicule={unit.VehicleId ?? "-"} | demande={unit.AssignedRequestId ?? "-"}");
            foreach (InstitutionRequest request in runtime.Institutions.Requests.OrderByDescending(item => item.Severity).ThenBy(item => item.ReportedAtMinute).TakeLast(40))
                Console.WriteLine($"demande {request.Id} | service={request.Service} | gravité={request.Severity} | état={request.State} | lieu={request.LocationId} | unité={request.AssignedUnitId ?? "-"} | arrivée={request.ExpectedArrivalMinute?.ToString() ?? "-"} | cible={request.TargetId ?? "-"}");
            return true;
        case "dispatch":
            Require(parts, 4);
            InstitutionServiceKind dispatchService = Enum.Parse<InstitutionServiceKind>(parts[1], true);
            InstitutionSeverity dispatchSeverity = Enum.Parse<InstitutionSeverity>(parts[2], true);
            string dispatchTarget = parts.Length > 4 && parts[4] != "-" ? parts[4] : null!;
            string dispatchDescription = parts.Length > 5 ? string.Join(' ', parts.Skip(5)) : "Demande manuelle du simulateur.";
            InstitutionRequest? dispatched = runtime.Institutions.DispatchManual(runtime.City, dispatchService, dispatchSeverity, parts[3], dispatchTarget, dispatchDescription, runtime.Clock.TotalMinutes);
            Console.WriteLine($"Demande créée : {dispatched!.Id} | service={dispatched.Service} | gravité={dispatched.Severity} | lieu={dispatched.LocationId}.");
            return true;
        case "deviance":
            foreach (WorldEvent worldEvent in runtime.Deviance.Events.TakeLast(40))
                Console.WriteLine($"J{worldEvent.Day} {worldEvent.MinuteOfDay / 60:00}h{worldEvent.MinuteOfDay % 60:00} | {worldEvent.Type} | source={worldEvent.SourceNpcId} | cible={worldEvent.TargetNpcId ?? "-"} | lieu={worldEvent.LocationId ?? "-"}");
            return true;
        case "knowledge":
            Require(parts, 2);
            foreach (var memory in runtime.Knowledge.For(parts[1]).TakeLast(30))
                Console.WriteLine($"{memory.NpcId} | {memory.Event.Type} | cible={memory.Event.TargetNpcId ?? "-"} | fiabilité={memory.Reliability:0.00} | {memory.SourceReason}");
            return true;
        case "social":
            foreach (SocialRelationState relation in runtime.City.SocialRelations.Values.OrderBy(item => item.SourceResidentId, StringComparer.Ordinal).ThenBy(item => item.TargetResidentId, StringComparer.Ordinal))
                Console.WriteLine($"{relation.SourceResidentId}->{relation.TargetResidentId} | type={relation.Kind} | opinion={relation.Opinion} | confiance={relation.Trust} | respect={relation.Respect} | peur={relation.Fear} | interactions={relation.InteractionCount}");
            return true;
        case "list":
            Require(parts, 2);
            List(runtime, parts[1]);
            return true;
        case "show":
            Require(parts, 3);
            Show(runtime, parts[1], parts[2]);
            return true;
        case "set":
            Require(parts, 5);
            var value = string.Join(' ', parts.Skip(4));
            Console.WriteLine(runtime.TrySet(parts[1], parts[2], parts[3], value, out var message) ? message : message);
            return true;
        case "log":
            foreach (var entry in runtime.RecentLog()) Console.WriteLine(entry);
            return true;
        case "think":
            Require(parts, 2);
            var decision = runtime.Junctions.Think(runtime.City, runtime.Clock, parts[1], runtime.Absence);
            Console.WriteLine($"{parts[1]} | transition={decision.Candidate.Kind} | cible={decision.Candidate.TargetId ?? "-"} | confiance={decision.Confidence:0.00}");
            Console.WriteLine($"raison={decision.Candidate.Explanation}");
            Console.WriteLine($"faits={string.Join(", ", new WorldObservationReader().Read(runtime.City, runtime.Clock, parts[1], runtime.Absence).Facts)}");
            return true;
        case "act":
            Require(parts, 2);
            var execution = runtime.ExecuteDecision(parts[1]);
            Console.WriteLine(execution.Explanation);
            if (execution.Event is not null) Console.WriteLine($"événement={execution.Event.Type} | {execution.Event.Description}");
            return true;
        case "cognition":
            foreach (var action in runtime.Cognition.Actions.TakeLast(20))
                Console.WriteLine($"{action.Event.Day} {action.Event.MinuteOfDay / 60:00}h{action.Event.MinuteOfDay % 60:00} | {action.NpcId} | {action.Intent} | anomalie={action.Inference.AnomalyProbability:0.00} | cible={action.TargetId ?? "-"}");
            return true;
        case "demo-absence":
            var residentId = parts.Length > 1 ? parts[1] : "res-alice";
            runtime.TrySet("resident", residentId, "location", "unknown", out _);
            runtime.TrySet("resident", residentId, "incapacitated", "true", out _);
            runtime.TrySet("resident", residentId, "handcuffed", "true", out _);
            Console.WriteLine($"{residentId} est maintenant introuvable, incapable et menotté. Utilisez 'tick 35' pour observer les conséquences.");
            return true;
        default:
            Console.WriteLine("Commande inconnue. Tapez 'help'.");
            return true;
    }
}

static void List(CitySimulationRuntime runtime, string type)
{
    switch (type.ToLowerInvariant())
    {
        case "residents":
            foreach (var resident in runtime.City.Residents.Values)
                Console.WriteLine($"{resident.Id} | {resident.Name} | {resident.Occupation} | archétype={resident.Archetype} | lieu={resident.CurrentLocationId}");
            break;
        case "buildings":
            foreach (var building in runtime.City.Buildings.Values)
                Console.WriteLine($"{building.Id} | {building.Kind} | sécurité={building.Security} | public={building.OpenToPublic}");
            break;
        case "vehicles":
            foreach (var vehicle in runtime.City.Vehicles.Values)
                Console.WriteLine($"{vehicle.Id} | propriétaire={vehicle.OwnerId} | disponible={vehicle.Available} | lieu={vehicle.CurrentLocationId}");
            break;
        case "objects":
            foreach (var item in runtime.City.Objects.Values)
                Console.WriteLine($"{item.Id} | {item.Type} | lieu={item.LocationId} | volé={item.Stolen} | valeur={item.Value}");
            break;
        case "devices":
            foreach (var device in runtime.City.SecurityDevices.Values)
                Console.WriteLine($"{device.Id} | {device.Kind} | actif={device.Active} | contourné={device.Bypassed}");
            break;
        case "incidents":
            foreach (var incident in runtime.Safety.Incidents)
                Console.WriteLine($"{incident.Id} | {incident.State} | lieu={incident.BuildingId} | réponse={incident.ResponseDueMinute}");
            break;
        case "institutions":
            foreach (InstitutionUnit unit in runtime.Institutions.Units.OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"{unit.Id} | service={unit.Service} | niveau={unit.ResponseTier} | état={unit.State} | lieu={unit.CurrentLocationId} | véhicule={unit.VehicleId ?? "-"}");
            break;
        case "groups":
        case "criminal-groups":
            foreach (CriminalGroup group in runtime.City.CriminalGroups.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"{group.Id} | {group.Name} | membres={string.Join(',', group.MemberIds)} | bâtiments={string.Join(',', group.OwnedBuildingIds)} | caisse={group.Cash:0.00} € | agressivité={group.Aggression:0.00}");
            break;
        case "crimepoints":
        case "crime-points":
            foreach (CrimePoint point in runtime.City.CrimePoints.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
                Console.WriteLine($"{point.Id} | type={point.Kind} | lieu={point.BuildingId} | groupe={point.OwnerGroupId} | vendeurs={string.Join(',', point.SellerIds)} | stock={point.Stock} | prix={point.UnitPrice:0.00} € | actif={point.Active} | chaleur={point.Heat:0.00}");
            break;
        default:
            Console.WriteLine("Types : residents, buildings, vehicles, objects, devices, incidents, institutions, groups, crimepoints.");
            break;
    }
}

static void Show(CitySimulationRuntime runtime, string type, string id)
{
    if (type.Equals("resident", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine(runtime.DescribeResident(id));
        return;
    }
    if (type.Equals("absence", StringComparison.OrdinalIgnoreCase) && runtime.Absence.Cases.TryGetValue(id, out var absence))
    {
        Console.WriteLine($"{absence.Id} | résident={absence.ResidentId} | étape={absence.Stage} | détectée={absence.DetectedMinute} | police={absence.PoliceIncident?.Id ?? "non"}");
        return;
    }
    if (type.Equals("relation", StringComparison.OrdinalIgnoreCase))
    {
        string[] relationParts = id.Split("->", StringSplitOptions.TrimEntries);
        if (relationParts.Length == 2 && runtime.City.FindSocialRelation(relationParts[0], relationParts[1]) is SocialRelationState relation)
        {
            Console.WriteLine($"{relation.SourceResidentId}->{relation.TargetResidentId} | type={relation.Kind} | opinion={relation.Opinion} | confiance={relation.Trust} | respect={relation.Respect} | peur={relation.Fear} | interactions={relation.InteractionCount} | dernière mise à jour={relation.LastUpdatedMinute}");
            return;
        }
    }
    Console.WriteLine("Élément non trouvé ou type show non pris en charge.");
}

static void PrintHelp()
{
    Console.WriteLine("help");
    Console.WriteLine("advance <minutes>");
    Console.WriteLine("tick [nombre] — avance tick par tick et affiche les décisions des PNJ");
    Console.WriteLine("status");
    Console.WriteLine("variability on|off [graine] — active ou désactive l'incertitude contrôlée");
    Console.WriteLine("save <fichier.json> — sauvegarde l'état complet");
    Console.WriteLine("load <fichier.json> — recharge l'état complet");
    Console.WriteLine("routine — état, activité et argent des habitants");
    Console.WriteLine("vacations [residentId] — calendriers de vacances");
    Console.WriteLine("vacation-add <residentId> <jourDébut> <jourFin> <destination> [libellé]");
    Console.WriteLine("vacation-clear <residentId>");
    Console.WriteLine("purchases — achats réalisés par les routines et l'économie");
    Console.WriteLine("economy — nourriture, loyers, salaires, points de vente et événements économiques");
    Console.WriteLine("need <residentId> <produit> <seuil> — déclenche le ravitaillement individuel quand le stock atteint le seuil");
    Console.WriteLine("flow [lieu] — occupation et derniers déplacements observés");
    Console.WriteLine("employment-end <residentId> — termine l'emploi et conserve son historique");
    Console.WriteLine("info-offer <vendeur> <cible> <sujet> <prix> [résumé] — crée une offre d'ancien employé");
    Console.WriteLine("info-offers — liste les offres d'information");
    Console.WriteLine("info-buy <acheteur> <offre> — achète une information et l'ajoute à la mémoire");
    Console.WriteLine("route <départ> <arrivée>");
    Console.WriteLine("traffic <segment> <0..1>");
    Console.WriteLine("traffic-signs [segment] — lecture de la signalisation et de son état");
    Console.WriteLine("travel <vehicleId> <départ> <arrivée>");
    Console.WriteLine("track <sujet> <lieu> <fiabilité 0..1>");
    Console.WriteLine("tracking <sujet>");
    Console.WriteLine("events");
    Console.WriteLine("inject <type> <source> <cible|-> <lieu|-> public|private [description] — injecte un fait dans le monde");
    Console.WriteLine("causality — file des conséquences différées et filiation des événements");
    Console.WriteLine("chain <eventId|chainId> — trace complète d'une action jusqu'aux conséquences terminales");
    Console.WriteLine("reactions — perceptions, interprétations et réactions individuelles des PNJ");
    Console.WriteLine("institutions — unités, demandes, gravités, arrivées et retours");
    Console.WriteLine("dispatch <police|fire|medical|municipal> <routine|elevated|urgent|critical> <lieu> [cible] [description]");
    Console.WriteLine("deviance — derniers comportements déviants, accidents et conflits");
    Console.WriteLine("knowledge <residentId>");
    Console.WriteLine("social — relations orientées et états -100..100");
    Console.WriteLine("list residents|buildings|vehicles|objects|devices|incidents|institutions|groups|crimepoints");
    Console.WriteLine("show resident <id> | show absence <id> | show relation <source->cible>");
    Console.WriteLine("set resident <id> location|location-auto|workplace|incapacitated|handcuffed|phone|reported-absence|stress|energy|suspicion|cash|wage|food-need|food|food-capacity|food-threshold|rent|rent-arrears|drug-demand|drug-daily-demand|compliance|punctuality|purchase-reliability|adaptability|stress-sensitivity|max-delay|archetype|speeding|signal-violation|accident-risk|crime|aggression|inventory:<produit>|product-threshold:<produit> <valeur>");
    Console.WriteLine("set relation <source->cible> opinion|trust|respect|fear <valeur>");
    Console.WriteLine("set household <id> cash|food|food-capacity|food-threshold|rent|rent-arrears <valeur>");
    Console.WriteLine("set crimepoint <id> active|stock|price|heat|restock-batch|restock-threshold <valeur>");
    Console.WriteLine("set group <id> cash|aggression <valeur>");
    Console.WriteLine("set building <id> open|opening|closing|security <valeur>");
    Console.WriteLine("set vehicle <id> available|locked|location <valeur>");
    Console.WriteLine("set object <id> location|stolen|carrier <valeur>");
    Console.WriteLine("set device <id> active|bypassed <valeur>");
    Console.WriteLine("log");
    Console.WriteLine("cognition");
    Console.WriteLine("think <residentId>");
    Console.WriteLine("act <residentId>");
    Console.WriteLine("demo-absence [residentId]");
    Console.WriteLine("Lancement autonome : dotnet run --project simulation/console/CrimeTime.Console.csproj -- run-world <minutes> [rapport] [graine]");
    Console.WriteLine("Lancement avec journal complet : dotnet run --project simulation/console/CrimeTime.Console.csproj -- run-world-log <minutes> <fichier.jsonl> [rapport] [graine]");
    Console.WriteLine("quit");
}

static void Require(string[] parts, int count)
{
    if (parts.Length < count) throw new ArgumentException("Arguments insuffisants. Tapez 'help'.");
}
