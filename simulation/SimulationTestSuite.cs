namespace CrimeTime.Simulation;

public sealed record SimulationTestResult(string Name, bool Passed, string Detail);

public static class SimulationTestSuite
{
    public static IReadOnlyList<SimulationTestResult> RunAll()
    {
        var tests = new (string Name, Action Test)[]
        {
            ("ville valide", TestCityIsValid),
            ("tous les habitants ont un foyer", TestResidentsHaveHomes),
            ("les actifs ont un lieu de travail", TestWorkersHaveWorkplaces),
            ("les foyers référencent leurs habitants", TestHouseholdsAreConsistent),
            ("les véhicules ont un propriétaire et un garage", TestVehiclesAreConsistent),
            ("les relations référencent des habitants", TestRelationshipsAreConsistent),
            ("les organisations occupent des bâtiments existants", TestOrganizationsAreConsistent),
            ("les objets gameplay sont localisés", TestObjectsAreConsistent),
            ("une routine de travail est observable", TestWorkRoutine),
            ("les repas et courses sont planifiés", TestFoodRoutines),
            ("les services d'urgence sont ouverts en continu", TestEmergencyServices),
            ("la banque expose une fenêtre publique", TestPublicAccessWindow),
            ("la banque ferme hors horaires", TestClosedAccessWindow),
            ("les objets de forte valeur sont protégés", TestHighValueObjects),
            ("l'accès public fonctionne pendant les horaires", TestPublicAccessRoute),
            ("l'accès public échoue hors horaires", TestPublicAccessDeniedWhenClosed),
            ("l'identifiant professionnel ouvre une porte", TestCredentialRoute),
            ("la manipulation sociale dépend d'un employé présent", TestSocialEngineeringRoute),
            ("le déguisement permet l'accès mais laisse une trace", TestDisguiseRoute),
            ("le crochetage exploite une serrure définie", TestLockpickingRoute),
            ("l'entrée de service est une voie distincte", TestServiceEntryRoute),
            ("le forçage réussit mais déclenche l'alarme", TestForceRoute),
            ("un angle mort exige de neutraliser les caméras", TestSurveillanceBlindSpotRoute),
            ("une capacité absente bloque une approche", TestMissingCapability),
            ("le planificateur déclenche les tours dus", TestScheduler),
            ("le cache réutilise un contexte partagé", TestCacheReuse),
            ("un nouvel événement invalide le cache", TestCacheInvalidation),
            ("les appels concurrents sont arbitrés", TestCallConflict),
            ("les enquêtes concurrentes sont limitées", TestInvestigationConflict),
            ("les lieux occupés produisent un conflit", TestLocationConflict),
            ("les variations individuelles sont reproductibles", TestIndividualVariation),
            ("les variations séparent les horaires", TestIndividualVariationSeparatesTurns),
            ("une opération discrète peut être menée à terme", TestQuietOperation),
            ("une opération publique échoue hors horaires", TestOperationClosedEntry),
            ("une opération forcée conserve ses conséquences", TestForcedOperation),
            ("une extraction sans objectif est refusée", TestExtractionBeforeObjective),
            ("une extraction en véhicule exige un véhicule disponible", TestVehicleExtractionRequirement),
            ("un objectif absent fait échouer l'opération", TestMissingObjective),
            ("une opération produit un historique", TestOperationHistory),
            ("une alarme crée un incident de sécurité", TestAlarmCreatesIncident),
            ("la réponse de la police est différée", TestPoliceResponseDelay),
            ("un incident peut être clôturé après intervention", TestIncidentClosure),
            ("une opération discrète ne mobilise pas la police", TestQuietOperationNoIncident)
            ,("une absence sans réponse escalade vers la police", TestAbsenceEscalation)
            ,("une absence avec réponse se résout", TestAbsenceAnswered)
            ,("la console peut modifier les états critiques", TestRuntimeMutation)
            ,("le lecteur expose des faits et caractéristiques du monde", TestWorldObservation)
            ,("les transitions sont générées depuis l'état courant", TestTransitionGeneration)
            ,("le MLP choisit uniquement une transition candidate", TestMlpChoosesCandidate)
            ,("un choix invalide est bloqué par le validateur", TestInvalidTransitionRejected)
            ,("une transition exécutée devient un événement", TestTransitionExecution)
            ,("un déplacement décisionnel passe par une règle du monde", TestDecisionMovementUsesWorldRule)
            ,("l'apprentissage modifie les paramètres sans modifier le monde", TestMlpLearning)
            ,("un tick cognitif observe une absence", TestCognitiveTickObservesAbsence)
            ,("une intention MLP ne modifie pas directement le monde", TestCognitiveProposalDoesNotMutateWorld)
            ,("une intention acceptée porte ses métadonnées d'action", TestCognitiveProposalCarriesActionMetadata)
            ,("une intention hors fenêtre est refusée sans effet", TestWorldActionPipelineRejectsInvalidProposal)
            ,("une règle refuse une intention incompatible avec l'état courant", TestWorldRuleRejectsStaleIntent)
            ,("les intentions évoluent avec la durée de l'anomalie", TestCognitiveIntentProgression)
            ,("une personne joignable résout l'absence", TestCognitiveContactResolvesAbsence)
            ,("un retour au travail résout une fausse alerte", TestReturnToWorkResolvesFalseAlarm)
            ,("un congé déclaré ne crée pas d'anomalie", TestReportedAbsenceDoesNotCreateCase)
            ,("un téléphone coupé n'est pas confondu avec une présence", TestPhoneDisabledChangesPerception)
            ,("une absence déjà signalée ne crée pas de doublon", TestAbsenceDoesNotDuplicate)
            ,("un PNJ sans lien ne réagit pas à l'absence", TestUnrelatedNpcDoesNotReact)
            ,("un itinéraire relie les lieux de la ville", TestRoutePlanning)
            ,("le trafic modifie la durée d'un trajet", TestTrafficChangesRouteCost)
            ,("un véhicule progresse sur son itinéraire", TestVehicleTripProgress)
            ,("un dernier signalement perd sa fiabilité", TestLastKnownSignalDecay)
            ,("un signalement récent remplace l'ancien", TestLatestSignalReplacesOld)
            ,("le journal mondial reçoit les événements du tick", TestWorldEventStoreReceivesTick)
            ,("les connaissances sont limitées aux PNJ concernés", TestKnowledgeVisibility)
            ,("les événements mondiaux ont une séquence unique", TestWorldEventSequence)
            ,("l'horloge change de jour et de semaine", TestClockCalendarProgression)
            ,("l'horloge refuse les durées négatives", TestClockRejectsNegativeAdvance)
            ,("la géométrie de chaque bâtiment est exploitable", TestBuildingGeometry)
            ,("le réseau routier ne contient pas de lieu inconnu", TestRoadEndpointsAreValid)
            ,("la génération des routes est reproductible", TestRoadGenerationIsDeterministic)
            ,("un réseau fermé ne fournit plus d'itinéraire", TestClosedNetworkHasNoRoute)
            ,("un segment fermé invalide un trajet en cours", TestClosedSegmentAffectsTrip)
            ,("tous les bâtiments principaux sont atteignables", TestMainBuildingsAreReachable)
            ,("un signalement expire après une longue durée", TestTrackingSignalExpires)
            ,("la fiabilité d'un signalement reste bornée", TestTrackingReliabilityIsBounded)
            ,("un événement peut être retrouvé depuis sa séquence", TestWorldEventSince)
            ,("un événement peut être retrouvé par sa cible", TestWorldEventTargetQuery)
            ,("une information publique est connue de tous", TestPublicInformationPropagation)
            ,("une mémoire privée reste limitée à sa source", TestPrivateInformationPropagation)
            ,("une même information n'est pas mémorisée deux fois", TestMemoryDeduplication)
            ,("la fiabilité d'une mémoire diminue avec le temps", TestMemoryDecay)
            ,("la décroissance des mémoires est espacée", TestMemoryDecayIsThrottled)
            ,("les souvenirs redondants sont compactés en résumé", TestKnowledgeCompaction)
            ,("les événements sont indexés par semaine", TestWeeklyMemorySegments)
            ,("les chaînes causales relient plusieurs semaines", TestCrossWeekCausalLinks)
            ,("une dépendance critique maintient un segment chargé", TestPinnedMemorySegment)
            ,("un segment froid peut être chargé par lien puis libéré", TestLinkedMemorySegmentLoad)
            ,("la sauvegarde restaure les segments et leurs liens", TestMemorySegmentsPersist)
            ,("une absence traverse toute la chaîne causale jusqu'aux institutions", TestAbsenceCausalChain)
            ,("un accident traverse la causalité et les secours", TestAccidentCausalChain)
            ,("aucune réaction n'est créée hors anomalie", TestNoCognitiveActionWithoutSignal)
            ,("une réaction terminée ne se répète pas", TestCognitiveActionStopsAtPoliceRequest)
            ,("l'incident policier entre dans le journal mondial", TestIncidentIsPublished)
            ,("les services institutionnels disposent d'unités et d'infrastructures", TestInstitutionalUnitsAreSeeded)
            ,("un accident critique mobilise police pompiers et secours médicaux", TestCriticalAccidentDispatchesAllServices)
            ,("la gravité donne la priorité au dispatch", TestInstitutionalSeverityPrioritizesQueue)
            ,("un trajet institutionnel utilise le réseau routier", TestInstitutionalRouteIsTracked)
            ,("une unité indisponible laisse la demande en attente", TestInstitutionalUnavailableUnitQueuesRequest)
            ,("une demande institutionnelle arrive puis est résolue", TestInstitutionalRequestLifecycle)
            ,("les patrouilles produisent des déplacements institutionnels", TestInstitutionalPatrolsProduceEvents)
            ,("la mairie traite une demande administrative", TestMunicipalRequestLifecycle)
            ,("un fait institutionnel identique ne crée pas de doublon", TestInstitutionalEventIsIdempotent)
            ,("les demandes et unités institutionnelles sont persistantes", TestInstitutionalStatePersists)
            ,("les probabilités du MLP sont valides", TestMlpProbabilities)
            ,("le MLP distingue deux observations", TestMlpDistinguishesObservations)
            ,("l'apprentissage du cerveau est comptabilisé", TestNpcBrainLearning)
            ,("les expériences MLP entraînées sont archivées de façon compacte", TestMlpTrainingArchive)
            ,("le résultat d'une réaction alimente l'apprentissage", TestReactionOutcomeFeedsLearning)
            ,("la position du véhicule suit le trajet", TestVehiclePositionIsSynchronized)
            ,("une route congestionnée peut changer d'itinéraire", TestCongestionCanChangeRoute)
            ,("la sauvegarde restaure les états mutables", TestPersistenceRestoresMutableState)
            ,("la sauvegarde restaure le journal et les mémoires", TestPersistenceRestoresJournalAndKnowledge)
            ,("la sauvegarde restaure les trajets et signalements", TestPersistenceRestoresMobilityAndTracking)
            ,("la sauvegarde restaure les absences et incidents", TestPersistenceRestoresAbsenceAndIncidents)
            ,("une simulation rechargée rejoue le même futur", TestPersistenceReplaysSameFuture)
            ,("les routines conduisent les travailleurs sans fausse absence", TestRoutineMovesWorkers)
            ,("un calendrier de courses produit un achat", TestRoutinePurchase)
            ,("les loisirs produisent une présence distincte", TestRoutineLeisure)
            ,("les vacances sortent un résident sans déplacer ses biens", TestVacationLeavesAssetsInCity)
            ,("la routine et les achats sont persistants", TestPersistenceRestoresRoutineState)
            ,("les déplacements produisent des flux locaux", TestCityFlowProducesLocalEvents)
            ,("les flux alimentent la mémoire des observateurs proches", TestFlowFeedsNearbyMemory)
            ,("un emploi actif est historisé dès le départ", TestEmploymentHistoryIsSeeded)
            ,("la fin d'emploi nettoie les liens et le calendrier", TestEndEmployment)
            ,("un ancien employé peut proposer une information", TestFormerEmployeeCanCreateOffer)
            ,("une information achetée devient une mémoire du payeur", TestPaidInformationCreatesMemory)
            ,("la cognition expose les mémoires au MLP", TestCognitionReadsInformationMemory)
            ,("une offre sans ancien emploi correspondant est refusée", TestInvalidInformationOfferRejected)
            ,("les flux et le marché d'information sont persistants", TestPersistenceRestoresFlowsAndInformation)
            ,("l'initialisation des flux ne fabrique pas d'événement", TestFlowInitializationIsSilent)
            ,("un lieu inchangé ne produit pas de doublon", TestFlowDoesNotDuplicateWithoutMovement)
            ,("un changement de lieu produit exactement un départ et une arrivée", TestFlowProducesOneDepartureAndArrival)
            ,("les occupants sont triés et comptés", TestFlowOccupantsAreDeterministic)
            ,("les occupants changent après un déplacement", TestFlowOccupancyChangesAfterMovement)
            ,("les flux de vacances sortent et ramènent un résident", TestVacationProducesFlow)
            ,("un flux local reste privé dans le journal des connaissances", TestFlowIsPrivate)
            ,("un observateur à l'ancien lieu voit le départ", TestDepartureIsSeenAtOldLocation)
            ,("un observateur extérieur ne voit pas un flux local", TestFlowIsNotSeenFromElsewhere)
            ,("des arrivées simultanées restent distinctes en mémoire", TestSimultaneousArrivalsRemainDistinct)
            ,("la séquence locale des flux est croissante", TestFlowSequenceIsMonotonic)
            ,("une fin d'emploi inconnue est refusée", TestEndUnknownEmploymentRejected)
            ,("une fin d'emploi est idempotente côté monde", TestEndEmploymentIsNotDuplicated)
            ,("un ancien emploi est conservé après une fin d'emploi", TestEndedEmploymentRemainsInHistory)
            ,("un emploi terminé n'est plus membre de l'organisation", TestEndedEmploymentLeavesOrganization)
            ,("le calendrier conserve les repas après une fin d'emploi", TestEndEmploymentKeepsNonWorkSchedule)
            ,("un vendeur encore employé ne peut pas vendre son accès", TestActiveEmployeeCannotSellFormerEmployment)
            ,("une cible sans emploi ne peut pas être renseignée par ce marché", TestTargetWithoutWorkplaceRejected)
            ,("un ancien emploi dans un autre lieu est insuffisant", TestFormerEmploymentAtOtherPlaceRejected)
            ,("les offres gratuites sont acceptées", TestFreeInformationOffer)
            ,("un prix négatif est refusé", TestNegativeInformationPriceRejected)
            ,("un sujet ou résumé vide est refusé", TestEmptyInformationOfferRejected)
            ,("les vendeurs et cibles inconnus sont refusés", TestUnknownInformationPartiesRejected)
            ,("les offres reçoivent des identifiants uniques", TestInformationOfferIdsAreUnique)
            ,("la création d'une offre ne débite personne", TestOfferCreationDoesNotMoveMoney)
            ,("les fonds insuffisants bloquent un achat", TestInsufficientFundsBlockPurchase)
            ,("un acheteur ne peut pas acheter sa propre offre", TestSelfInformationPurchaseRejected)
            ,("un achat déjà réalisé ne peut pas être rejoué", TestInformationOfferCannotBeResold)
            ,("un achat gratuit produit quand même une transaction", TestFreeInformationPurchase)
            ,("la cible ne reçoit pas le secret de l'information achetée", TestPaidInformationStaysFromTarget)
            ,("une transaction conserve le lieu de l'information", TestPaidInformationKeepsWorkplace)
            ,("la fiabilité d'une offre ancienne diminue", TestOldInformationReliabilityDecreases)
            ,("les séquences du marché reprennent après restauration", TestInformationSequencesContinueAfterRestore)
            ,("une offre non vendue est persistante", TestUnpurchasedOfferPersists)
            ,("une offre vendue reste indisponible après restauration", TestPurchasedOfferPersistsAsUnavailable)
            ,("un flux n'est pas republié après restauration", TestFlowIsNotRepublishedAfterRestore)
            ,("la perception expose les flux mémorisés", TestCognitionReadsFlowMemory)
            ,("les profils comportementaux restent bornés", TestBehaviorProfilesAreBounded)
            ,("la variabilité désactivée reste parfaitement stable", TestDisabledVariabilityIsStable)
            ,("la variabilité est reproductible avec une même graine", TestVariabilityIsReproducible)
            ,("une observance nulle ignore une activité optionnelle", TestZeroComplianceSkipsOptionalActivity)
            ,("une observance totale conserve une activité optionnelle", TestFullComplianceKeepsOptionalActivity)
            ,("une ponctualité nulle impose le retard maximal", TestZeroPunctualityUsesMaximumDelay)
            ,("une ponctualité totale ne retarde pas le départ", TestFullPunctualityHasNoDelay)
            ,("une fiabilité d'achat nulle renonce à l'achat", TestZeroPurchaseReliabilitySkipsPurchase)
            ,("une fiabilité d'achat totale autorise l'achat", TestFullPurchaseReliabilityAllowsPurchase)
            ,("un PNJ peut manquer une activité et adapter son plan", TestNpcCanMissActivityAndAdapt)
            ,("un retard est mémorisé par le PNJ", TestNpcDelayIsRemembered)
            ,("un itinéraire bloqué crée une perturbation adaptative", TestBlockedRouteCreatesAdaptation)
            ,("l'adaptation récupère progressivement", TestAdaptationRecovers)
            ,("les profils et adaptations sont persistants", TestBehaviorStatePersists)
            ,("la configuration de variabilité est persistante", TestVariabilityConfigurationPersists)
            ,("l'exécuteur autonome avance et rapporte le monde", TestAutonomousRunnerAdvancesAndReports)
            ,("l'exécuteur autonome est rejouable avec la même graine", TestAutonomousRunnerIsReproducible)
            ,("les rapports autonomes exposent les adaptations", TestAutonomousRunnerReportsAdaptationMetrics)
            ,("les rapports autonomes exposent les services institutionnels", TestAutonomousRunnerReportsInstitutions)
            ,("le journal autonome contient chaque tick et événement", TestWorldTraceWritesTicksAndEvents)
            ,("le journal autonome est rejouable à l'identique", TestWorldTraceIsReproducible)
            ,("la ville étendue contient des profils déviants et des territoires", TestExpandedCityContainsDeviance)
            ,("le réseau routier étendu reste connecté", TestExpandedRoadNetworkIsConnected)
            ,("la signalisation est lisible depuis un segment", TestTrafficSignsAreReadable)
            ,("les activités criminelles émergent d'un point occupé", TestCriminalActivityEmerges)
            ,("un conducteur déviant peut enfreindre la signalisation et provoquer un accident", TestDeviantDriverCanCauseAccident)
            ,("des points de vente proches peuvent déclencher un conflit territorial", TestNearbyCrimePointsCanConflict)
            ,("les états de déviance sont persistants", TestDevianceStatePersists)
            ,("un salaire est payé depuis la trésorerie de l'employeur", TestWageIsPaid)
            ,("un loyer est prélevé au début de la semaine", TestRentIsPaid)
            ,("un loyer impayé devient un arriéré", TestRentCreatesArrears)
            ,("la consommation vide le stock alimentaire", TestFoodConsumption)
            ,("un stock alimentaire bas déclenche le ravitaillement", TestFoodNeedTriggersShopping)
            ,("un besoin de produit générique trouve son fournisseur", TestGenericProductNeedTriggersSupplier)
            ,("une vente de drogue exige demande argent stock et présence", TestDrugSaleRequiresEconomicState)
            ,("une demande sans argent ne déclenche pas de vente", TestDrugSaleNeedsSolvency)
            ,("les décisions économiques sont reproductibles sans tirage", TestEconomicResolutionIsDeterministic)
            ,("les états économiques sont persistants", TestEconomicStatePersists)
            ,("les stocks économiques appartiennent à chaque PNJ", TestEconomicStateIsPerResident)
            ,("les loyers sont indépendants dans un même foyer", TestRentIsPerResident)
            ,("les relations sociales sont orientées et bornées", TestSocialRelationsAreDirectedAndBounded)
            ,("un signalement dégrade l'opinion du PNJ signalé", TestReportingChangesTargetOpinion)
            ,("un événement social générique utilise le même moteur", TestGenericSocialEventUsesSameEngine)
            ,("les impacts sociaux restent bornés après accumulation", TestSocialImpactsStayBounded)
            ,("les impacts sociaux sont persistants", TestSocialStatePersists)
            ,("la cognition publie des conséquences sociales", TestCognitionPublishesSocialConsequences)
            ,("une règle causale programme une conséquence différée", TestCausalRuleSchedulesDelayedConsequence)
            ,("un événement causal conserve son parent et sa chaîne", TestCausalEventKeepsAncestry)
            ,("un événement causal identique n'est pas dupliqué", TestCausalEventIsDeduplicated)
            ,("la pénurie produit une conséquence dans le runtime", TestRuntimePublishesCausalConsequence)
            ,("la file causale est persistante", TestCausalQueuePersists)
            ,("un événement visible produit des réactions individuelles", TestVisibleEventProducesIndividualReactions)
            ,("un événement invisible ne produit pas de réaction", TestInvisibleEventProducesNoReaction)
            ,("une réaction conserve le parent de l'événement perçu", TestReactionKeepsPerceivedEventParent)
            ,("les réactions sont persistantes", TestReactionStatePersists)
            ,("une conséquence causale modifie l'état individuel", TestCausalConsequenceChangesResidentState)
            ,("une conséquence de vigilance est idempotente", TestVigilanceConsequenceIsIdempotent)
            ,("un dispatch causal crée une intervention", TestEmergencyConsequenceCreatesIncident)
            ,("les conséquences appliquées sont persistantes", TestConsequenceStatePersists)
            ,("le cerveau de réaction choisit une intention accessible", TestReactionBrainChoosesAccessibleReaction)
            ,("l'apprentissage du cerveau de réaction est persistant", TestReactionBrainLearningPersists)
            ,("un événement injecté traverse toute la chaîne", TestInjectedEventTraversesWorldChain)
            ,("une fuite adapte le plan du PNJ", TestFleeReactionAdaptsPlan)
            ,("un signalement de réaction crée une intervention", TestReactionReportCreatesIncident)
            ,("un lieu évité est persistant", TestAvoidedLocationPersists)
            ,("un lieu évité déclenche une replanification de routine", TestAvoidedLocationReplansRoutine)
            ,("une sémantique ajoutée au monde pilote les réactions", TestWorldSemanticDrivesReaction)
            ,("le validateur bloque une réaction sans capacité", TestReactionValidatorBlocksMissingCapability)
        };

        var results = new List<SimulationTestResult>();
        foreach (var test in tests)
        {
            try
            {
                test.Test();
                results.Add(new SimulationTestResult(test.Name, true, "OK"));
            }
            catch (Exception exception)
            {
                results.Add(new SimulationTestResult(test.Name, false, exception.Message));
            }
        }
        return results;
    }

    private static void TestCityIsValid()
    {
        var city = SeedCity.Create();
        Assert(city.Validate().Count == 0, string.Join("; ", city.Validate()));
        Assert(city.Buildings.Count >= 20, "La ville doit contenir au moins 20 bâtiments.");
        Assert(city.Residents.Count >= 15, "La ville doit contenir au moins 15 habitants.");
    }

    private static void TestResidentsHaveHomes()
    {
        var city = SeedCity.Create();
        foreach (var resident in city.Residents.Values)
        {
            Assert(city.Households.ContainsKey(resident.HouseholdId), $"Foyer absent pour {resident.Id}.");
            Assert(city.Buildings.ContainsKey(resident.HomeBuildingId), $"Domicile absent pour {resident.Id}.");
        }
    }

    private static void TestWorkersHaveWorkplaces()
    {
        var city = SeedCity.Create();
        var nonWorkers = new[] { OccupationKind.Retired, OccupationKind.Unemployed };
        foreach (var resident in city.Residents.Values)
            if (!nonWorkers.Contains(resident.Occupation))
                Assert(resident.WorkplaceBuildingId is not null, $"Lieu de travail absent pour {resident.Id}.");
    }

    private static void TestHouseholdsAreConsistent()
    {
        var city = SeedCity.Create();
        foreach (var household in city.Households.Values)
            foreach (var residentId in household.ResidentIds)
                Assert(city.Residents[residentId].HouseholdId == household.Id, $"Foyer incohérent pour {residentId}.");
    }

    private static void TestVehiclesAreConsistent()
    {
        var city = SeedCity.Create();
        foreach (var vehicle in city.Vehicles.Values)
        {
            Assert(city.Residents.ContainsKey(vehicle.OwnerId), $"Propriétaire absent pour {vehicle.Id}.");
            Assert(city.Buildings.ContainsKey(vehicle.HomeBuildingId), $"Garage absent pour {vehicle.Id}.");
            Assert(vehicle.CurrentLocationId == vehicle.HomeBuildingId, $"Position initiale incorrecte pour {vehicle.Id}.");
        }
    }

    private static void TestRelationshipsAreConsistent()
    {
        var city = SeedCity.Create();
        foreach (var relationship in city.Relationships.Values)
        {
            Assert(city.Residents.ContainsKey(relationship.SourceResidentId), "Source de relation inconnue.");
            Assert(city.Residents.ContainsKey(relationship.TargetResidentId), "Cible de relation inconnue.");
            Assert(city.Residents[relationship.SourceResidentId].RelationshipIds.Contains(relationship.Id), "Relation absente de la source.");
            Assert(city.Residents[relationship.TargetResidentId].RelationshipIds.Contains(relationship.Id), "Relation absente de la cible.");
        }
    }

    private static void TestOrganizationsAreConsistent()
    {
        var city = SeedCity.Create();
        foreach (var organization in city.Organizations.Values)
        {
            Assert(city.Buildings.ContainsKey(organization.BuildingId), $"Bâtiment absent pour {organization.Id}.");
            foreach (var memberId in organization.MemberIds)
                Assert(city.Residents.ContainsKey(memberId), $"Membre absent pour {organization.Id}.");
        }
    }

    private static void TestObjectsAreConsistent()
    {
        var city = SeedCity.Create();
        foreach (var cityObject in city.Objects.Values)
        {
            Assert(city.Buildings.ContainsKey(cityObject.LocationId), $"Lieu absent pour {cityObject.Id}.");
            Assert(city.Buildings[cityObject.LocationId].ObjectIds.Contains(cityObject.Id), $"Objet non répertorié dans son bâtiment : {cityObject.Id}.");
        }
    }

    private static void TestWorkRoutine()
    {
        var city = SeedCity.Create();
        var alice = city.Residents["res-alice"];
        var atNine = alice.Schedule.Find(WeekdayMask.Monday, 9 * 60);
        Assert(atNine?.Activity == ActivityKind.Work, "Alice ne travaille pas à 09:00.");
        Assert(atNine?.LocationId == "bank-centre", "Alice ne travaille pas à la banque.");
    }

    private static void TestFoodRoutines()
    {
        var city = SeedCity.Create();
        foreach (var resident in city.Residents.Values)
        {
            Assert(resident.Schedule.Entries.Any(entry => entry.Activity == ActivityKind.Breakfast), $"Petit-déjeuner absent pour {resident.Id}.");
            Assert(resident.Schedule.Entries.Any(entry => entry.Activity == ActivityKind.Dinner), $"Dîner absent pour {resident.Id}.");
            Assert(resident.Schedule.Entries.Any(entry => entry.Activity == ActivityKind.GroceryShopping), $"Courses absentes pour {resident.Id}.");
        }
    }

    private static void TestEmergencyServices()
    {
        var city = SeedCity.Create();
        foreach (var id in new[] { "police-station", "fire-station", "hospital" })
        {
            var service = city.Buildings[id];
            Assert(service.OpenToPublic && service.OpeningMinute == 0 && service.ClosingMinute == 24 * 60, $"Service non continu : {id}.");
        }
    }

    private static void TestPublicAccessWindow()
    {
        var bank = SeedCity.Create().Buildings["bank-centre"];
        Assert(bank.OpenToPublic, "La banque doit être accessible au public pendant ses horaires.");
        Assert(bank.OpeningMinute == 9 * 60 && bank.ClosingMinute == 17 * 60, "Horaires publics de la banque incorrects.");
    }

    private static void TestClosedAccessWindow()
    {
        var bank = SeedCity.Create().Buildings["bank-centre"];
        Assert(!IsOpen(bank, 22 * 60), "La banque devrait être fermée à 22:00.");
        Assert(IsOpen(bank, 10 * 60), "La banque devrait être ouverte à 10:00 pour les employés et clients.");
    }

    private static void TestHighValueObjects()
    {
        var city = SeedCity.Create();
        var highValue = city.Objects.Values.Where(item => item.Value >= 10000m).ToArray();
        Assert(highValue.Length >= 3, "Il faut plusieurs cibles de valeur.");
        foreach (var item in highValue)
                Assert(city.Buildings[item.LocationId].Security is SecurityLevel.High or SecurityLevel.Critical, $"Cible peu protégée : {item.Id}.");
    }

    private static void TestPublicAccessRoute()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.PublicAccess);
        var result = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.PublicAccess, 10 * 60, abilities);
        Assert(result.Allowed && !result.AlarmRaised, "L'accès public devrait fonctionner à 10:00.");
    }

    private static void TestPublicAccessDeniedWhenClosed()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.PublicAccess);
        var result = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.PublicAccess, 20 * 60, abilities);
        Assert(!result.Allowed, "L'accès public devrait être refusé à 20:00.");
    }

    private static void TestCredentialRoute()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.EmployeeCredential);
        abilities.KnownCredentialIds.Add("bank-centre");
        var result = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.EmployeeCredential, 2 * 60, abilities);
        Assert(result.Allowed && !result.AlarmRaised, "Une identité professionnelle devrait fonctionner sans alarme.");
    }

    private static void TestSocialEngineeringRoute()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.SocialEngineering);
        var result = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.SocialEngineering, 9 * 60, abilities);
        Assert(result.Allowed && result.EvidenceCreated, "La manipulation sociale doit être possible mais laisser un risque.");
    }

    private static void TestDisguiseRoute()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.Disguise);
        var result = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.Disguise, 22 * 60, abilities);
        Assert(result.Allowed && result.EvidenceCreated && !result.AlarmRaised, "Le déguisement doit créer une trace sans déclencher automatiquement l'alarme.");
    }

    private static void TestLockpickingRoute()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.Lockpicking);
        var result = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.Lockpicking, 2 * 60, abilities);
        Assert(result.Allowed && result.EvidenceCreated, "Le crochetage doit exploiter la serrure définie.");
    }

    private static void TestServiceEntryRoute()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.ServiceEntry);
        var result = GameplayRules.EvaluateAccess(city, "warehouse-industrial", AccessMethod.ServiceEntry, 3 * 60, abilities);
        Assert(result.Allowed, "L'entrée de service de l'entrepôt doit être exploitable.");
    }

    private static void TestForceRoute()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.Force);
        var result = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.Force, 3 * 60, abilities);
        Assert(result.Allowed && result.AlarmRaised && result.EvidenceCreated, "Le forçage doit réussir mais déclencher alarme et traces.");
    }

    private static void TestSurveillanceBlindSpotRoute()
    {
        var city = SeedCity.Create();
        var abilities = new PlayerCapabilities();
        abilities.AccessMethods.Add(AccessMethod.SurveillanceBlindSpot);
        var denied = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.SurveillanceBlindSpot, 3 * 60, abilities);
        Assert(!denied.Allowed, "Un angle mort ne doit pas exister tant que les caméras sont actives.");
        abilities.BypassedDeviceIds.Add("bank-camera-front");
        abilities.BypassedDeviceIds.Add("bank-camera-vault");
        var allowed = GameplayRules.EvaluateAccess(city, "bank-centre", AccessMethod.SurveillanceBlindSpot, 3 * 60, abilities);
        Assert(allowed.Allowed && !allowed.EvidenceCreated, "Les caméras neutralisées doivent ouvrir l'approche discrète.");
    }

    private static void TestMissingCapability()
    {
        var result = GameplayRules.EvaluateAccess(SeedCity.Create(), "bank-centre", AccessMethod.Force, 3 * 60, new PlayerCapabilities());
        Assert(!result.Allowed && !result.AlarmRaised, "Une capacité absente doit bloquer l'action avant ses conséquences.");
    }

    private static void TestScheduler()
    {
        var scheduler = new TimeScheduler();
        var profile = new NpcProfile("test", "Test", "section", "neutre", 0, 0, 1, 10, 30);
        scheduler.Register(profile);
        Assert(!scheduler.Due(29).Any(), "Un PNJ ne doit pas être dû avant son horaire.");
        Assert(scheduler.Due(30).Single().Id == "test", "Le PNJ doit être dû à son horaire.");
        scheduler.Schedule("test", 60);
        Assert(!scheduler.Due(30).Any(), "Le PNJ doit être reprogrammé.");
    }

    private static void TestCacheReuse()
    {
        var cache = new MlpDecisionCache();
        var context = CreateContext();
        var decision = CreateDecision(context);
        cache.Store(decision);
        Assert(cache.TryGet(context, 10) is not null, "Le contexte devrait être trouvé dans le cache.");
        Assert(cache.Hits == 1 && cache.Misses == 0, "Les compteurs du cache sont incorrects.");
    }

    private static void TestCacheInvalidation()
    {
        var cache = new MlpDecisionCache();
        var context = CreateContext();
        cache.Store(CreateDecision(context));
        cache.Invalidate(_ => true);
        Assert(cache.TryGet(context, 10) is null, "Le contexte invalidé ne doit pas être réutilisé.");
        Assert(cache.Misses == 1, "L'invalidation doit produire un cache miss.");
    }

    private static void TestCallConflict()
    {
        var resolver = new ActionConflictResolver();
        var first = resolver.Resolve(TestProfile("one"), new ProposedAction(NpcActionKind.CallPerson, TargetNpcId: "target"));
        var second = resolver.Resolve(TestProfile("two"), new ProposedAction(NpcActionKind.CallPerson, TargetNpcId: "target"));
        Assert(first.Resolution == ActionResolution.Accepted, "Le premier appel doit être accepté.");
        Assert(second.Resolution == ActionResolution.Delayed, "Le second appel doit être retardé.");
    }

    private static void TestInvestigationConflict()
    {
        var resolver = new ActionConflictResolver();
        var first = resolver.Resolve(TestProfile("one"), new ProposedAction(NpcActionKind.Investigate));
        var second = resolver.Resolve(TestProfile("two"), new ProposedAction(NpcActionKind.Investigate));
        Assert(first.Resolution == ActionResolution.Accepted, "La première enquête doit être acceptée.");
        Assert(second.Resolution == ActionResolution.Refused, "La seconde enquête doit être refusée.");
    }

    private static void TestLocationConflict()
    {
        var resolver = new ActionConflictResolver();
        resolver.Resolve(TestProfile("one"), new ProposedAction(NpcActionKind.OccupyLocation, TargetLocationId: "office"));
        var second = resolver.Resolve(TestProfile("two"), new ProposedAction(NpcActionKind.OccupyLocation, TargetLocationId: "office"));
        Assert(second.Resolution == ActionResolution.Transformed && second.Action.Kind == NpcActionKind.Wait, "L'occupation concurrente doit devenir une attente.");
    }

    private static void TestIndividualVariation()
    {
        var context = CreateContext();
        var decision = CreateDecision(context);
        var variation = new IndividualDecisionVariation();
        var first = variation.Apply(TestProfile("same"), decision, 10);
        var second = variation.Apply(TestProfile("same"), decision, 10);
        Assert(first.DelayMinutes == second.DelayMinutes && first.Action == second.Action, "La variation doit être reproductible.");
    }

    private static void TestIndividualVariationSeparatesTurns()
    {
        var context = CreateContext();
        var decision = CreateDecision(context);
        var variation = new IndividualDecisionVariation();
        var delays = new[] { "a", "b", "c", "d" }.Select(id => variation.Apply(TestProfile(id), decision, 10).DelayMinutes).Distinct().Count();
        Assert(delays >= 2, "Les PNJ ne doivent pas tous agir au même moment.");
    }

    private static void TestQuietOperation()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Lockpicking);
        var plan = new OperationPlan("op-quiet", "bank-centre", "bank-cash-desk", AccessMethod.Lockpicking, "house-north-01", ExtractionMethod.HiddenRoute, 2 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 2 * 60, capabilities);
        Assert(operation.Enter(city, 2 * 60).Success, "L'entrée discrète devrait réussir.");
        Assert(operation.SecureObjective(city, 2 * 60 + 10).Success, "La prise de l'objectif devrait réussir.");
        var extraction = operation.Extract(city, 2 * 60 + 20);
        Assert(extraction.Success && operation.Phase == OperationPhase.Completed, "L'extraction discrète devrait terminer l'opération.");
        Assert(!operation.AlarmRaised, "Une opération discrète ne doit pas déclencher l'alarme.");
    }

    private static void TestOperationClosedEntry()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.PublicAccess);
        var plan = new OperationPlan("op-closed", "bank-centre", "bank-cash-desk", AccessMethod.PublicAccess, "house-north-01", ExtractionMethod.HiddenRoute, 20 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 20 * 60, capabilities);
        var result = operation.Enter(city, 20 * 60);
        Assert(!result.Success && operation.Phase == OperationPhase.Failed, "L'accès public nocturne doit échouer.");
    }

    private static void TestForcedOperation()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Force);
        var plan = new OperationPlan("op-force", "bank-centre", "bank-cash-desk", AccessMethod.Force, "house-north-01", ExtractionMethod.EmergencyRoute, 3 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 3 * 60, capabilities);
        Assert(operation.Enter(city, 3 * 60).Success, "Le forçage doit permettre l'entrée.");
        Assert(operation.AlarmRaised && operation.EvidenceCreated, "Le forçage doit conserver alarme et traces.");
        Assert(operation.SecureObjective(city, 3 * 60 + 10).Success, "L'objectif doit rester récupérable malgré l'alarme.");
    }

    private static void TestExtractionBeforeObjective()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Lockpicking);
        var plan = new OperationPlan("op-early-exit", "bank-centre", "bank-cash-desk", AccessMethod.Lockpicking, "house-north-01", ExtractionMethod.HiddenRoute, 2 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 2 * 60, capabilities);
        Assert(operation.Enter(city, 2 * 60).Success, "L'entrée devrait réussir.");
        var result = operation.Extract(city, 2 * 60 + 5);
        Assert(!result.Success && operation.Phase == OperationPhase.Inside, "L'extraction prématurée doit être refusée sans faire échouer l'opération.");
    }

    private static void TestVehicleExtractionRequirement()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Lockpicking);
        var plan = new OperationPlan("op-vehicle", "bank-centre", "bank-cash-desk", AccessMethod.Lockpicking, "house-north-01", ExtractionMethod.Vehicle, 2 * 60, new[] { "res-quentin" });
        var operation = new OperationRun(plan, 1, 2 * 60, capabilities);
        Assert(operation.Enter(city, 2 * 60).Success, "L'entrée devrait réussir.");
        Assert(operation.SecureObjective(city, 2 * 60 + 10).Success, "L'objectif devrait être sécurisé.");
        var result = operation.Extract(city, 2 * 60 + 20);
        Assert(!result.Success && operation.Phase == OperationPhase.Failed, "Une extraction en véhicule sans véhicule doit échouer.");
    }

    private static void TestMissingObjective()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Lockpicking);
        var plan = new OperationPlan("op-missing", "bank-centre", "unknown-object", AccessMethod.Lockpicking, "house-north-01", ExtractionMethod.HiddenRoute, 2 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 2 * 60, capabilities);
        Assert(operation.Enter(city, 2 * 60).Success, "L'entrée devrait réussir avant la recherche de l'objectif.");
        var result = operation.SecureObjective(city, 2 * 60 + 10);
        Assert(!result.Success && operation.Phase == OperationPhase.Failed, "Un objectif absent doit faire échouer l'opération.");
    }

    private static void TestOperationHistory()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Lockpicking);
        var plan = new OperationPlan("op-history", "bank-centre", "bank-cash-desk", AccessMethod.Lockpicking, "house-north-01", ExtractionMethod.HiddenRoute, 2 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 2 * 60, capabilities);
        operation.Enter(city, 2 * 60);
        operation.SecureObjective(city, 2 * 60 + 10);
        operation.Extract(city, 2 * 60 + 20);
        Assert(operation.Events.Select(worldEvent => worldEvent.Type).SequenceEqual(new[] { "operation_entered", "objective_secured", "extraction_started", "operation_completed" }), "L'historique de l'opération est incomplet ou mal ordonné.");
    }

    private static void TestAlarmCreatesIncident()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Force);
        var plan = new OperationPlan("op-alarm", "bank-centre", "bank-cash-desk", AccessMethod.Force, "house-north-01", ExtractionMethod.EmergencyRoute, 3 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 3 * 60, capabilities);
        operation.Enter(city, 3 * 60);
        var safety = new PublicSafetySystem();
        var incident = safety.ReportAlarm(operation, 3 * 60 + 1);
        Assert(incident is not null && incident.State == IncidentState.Reported, "Une alarme doit créer un incident signalé.");
    }

    private static void TestPoliceResponseDelay()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Force);
        var plan = new OperationPlan("op-delay", "bank-centre", "bank-cash-desk", AccessMethod.Force, "house-north-01", ExtractionMethod.EmergencyRoute, 3 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 3 * 60, capabilities);
        operation.Enter(city, 3 * 60);
        var safety = new PublicSafetySystem();
        var incident = safety.ReportAlarm(operation, 3 * 60);
        safety.Advance(3 * 60 + 4);
        Assert(incident?.State == IncidentState.Reported, "La police ne doit pas être arrivée avant le délai.");
        safety.Advance(3 * 60 + 5);
        Assert(incident?.State == IncidentState.Dispatched, "La police doit être envoyée après le délai.");
    }

    private static void TestIncidentClosure()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Force);
        var plan = new OperationPlan("op-close", "bank-centre", "bank-cash-desk", AccessMethod.Force, "house-north-01", ExtractionMethod.EmergencyRoute, 3 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 3 * 60, capabilities);
        operation.Enter(city, 3 * 60);
        var safety = new PublicSafetySystem();
        var incident = safety.ReportAlarm(operation, 3 * 60);
        safety.Advance(3 * 60 + 10);
        safety.Close(incident!.Id);
        Assert(incident.State == IncidentState.Closed, "Un incident arrivé doit pouvoir être clôturé.");
    }

    private static void TestQuietOperationNoIncident()
    {
        var city = SeedCity.Create();
        var capabilities = new PlayerCapabilities();
        capabilities.AccessMethods.Add(AccessMethod.Lockpicking);
        var plan = new OperationPlan("op-no-alarm", "bank-centre", "bank-cash-desk", AccessMethod.Lockpicking, "house-north-01", ExtractionMethod.HiddenRoute, 2 * 60, new[] { "res-bruno" });
        var operation = new OperationRun(plan, 1, 2 * 60, capabilities);
        operation.Enter(city, 2 * 60);
        var safety = new PublicSafetySystem();
        Assert(safety.ReportAlarm(operation, 2 * 60) is null && safety.Incidents.Count == 0, "Une opération silencieuse ne doit pas signaler d'incident.");
    }

    private static void TestAbsenceEscalation()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.TrySet("resident", "res-alice", "handcuffed", "true", out _);
        runtime.Advance(35);
        var types = runtime.Absence.Events.Select(worldEvent => worldEvent.Type).ToArray();
        var intents = runtime.Cognition.Actions.Select(action => action.Intent).Distinct().ToArray();
        Assert(types.SequenceEqual(new[] { "absence_detected" }), "Le système du monde ne doit produire que le fait initial d'absence.");
        Assert(intents.SequenceEqual(new[] { NpcIntent.AttemptContact, NpcIntent.ContactHousehold, NpcIntent.NotifySupervisor, NpcIntent.RequestWelfareCheck }), "Les intentions cognitives doivent faire progresser l'absence.");
        Assert(runtime.Safety.Incidents.Count == 1, "Un seul incident de vérification doit être créé.");
    }

    private static void TestAbsenceAnswered()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.Advance(15);
        var absence = runtime.Absence.Cases["res-alice"];
        Assert(absence.Stage == AbsenceResponseStage.Resolved, "Une personne joignable doit résoudre son absence lorsqu'un PNJ la contacte.");
        Assert(runtime.Safety.Incidents.Count == 0, "Une absence résolue ne doit pas mobiliser la police.");
    }

    private static void TestRuntimeMutation()
    {
        var runtime = new CitySimulationRuntime();
        Assert(runtime.TrySet("resident", "res-alice", "phone", "false", out _), "La console doit modifier le téléphone.");
        Assert(runtime.TrySet("building", "bank-centre", "security", "Critical", out _), "La console doit modifier la sécurité.");
        Assert(runtime.TrySet("vehicle", "van-bruno", "available", "false", out _), "La console doit modifier la disponibilité d'un véhicule.");
        Assert(runtime.TrySet("device", "bank-camera-front", "active", "false", out _), "La console doit modifier un dispositif.");
        Assert(runtime.TrySet("object", "bank-cash-desk", "stolen", "true", out _), "La console doit modifier un objet.");
        Assert(!runtime.TrySet("resident", "res-alice", "unknown", "true", out _), "Une propriété inconnue doit être refusée.");
    }

    private static void TestWorldObservation()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.Advance(20);
        var decision = runtime.Junctions.Think(runtime.City, runtime.Clock, "res-claire", runtime.Absence);
        Assert(decision.Candidate.ActorId == "res-claire", "L'observation doit rester attachée au PNJ demandé.");
        Assert(decision.OutputVector.Count == 4, "Le MLP doit recevoir une sortie cachée stable.");
        Assert(decision.Explanation.Contains("possibilités", StringComparison.Ordinal), "La décision doit exposer son origine candidate.");
    }

    private static void TestTransitionGeneration()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.Advance(20);
        var reader = new WorldObservationReader();
        var generator = new TransitionGenerator();
        var observation = reader.Read(runtime.City, runtime.Clock, "res-claire", runtime.Absence);
        var candidates = generator.Generate(runtime.City, runtime.Clock, observation, runtime.Absence);
        Assert(candidates.Any(candidate => candidate.Kind is TransitionKind.CallPhone or TransitionKind.ContactHousehold or TransitionKind.NotifyManager or TransitionKind.RequestPolice), "Un PNJ doit pouvoir proposer une réaction pertinente à une personne absente sans scénario dédié.");
        Assert(candidates.Any(candidate => candidate.Kind == TransitionKind.Wait), "L'attente doit toujours être une option de repli.");
    }

    private static void TestMlpChoosesCandidate()
    {
        var runtime = new CitySimulationRuntime();
        var decision = runtime.Junctions.Think(runtime.City, runtime.Clock, "res-alice", runtime.Absence);
        var observation = new WorldObservationReader().Read(runtime.City, runtime.Clock, "res-alice", runtime.Absence);
        var candidates = new TransitionGenerator().Generate(runtime.City, runtime.Clock, observation, runtime.Absence);
        Assert(candidates.Any(candidate => candidate.Id == decision.Candidate.Id), "Le MLP ne doit sélectionner qu'une transition proposée par le monde.");
        Assert(runtime.Junctions.Policy.Evaluations == 1, "Une réflexion doit incrémenter le compteur d'évaluation.");
    }

    private static void TestInvalidTransitionRejected()
    {
        var runtime = new CitySimulationRuntime();
        var observation = new WorldObservationReader().Read(runtime.City, runtime.Clock, "res-alice", runtime.Absence);
        var invalid = new TransitionCandidate("bad", TransitionKind.CallPhone, "res-alice", "unknown", Array.Empty<string>(), 1f, 0f, "invalide");
        var result = new TransitionExecutor().Execute(runtime.City, runtime.Clock, invalid, new TransitionValidator(), observation);
        Assert(!result.Accepted && result.Event is null, "Une action sortie des données du monde doit être refusée.");
    }

    private static void TestTransitionExecution()
    {
        var runtime = new CitySimulationRuntime();
        var result = runtime.Junctions.ThinkAndExecute(runtime.City, runtime.Clock, "res-alice", runtime.Absence);
        Assert(result.Accepted && result.Event?.Type.StartsWith("transition_", StringComparison.Ordinal) == true, "Une transition valide doit produire un événement.");
        Assert(runtime.Junctions.Events.Count == 1, "L'événement exécuté doit entrer dans l'historique de jonction.");
    }

    private static void TestDecisionMovementUsesWorldRule()
    {
        var runtime = new CitySimulationRuntime();
        runtime.Clock.Advance(70);
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        TransitionExecution execution = runtime.ExecuteDecision("res-alice");
        Assert(execution.Accepted && execution.Event?.ActionType == "transition", "Le déplacement doit être enregistré comme une intention de transition.");
        Assert(runtime.City.Residents["res-alice"].CurrentLocationId == "bank-centre", "La position doit être modifiée par la règle du monde, pas par l'exécuteur MLP.");
        Assert(runtime.Consequences.Events.Any(worldEvent => worldEvent.Type == "state_resident_moved"), "L'effet de déplacement doit être historisé.");
    }

    private static void TestMlpLearning()
    {
        var runtime = new CitySimulationRuntime();
        var observation = new WorldObservationReader().Read(runtime.City, runtime.Clock, "res-alice", runtime.Absence);
        var decision = runtime.Junctions.Think(runtime.City, runtime.Clock, "res-alice", runtime.Absence);
        runtime.Junctions.Policy.Learn(observation, decision, 1f);
        Assert(runtime.Junctions.Policy.LearningUpdates == 1, "L'apprentissage doit être comptabilisé.");
        Assert(runtime.City.Residents["res-alice"].CurrentLocationId == "house-north-01", "L'apprentissage ne doit pas muter directement le monde.");
    }

    private static void TestCognitiveTickObservesAbsence()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.TrySet("resident", "res-alice", "handcuffed", "true", out _);
        runtime.Advance(11);
        Assert(runtime.Clock.MinuteOfDay == 8 * 60 + 1, "Advance doit utiliser des ticks d'une minute.");
        Assert(runtime.Cognition.Actions.Any(action => action.NpcId == "res-claire" && action.TargetId == "res-alice"), "Le responsable doit percevoir l'absence de son employée.");
    }

    private static void TestCognitiveProposalDoesNotMutateWorld()
    {
        var runtime = new CitySimulationRuntime();
        MakeAliceAbsent(runtime);
        runtime.Clock.Advance(10);
        runtime.Absence.Update(runtime.City, runtime.Clock, runtime.Safety);
        AbsenceCase absence = runtime.Absence.Cases["res-alice"];
        Assert(absence.Stage == AbsenceResponseStage.Detected, "Le fait initial doit rester à l'état détecté avant traitement de l'intention.");

        IReadOnlyList<CognitiveAction> actions = runtime.Cognition.Tick(runtime.City, runtime.Clock, runtime.Absence, runtime.Safety, null);
        CognitiveAction action = actions.Single(item => item.TargetId == "res-alice");
        Assert(absence.Stage == AbsenceResponseStage.Detected, "La réflexion du MLP ne doit pas modifier l'état du monde.");
        Assert(action.Event.ActionType == "npc.intent", "La décision doit être enregistrée comme une intention générique.");

        runtime.Consequences.Apply(runtime.City, runtime.Safety, runtime.PoliceTracking, action.Event, runtime.Clock.TotalMinutes, runtime.Absence);
        Assert(absence.Stage == AbsenceResponseStage.ColleagueCalledPhone, "La règle du monde doit appliquer l'effet après publication de l'intention.");
    }

    private static void TestCognitiveProposalCarriesActionMetadata()
    {
        var runtime = new CitySimulationRuntime();
        MakeAliceAbsent(runtime);
        runtime.Advance(11);
        CognitiveAction action = runtime.Cognition.Actions.First(item => item.TargetId == "res-alice");
        Assert(action.Event.ActionParameters.TryGetValue("intent", out string? intent) && intent == action.Intent.ToString(), "L'événement doit conserver l'intention proposée.");
        Assert(!string.IsNullOrWhiteSpace(action.Event.ObservationSignature), "L'événement doit conserver la signature de l'observation.");
        Assert(runtime.Events.Events.Any(item => item.Event.EventId == action.Event.EventId && item.Event.ActionType == "npc.intent"), "Les métadonnées d'action doivent entrer dans le journal mondial.");
    }

    private static void TestWorldActionPipelineRejectsInvalidProposal()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        string? locationBefore = alice.CurrentLocationId;
        alice.Incapacitated = true;
        WorldActionProposal proposal = new(
            "npc.intent",
            "npc_intent_AttemptContact",
            alice.Id,
            "res-claire",
            alice.CurrentLocationId,
            new Dictionary<string, string> { ["intent"] = nameof(NpcIntent.AttemptContact) },
            0.9f,
            runtime.Clock.TotalMinutes,
            runtime.Clock.TotalMinutes,
            "invalid-actor",
            "Action de test");

        WorldActionExecution execution = runtime.ActionPipeline.Submit(runtime.City, runtime.Clock, proposal, 1);
        Assert(!execution.Accepted && execution.Event is null, "Une proposition impossible doit être refusée avant la création d'un événement.");
        Assert(alice.CurrentLocationId == locationBefore, "Le refus d'une proposition ne doit pas muter le monde.");
    }

    private static void TestWorldRuleRejectsStaleIntent()
    {
        var runtime = new CitySimulationRuntime();
        MakeAliceAbsent(runtime);
        runtime.Advance(11);
        AbsenceCase absence = runtime.Absence.Cases["res-alice"];
        Assert(absence.Stage == AbsenceResponseStage.ColleagueCalledPhone, "Le premier effet doit faire progresser l'absence.");
        int consequenceCount = runtime.Consequences.Events.Count;
        WorldEvent staleIntent = new(99, runtime.Clock.Day, runtime.Clock.MinuteOfDay, "npc_intent_AttemptContact", "res-claire", "res-alice", "Intention périmée.", false)
        {
            EventId = "action-stale-intent",
            ActionType = "npc.intent",
            ActionParameters = new Dictionary<string, string> { ["intent"] = nameof(NpcIntent.AttemptContact) }
        };
        runtime.Consequences.Apply(runtime.City, runtime.Safety, runtime.PoliceTracking, staleIntent, runtime.Clock.TotalMinutes, runtime.Absence);
        Assert(absence.Stage == AbsenceResponseStage.ColleagueCalledPhone, "Une intention obsolète ne doit pas réécrire l'état courant.");
        Assert(runtime.Consequences.Events.Count == consequenceCount + 1 && runtime.Consequences.Events.Last().Type == "action_refused", "Le refus doit être historisé comme un résultat de règle.");
    }

    private static void TestCognitiveIntentProgression()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.TrySet("resident", "res-alice", "handcuffed", "true", out _);
        runtime.Advance(22);
        var intents = runtime.Cognition.Actions.Where(action => action.TargetId == "res-alice").Select(action => action.Intent).Distinct().ToArray();
        Assert(intents.Contains(NpcIntent.AttemptContact), "La première interprétation doit tenter un contact.");
        Assert(intents.Contains(NpcIntent.NotifySupervisor), "Une anomalie persistante doit faire évoluer l'intention vers la hiérarchie.");
    }

    private static void TestCognitiveContactResolvesAbsence()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.Advance(11);
        Assert(runtime.Absence.Cases["res-alice"].Stage == AbsenceResponseStage.Resolved, "Un appel cognitif doit résoudre une absence si Alice peut répondre.");
        Assert(runtime.Safety.Incidents.Count == 0, "Une absence résolue ne doit pas créer d'incident.");
    }

    private static void TestReturnToWorkResolvesFalseAlarm()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.Advance(10);
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.Advance(10);
        Assert(runtime.Absence.Cases["res-alice"].Stage == AbsenceResponseStage.Resolved, "Le retour observé au travail doit résoudre la fausse alerte.");
        Assert(runtime.Absence.Events.Any(worldEvent => worldEvent.Type == "absence_resolved"), "La résolution factuelle doit être historisée.");
    }

    private static void TestReportedAbsenceDoesNotCreateCase()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "reported-absence", "true", out _);
        runtime.Advance(20);
        Assert(runtime.Absence.Cases.Count == 0, "Une absence déclarée doit être distinguée d'une anomalie.");
    }

    private static void TestPhoneDisabledChangesPerception()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "phone", "false", out _);
        runtime.Advance(12);
        Assert(runtime.Absence.Cases["res-alice"].Stage != AbsenceResponseStage.Resolved, "Un téléphone coupé ne doit pas simuler une réponse.");
        Assert(runtime.Cognition.Actions.Any(action => action.TargetId == "res-alice"), "L'absence doit rester perceptible malgré le téléphone coupé.");
    }

    private static void TestAbsenceDoesNotDuplicate()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.TrySet("resident", "res-alice", "handcuffed", "true", out _);
        runtime.Advance(30);
        Assert(runtime.Absence.Cases.Count == 1, "Une même anomalie doit conserver un seul dossier.");
        Assert(runtime.Safety.Incidents.Count == 1, "Une vérification doit créer un seul incident.");
    }

    private static void TestUnrelatedNpcDoesNotReact()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.Advance(12);
        Assert(runtime.Cognition.Actions.All(action => action.NpcId == "res-claire"), "Seul un PNJ ayant une relation professionnelle pertinente doit réagir dans ce cas.");
    }

    private static void TestRoutePlanning()
    {
        var runtime = new CitySimulationRuntime();
        var route = runtime.Roads.FindRoute("house-north-01", "police-station");
        Assert(route is not null && route.Locations.First() == "house-north-01" && route.Locations.Last() == "police-station", "Le réseau doit relier le domicile au commissariat.");
    }

    private static void TestTrafficChangesRouteCost()
    {
        var runtime = new CitySimulationRuntime();
        var clear = runtime.Roads.FindRoute("house-north-01", "bank-centre")!;
        foreach (RoadSegment segment in runtime.Roads.Segments.Values) segment.TrafficDensity = 1f;
        var congested = runtime.Roads.FindRoute("house-north-01", "bank-centre")!;
        Assert(congested.EstimatedMinutes > clear.EstimatedMinutes, "La congestion doit augmenter le coût de déplacement.");
    }

    private static void TestVehicleTripProgress()
    {
        var runtime = new CitySimulationRuntime();
        var trip = runtime.Traffic.Start("sedan-alice", "house-north-01", "bank-centre", runtime.Clock.TotalMinutes);
        Assert(trip is not null, "Le véhicule doit pouvoir démarrer un trajet.");
        runtime.Advance(trip!.Route.EstimatedMinutes);
        Assert(trip.Completed && trip.CurrentLocationId == "bank-centre", "Le véhicule doit arriver après la durée estimée.");
    }

    private static void TestLastKnownSignalDecay()
    {
        var runtime = new CitySimulationRuntime();
        runtime.PoliceTracking.Report("res-alice", "bank-centre", runtime.Clock.TotalMinutes, "camera-1", 1f);
        var recent = runtime.PoliceTracking.Get("res-alice", runtime.Clock.TotalMinutes);
        var old = runtime.PoliceTracking.Get("res-alice", runtime.Clock.TotalMinutes + 10);
        Assert(recent?.Reliability == 1f && old?.Reliability < 1f, "La fiabilité doit diminuer avec l'âge du signalement.");
    }

    private static void TestLatestSignalReplacesOld()
    {
        var runtime = new CitySimulationRuntime();
        runtime.PoliceTracking.Report("res-alice", "bank-centre", 100, "camera-1", 0.6f);
        runtime.PoliceTracking.Report("res-alice", "police-station", 105, "officer-1", 0.9f);
        var signal = runtime.PoliceTracking.Get("res-alice", 105);
        Assert(signal?.LocationId == "police-station" && signal.SourceId == "officer-1", "Le signalement le plus récent doit devenir la référence.");
    }

    private static void TestWorldEventStoreReceivesTick()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.Advance(12);
        var types = runtime.Events.Events.Select(item => item.Event.Type).ToArray();
        Assert(types.Contains("absence_detected") && types.Contains("npc_intent_AttemptContact"), "Le journal mondial doit réunir faits et décisions.");
    }

    private static void TestKnowledgeVisibility()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.Advance(10);
        Assert(runtime.Knowledge.Knows("res-claire", "absence_detected", "res-alice"), "La responsable doit recevoir l'information professionnelle.");
        Assert(!runtime.Knowledge.Knows("res-bruno", "absence_detected", "res-alice"), "Un PNJ extérieur ne doit pas recevoir une information privée.");
    }

    private static void TestWorldEventSequence()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.Advance(12);
        var sequences = runtime.Events.Events.Select(item => item.GlobalSequence).ToArray();
        Assert(sequences.SequenceEqual(Enumerable.Range(1, sequences.Length).Select(value => (long)value)), "Les événements doivent recevoir une séquence mondiale continue.");
    }

    private static void TestClockCalendarProgression()
    {
        var clock = new WorldClock();
        WeekdayMask first = clock.Weekday;
        clock.Advance(1440);
        Assert(clock.Day == 2 && clock.Weekday != first, "L'horloge doit progresser au jour suivant.");
        clock.Advance(6 * 1440);
        Assert(clock.Weekday == first, "L'horloge doit retrouver le même jour après une semaine.");
    }

    private static void TestClockRejectsNegativeAdvance()
    {
        var clock = new WorldClock();
        bool rejected = false;
        try { clock.Advance(-1); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Assert(rejected, "Une durée négative doit être refusée.");
    }

    private static void TestBuildingGeometry()
    {
        var city = SeedCity.Create();
        Assert(city.Buildings.Values.All(building => building.Width > 0 && building.Depth > 0), "Chaque bâtiment doit avoir des dimensions positives.");
        Assert(city.Buildings.Values.Select(building => $"{building.PositionX}:{building.PositionY}").Distinct().Count() >= 15, "Les bâtiments doivent occuper des positions distinctes.");
    }

    private static void TestRoadEndpointsAreValid()
    {
        var city = SeedCity.Create();
        Assert(city.Roads.Segments.Values.All(segment => city.Buildings.ContainsKey(segment.From) && city.Buildings.ContainsKey(segment.To)), "Un segment ne doit pas pointer vers un bâtiment absent.");
    }

    private static void TestRoadGenerationIsDeterministic()
    {
        var first = SeedCity.Create();
        var second = SeedCity.Create();
        Assert(first.Roads.Segments.Keys.SequenceEqual(second.Roads.Segments.Keys), "La géométrie identique doit produire les mêmes segments.");
        Assert(first.Roads.Segments.Keys.All(id => first.Roads.Segments[id].BaseTravelMinutes == second.Roads.Segments[id].BaseTravelMinutes), "Les temps de base doivent être reproductibles.");
    }

    private static void TestClosedNetworkHasNoRoute()
    {
        var runtime = new CitySimulationRuntime();
        foreach (RoadSegment segment in runtime.Roads.Segments.Values) segment.Closed = true;
        Assert(runtime.Roads.FindRoute("house-north-01", "police-station") is null, "Un réseau entièrement fermé ne doit pas fournir de route.");
    }

    private static void TestClosedSegmentAffectsTrip()
    {
        var runtime = new CitySimulationRuntime();
        var route = runtime.Roads.FindRoute("house-north-01", "bank-centre")!;
        runtime.Roads.Segments[route.Segments[0]].Closed = true;
        Assert(runtime.Roads.FindRoute("house-north-01", "bank-centre") is not null, "La fermeture d'un seul segment doit laisser une alternative dans ce réseau.");
    }

    private static void TestMainBuildingsAreReachable()
    {
        var runtime = new CitySimulationRuntime();
        foreach (string destination in new[] { "bank-centre", "hospital", "police-station", "warehouse-industrial", "supermarket-commercial" })
            Assert(runtime.Roads.FindRoute("house-north-01", destination) is not null, $"Destination non atteignable : {destination}.");
    }

    private static void TestTrackingSignalExpires()
    {
        var runtime = new CitySimulationRuntime();
        runtime.PoliceTracking.Report("res-alice", "bank-centre", 0, "camera", 1f);
        runtime.PoliceTracking.Advance(40);
        Assert(!runtime.PoliceTracking.Signals.ContainsKey("res-alice"), "Un signalement trop ancien doit expirer.");
    }

    private static void TestTrackingReliabilityIsBounded()
    {
        var runtime = new CitySimulationRuntime();
        runtime.PoliceTracking.Report("res-alice", "bank-centre", 0, "camera", 4f);
        Assert(runtime.PoliceTracking.Get("res-alice", 0)?.Reliability == 1f, "La fiabilité maximale doit être 1.");
        runtime.PoliceTracking.Report("res-alice", "bank-centre", 0, "camera", -2f);
        Assert(runtime.PoliceTracking.Get("res-alice", 0)?.Reliability == 0f, "La fiabilité minimale doit être 0.");
    }

    private static void TestWorldEventSince()
    {
        var store = new WorldEventStore();
        store.Publish(new WorldEvent(1, 1, 1, "a", "x", null, "a"));
        var second = store.Publish(new WorldEvent(2, 1, 2, "b", "x", null, "b"));
        Assert(store.Since(second.GlobalSequence - 1).Single().Event.Type == "b", "La requête depuis une séquence doit être précise.");
    }

    private static void TestWorldEventTargetQuery()
    {
        var store = new WorldEventStore();
        store.Publish(new WorldEvent(1, 1, 1, "a", "x", "target-a", "a"));
        store.Publish(new WorldEvent(2, 1, 2, "b", "x", "target-b", "b"));
        Assert(store.ForTarget("target-a").Single().Event.Type == "a", "La recherche par cible doit isoler le bon événement.");
    }

    private static void TestPublicInformationPropagation()
    {
        var city = SeedCity.Create();
        var knowledge = new NpcKnowledgeSystem();
        knowledge.Propagate(city, new WorldEvent(1, 1, 1, "public_test", "system", "x", "public"), 1);
        Assert(city.Residents.Keys.All(id => knowledge.For(id).Count == 1), "Une information publique doit être accessible à tous.");
    }

    private static void TestPrivateInformationPropagation()
    {
        var city = SeedCity.Create();
        var knowledge = new NpcKnowledgeSystem();
        knowledge.Propagate(city, new WorldEvent(1, 1, 1, "private_test", "res-alice", "res-alice", "privé", false), 1);
        Assert(knowledge.For("res-alice").Count == 1 && knowledge.For("res-bruno").Count == 0, "Une information privée doit rester limitée aux personnes concernées.");
    }

    private static void TestMemoryDeduplication()
    {
        var city = SeedCity.Create();
        var knowledge = new NpcKnowledgeSystem();
        var worldEvent = new WorldEvent(1, 1, 1, "public_test", "system", "x", "public");
        knowledge.Propagate(city, worldEvent, 1);
        knowledge.Propagate(city, worldEvent, 1);
        Assert(knowledge.For("res-alice").Count == 1, "Une information répétée ne doit pas créer deux souvenirs identiques.");
    }

    private static void TestMemoryDecay()
    {
        var city = SeedCity.Create();
        var knowledge = new NpcKnowledgeSystem();
        knowledge.Propagate(city, new WorldEvent(1, 1, 1, "public_test", "system", "x", "public"), 1);
        float before = knowledge.For("res-alice").Single().Reliability;
        knowledge.Decay(101);
        Assert(knowledge.For("res-alice").Single().Reliability < before, "La fiabilité d'une mémoire doit diminuer avec le temps.");
    }

    private static void TestMemoryDecayIsThrottled()
    {
        var city = SeedCity.Create();
        var knowledge = new NpcKnowledgeSystem();
        knowledge.Propagate(city, new WorldEvent(1, 1, 1, "public_test", "system", "x", "public"), 1);
        knowledge.Decay(1);
        float before = knowledge.For("res-alice").Single().Reliability;
        knowledge.Decay(30);
        Assert(Math.Abs(knowledge.For("res-alice").Single().Reliability - before) < 0.0001f, "La décroissance ne doit pas rescanner la mémoire à chaque minute.");
        knowledge.Decay(61);
        Assert(knowledge.For("res-alice").Single().Reliability < before, "La décroissance doit reprendre après l'intervalle prévu.");
    }

    private static void TestKnowledgeCompaction()
    {
        var knowledge = new NpcKnowledgeSystem();
        for (int index = 0; index < 40; index++)
        {
            WorldEvent flow = new(index + 1, 1, index + 1, "person_arrived_location", "res-bruno", null, "flux observé", false)
            {
                LocationId = "market-centre"
            };
            knowledge.Learn("res-alice", flow, index + 1, 0.55f, "observation du flux");
        }

        int removed = knowledge.Compact(40, 30, maxFlowMemoriesPerNpc: 5, maxRecentMemoriesPerNpc: 10);
        NpcKnowledgeArchiveSummary summary = knowledge.SummaryFor("res-alice");
        int active = knowledge.For("res-alice").Count;
        Assert(removed == 35, $"La compaction doit retirer les observations de flux excédentaires (retirées={removed}, actives={active}, archivées={summary.ArchivedMemories}).");
        Assert(knowledge.For("res-alice").Count == 5, "La compaction doit conserver les observations récentes.");
        Assert(summary.ArchivedFlowObservations == 35 && summary.ArchivedMemories == 35, "Le résumé d'archive doit conserver le signal compacté.");
    }

    private static void TestWeeklyMemorySegments()
    {
        var segments = new WorldMemorySegmentStore();
        segments.Record(SegmentEvent(1, 120, "person_arrived_location", "res-alice", "home", "home-1"), 120);
        segments.Record(SegmentEvent(2, WorldMemorySegmentStore.MinutesPerWeek + 120, "person_left_location", "res-alice", "home", "bank-centre"), WorldMemorySegmentStore.MinutesPerWeek + 120);
        segments.Record(SegmentEvent(3, 2 * WorldMemorySegmentStore.MinutesPerWeek + 120, "purchase", "res-alice", "bank-centre", "market-centre"), 2 * WorldMemorySegmentStore.MinutesPerWeek + 120);
        segments.Record(SegmentEvent(4, 3 * WorldMemorySegmentStore.MinutesPerWeek + 120, "wage_paid", "employer", "res-alice", "bank-centre"), 3 * WorldMemorySegmentStore.MinutesPerWeek + 120);

        Assert(segments.HotSegmentCount == 3 && segments.ColdSegmentCount == 1, "La semaine courante et les deux semaines précédentes doivent rester chaudes.");
        Assert(segments.ArchivedEventCount == 1 && !segments.TryGetLoadedEvent("event-1", out _), "Une semaine sortie de la fenêtre doit libérer son événement complet.");
        Assert(segments.FindByEntity("res-alice").Count == 4, "L'index d'entité doit retrouver les références chaudes et froides.");
    }

    private static void TestCrossWeekCausalLinks()
    {
        var segments = new WorldMemorySegmentStore();
        StoredWorldEvent parent = SegmentEvent(1, 60, "incident_reported", "system", "res-alice", "bank-centre", "incident-1", "chain-1");
        StoredWorldEvent child = SegmentEvent(2, WorldMemorySegmentStore.MinutesPerWeek + 60, "investigation_started", "police", "res-alice", "bank-centre", "investigation-1", "chain-1", "incident-1");
        segments.Record(parent, 60);
        segments.Record(child, WorldMemorySegmentStore.MinutesPerWeek + 60);

        Assert(segments.Links.Any(link => link.Relation == "parent" && link.FromWeekIndex == 1 && link.ToWeekIndex == 0), "Le lien parent doit traverser la frontière hebdomadaire.");
        Assert(segments.Links.Any(link => link.Relation == "causal-chain" && link.CausalChainId == "chain-1"), "La chaîne causale doit rester navigable entre segments.");
    }

    private static void TestPinnedMemorySegment()
    {
        var segments = new WorldMemorySegmentStore();
        StoredWorldEvent critical = SegmentEvent(1, 60, "incident_reported", "system", "res-alice", "bank-centre", "incident-1", "chain-1");
        segments.Record(critical, 60);
        Assert(segments.PinEvent("incident-1", "enquete-ouverte"), "Un événement critique doit pouvoir épingler son segment.");
        segments.AdvanceTo(3 * WorldMemorySegmentStore.MinutesPerWeek);

        Assert(segments.PinnedSegmentCount == 1 && segments.TryGetLoadedEvent("incident-1", out _), "Un segment épinglé ne doit pas être déchargé par la rotation.");
        Assert(segments.ReleasePin(0, "enquete-ouverte"), "La dépendance critique doit pouvoir être libérée.");
        segments.AdvanceTo(3 * WorldMemorySegmentStore.MinutesPerWeek);
        Assert(segments.ColdSegmentCount == 1 && !segments.TryGetLoadedEvent("incident-1", out _), "Après libération, le segment ancien doit redevenir froid.");
    }

    private static void TestLinkedMemorySegmentLoad()
    {
        var segments = new WorldMemorySegmentStore();
        StoredWorldEvent oldEvent = SegmentEvent(1, 60, "investigation_started", "police", "res-alice", "bank-centre", "investigation-1", "chain-1");
        segments.Record(oldEvent, 60);
        segments.AdvanceTo(3 * WorldMemorySegmentStore.MinutesPerWeek);
        Assert(segments.LoadLinkedSegment(0, new[] { oldEvent }), "Le segment froid doit pouvoir être rechargé par son identifiant.");
        Assert(segments.TryGetLoadedEvent("investigation-1", out StoredWorldEvent? loaded) && loaded.GlobalSequence == 1, "Le chargement lié doit rendre le fait exact disponible.");
        Assert(segments.LinkedSegmentLoads == 1, "Le chargement lié doit être comptabilisé.");
        Assert(segments.ReleaseLinkedSegment(0) && !segments.TryGetLoadedEvent("investigation-1", out _), "Le segment lié doit pouvoir être libéré après lecture.");
    }

    private static void TestMemorySegmentsPersist()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.InjectWorldEvent("incident_reported", "system", "res-alice", "bank-centre", true, "incident persistant");
            runtime.MemorySegments.PinCausalChain("event-1", "enquete");
            WorldMemorySegmentStoreState before = runtime.MemorySegments.CaptureState();
            runtime.Save(path);

            var restored = new CitySimulationRuntime();
            restored.Load(path);
            WorldMemorySegmentStoreState after = restored.MemorySegments.CaptureState();
            Assert(after.Segments.Length == before.Segments.Length, "Le nombre de segments doit être restauré.");
            Assert(after.Segments.SelectMany(segment => segment.Links).Count() == before.Segments.SelectMany(segment => segment.Links).Count(), "Les liens entre segments doivent être restaurés.");
            Assert(after.Segments.SelectMany(segment => segment.PinReasons).Contains("enquete"), "Les dépendances critiques doivent être restaurées.");
            Assert(restored.CausalLedger.EventCount == runtime.CausalLedger.EventCount, "L'index causal doit être reconstruit depuis le journal sauvegardé.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestAbsenceCausalChain()
    {
        var runtime = new CitySimulationRuntime();
        MakeAliceAbsent(runtime);
        runtime.Advance(100);

        WorldCausalChainTrace trace = runtime.TraceCausalChain("absence-res-alice");
        string[] types = trace.Events.Select(item => item.Event.Type).ToArray();
        Assert(types.Contains("absence_detected"), "La chaîne doit commencer par la détection de l'absence.");
        Assert(types.Any(type => type.StartsWith("npc_intent_", StringComparison.Ordinal)), "La chaîne doit contenir l'intention issue de la cognition.");
        Assert(types.Contains("state_absence_response_applied"), "La règle du monde doit produire un état d'absence appliqué.");
        Assert(types.Contains("incident_reported"), "La demande de vérification doit devenir un incident publié.");
        Assert(types.Contains("institution_request_reported"), "L'incident doit créer une demande institutionnelle.");
        Assert(types.Contains("institution_request_resolved"), "La chaîne doit aller jusqu'à la résolution institutionnelle.");
        Assert(trace.Events.All(item => item.Event.CausalChainId == trace.ChainId), "Tous les événements de la trace doivent partager la même chaîne.");
        Assert(trace.Events.Any(item => item.Event.ParentEventId is not null), "Les conséquences doivent conserver un parent explicite.");
        Assert(trace.Events.Where(item => item.Event.Type == "institution_unit_dispatched").All(item => trace.Events.Any(parent => parent.Event.EventId == item.Event.ParentEventId && parent.Event.Type == "institution_request_reported")), "Le dispatch doit être enfant de la demande institutionnelle.");
        Assert(trace.Events.Where(item => item.Event.Type == "institution_request_resolved").All(item => trace.Events.Any(parent => parent.Event.EventId == item.Event.ParentEventId && parent.Event.Type == "institution_unit_arrived")), "La résolution doit être enfant de l'arrivée sur place.");
        Assert(trace.IsSettled, "Une fois la demande résolue, la chaîne ne doit plus avoir de travail institutionnel en attente.");
    }

    private static void TestAccidentCausalChain()
    {
        var runtime = new CitySimulationRuntime();
        WorldEvent action = runtime.InjectWorldEvent("traffic_accident", "res-alice", "res-bruno", "public-road", true, "Accident critique sur la voie publique.");
        runtime.Advance(70);

        WorldCausalChainTrace trace = runtime.TraceCausalChain(action.EventId);
        string[] types = trace.Events.Select(item => item.Event.Type).ToArray();
        Assert(types.Contains("traffic_accident"), "La trace doit conserver l'action initiale.");
        Assert(types.Contains("emergency_dispatch_requested"), "La règle causale doit demander les secours.");
        Assert(types.Contains("state_emergency_dispatch_created"), "La conséquence doit créer l'incident de secours.");
        Assert(types.Contains("institution_request_reported"), "Les institutions doivent recevoir la demande.");
        Assert(types.Contains("institution_request_resolved"), "La chaîne doit atteindre la résolution des secours.");
        Assert(trace.Events.All(item => item.Event.CausalChainId == trace.ChainId), "La chaîne d'accident doit rester cohérente.");
    }

    private static StoredWorldEvent SegmentEvent(
        long sequence,
        int totalMinute,
        string type,
        string sourceNpcId,
        string? targetNpcId,
        string? locationId,
        string? eventId = null,
        string? causalChainId = null,
        string? parentEventId = null)
    {
        int day = totalMinute / 1440 + 1;
        int minuteOfDay = totalMinute % 1440;
        WorldEvent worldEvent = new(sequence, day, minuteOfDay, type, sourceNpcId, targetNpcId, type, true)
        {
            EventId = eventId ?? $"event-{sequence}",
            LocationId = locationId,
            CausalChainId = causalChainId,
            ParentEventId = parentEventId
        };
        return new StoredWorldEvent(sequence, worldEvent);
    }

    private static void TestNoCognitiveActionWithoutSignal()
    {
        var runtime = new CitySimulationRuntime();
        runtime.Advance(9);
        Assert(runtime.Cognition.Actions.Count == 0, "Aucun PNJ ne doit produire une réaction sans anomalie pertinente.");
    }

    private static void TestCognitiveActionStopsAtPoliceRequest()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.TrySet("resident", "res-alice", "handcuffed", "true", out _);
        runtime.Advance(40);
        Assert(runtime.Cognition.Actions.Count == 4 && runtime.Cognition.Actions.Last().Intent == NpcIntent.RequestWelfareCheck, "Une demande de vérification ne doit pas être répétée à chaque tick.");
    }

    private static void TestIncidentIsPublished()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.TrySet("resident", "res-alice", "handcuffed", "true", out _);
        runtime.Advance(30);
        Assert(runtime.Events.Events.Any(item => item.Event.Type == "incident_reported"), "La création d'un incident doit être publiée dans le journal mondial.");
    }

    private static void TestMlpProbabilities()
    {
        var brain = new NpcMlpBrain();
        var perception = new NpcPerception("npc", "work", "target", AbsenceResponseStage.Detected, new[] { "absence" }, new float[] { 1, .2f, .1f, .8f, .2f, .5f, 1, .4f });
        var inference = brain.Infer(perception);
        Assert(inference.AnomalyProbability is >= 0f and <= 1f && inference.ErrorProbability is >= 0f and <= 1f && inference.ConcernProbability is >= 0f and <= 1f, "Les sorties probabilistes doivent être bornées.");
        Assert(Math.Abs(inference.IntentProbabilities.Values.Sum() - 1f) < 0.001f, "Les probabilités d'intention doivent être normalisées.");
    }

    private static void TestMlpDistinguishesObservations()
    {
        var brain = new NpcMlpBrain();
        var normal = new NpcPerception("npc", "work", null, null, Array.Empty<string>(), new float[] { 0, 0, .1f, .8f, .2f, 0, 1, .4f });
        var abnormal = normal with { ObservedTargetId = "target", ObservedAbsenceStage = AbsenceResponseStage.ManagementNotified, Features = new float[] { 1, .8f, .8f, .2f, .2f, 1, 1, .4f } };
        Assert(brain.Infer(abnormal).AnomalyProbability > brain.Infer(normal).AnomalyProbability, "Une observation anormale doit augmenter la probabilité d'anomalie.");
    }

    private static void TestNpcBrainLearning()
    {
        var brain = new NpcMlpBrain();
        var perception = new NpcPerception("npc", "work", null, null, Array.Empty<string>(), new float[] { 0, 0, .1f, .8f, .2f, 0, 1, .4f });
        var inference = brain.Infer(perception);
        brain.Learn(perception, inference, 1f);
        Assert(brain.Evaluations == 1 && brain.LearningUpdates == 1, "Le cerveau doit comptabiliser réflexion et apprentissage.");
    }

    private static void TestMlpTrainingArchive()
    {
        var brain = new NpcReactionBrain();
        var buffer = new MlpTrainingBuffer("test-reaction", 12);
        float[] features = Enumerable.Range(0, 12).Select(index => index / 12f).ToArray();
        int trained = buffer.RecordAndTrain(42, features, (int)NpcReactionKind.Observe, 1f,
            (sample, action, reward) => brain.Learn(sample, (NpcReactionKind)action, reward));

        Assert(trained == 1 && buffer.PendingCount == 0, "L'expérience doit être entraînée puis retirée du buffer actif.");
        Assert(buffer.TrainedCount == 1 && buffer.ArchivedCount == 1, "L'entraînement doit produire une archive compacte.");
        Assert(buffer.Archives.Single().MeanFeatures.Length == 12, "L'archive doit conserver uniquement le résumé des caractéristiques.");

        var restored = new MlpTrainingBuffer("test-reaction", 12);
        restored.RestoreState(buffer.CaptureState());
        Assert(restored.ArchivedCount == 1 && restored.PendingCount == 0, "L'archive MLP doit être persistable sans les exemples bruts.");
    }

    private static void TestReactionOutcomeFeedsLearning()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Residents["res-alice"].CurrentLocationId = "parking-centre";
        WorldEvent threat = new(1, 1, 1, "pickpocket_attempt", "res-pickpocket-east", "res-alice", "Menace observable.", false)
        {
            EventId = "learning-source",
            LocationId = "parking-centre"
        };
        IReadOnlyList<NpcReactionDecision> decisions = runtime.Reactions.Observe(runtime.City, runtime.Knowledge, threat, runtime.Clock.TotalMinutes);
        NpcReactionDecision decision = decisions.Single(item => item.ObserverId == "res-alice");
        Assert(runtime.Reactions.PendingLearningCount > 0, "Une réaction doit attendre le résultat de la règle du monde.");

        WorldEvent outcome = new(2, 1, 2, "state_self_protection_applied", "world-effects", "res-alice", "Protection appliquée.", false)
        {
            EventId = "learning-outcome",
            LocationId = decision.Perception.Event.LocationId
        };
        runtime.Reactions.Observe(runtime.City, runtime.Knowledge, outcome, runtime.Clock.TotalMinutes + 1);
        Assert(runtime.Reactions.Training.ArchivedCount > 0, "Un résultat appliqué doit entraîner puis archiver l'expérience.");
        Assert(runtime.Reactions.Brain.LearningUpdates > 0, "Le cerveau doit recevoir la récompense du résultat observé.");
    }

    private static void TestVehiclePositionIsSynchronized()
    {
        var runtime = new CitySimulationRuntime();
        var trip = runtime.Traffic.Start("sedan-alice", "house-north-01", "bank-centre", runtime.Clock.TotalMinutes)!;
        runtime.Advance(1);
        Assert(runtime.City.Vehicles["sedan-alice"].CurrentLocationId == trip.CurrentLocationId, "La position de l'entité véhicule doit suivre sa simulation de trajet.");
    }

    private static void TestCongestionCanChangeRoute()
    {
        var runtime = new CitySimulationRuntime();
        var clear = runtime.Roads.FindRoute("house-north-01", "bank-centre")!;
        foreach (string segmentId in clear.Segments) runtime.Roads.Segments[segmentId].TrafficDensity = 1f;
        var congested = runtime.Roads.FindRoute("house-north-01", "bank-centre")!;
        Assert(!clear.Segments.SequenceEqual(congested.Segments), "Le calcul doit pouvoir choisir une route différente sous congestion.");
    }

    private static void TestPersistenceRestoresMutableState()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
            runtime.TrySet("resident", "res-alice", "stress", "91", out _);
            runtime.TrySet("building", "bank-centre", "security", "Critical", out _);
            runtime.TrySet("object", "bank-vault", "stolen", "true", out _);
            runtime.TrySet("device", "bank-camera-front", "bypassed", "true", out _);
            runtime.Clock.Advance(17);
            runtime.Save(path);

            runtime.TrySet("resident", "res-alice", "location", "house-north-01", out _);
            runtime.TrySet("resident", "res-alice", "stress", "1", out _);
            runtime.TrySet("building", "bank-centre", "security", "Low", out _);
            runtime.TrySet("object", "bank-vault", "stolen", "false", out _);
            runtime.TrySet("device", "bank-camera-front", "bypassed", "false", out _);
            runtime.Load(path);

            Assert(runtime.Clock.TotalMinutes == 7 * 60 + 50 + 17, "L'horloge doit être restaurée.");
            Assert(runtime.City.Residents["res-alice"].CurrentLocationId == "unknown" && runtime.City.Residents["res-alice"].Stress == 91, "L'état mutable du résident doit être restauré.");
            Assert(runtime.City.Buildings["bank-centre"].Security == SecurityLevel.Critical, "La sécurité du bâtiment doit être restaurée.");
            Assert(runtime.City.Objects["bank-vault"].Stolen && runtime.City.SecurityDevices["bank-camera-front"].Bypassed, "Les objets et dispositifs doivent être restaurés.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestPersistenceRestoresJournalAndKnowledge()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            MakeAliceAbsent(runtime);
            runtime.Advance(12);
            runtime.Save(path);
            int events = runtime.Events.Events.Count;
            int memories = runtime.Knowledge.ForAll().Count();
            int actions = runtime.Cognition.Actions.Count;
            runtime.Events.Restore(Array.Empty<StoredWorldEvent>());
            runtime.Knowledge.Restore(Array.Empty<NpcMemory>());
            runtime.Cognition.Restore(Array.Empty<CognitiveAction>(), new Dictionary<string, int>(), 0);
            runtime.Load(path);
            Assert(runtime.Events.Events.Count == events, "Le journal mondial doit être restauré sans perte.");
            Assert(runtime.Knowledge.ForAll().Count() == memories, "Les mémoires des PNJ doivent être restaurées.");
            Assert(runtime.Cognition.Actions.Count == actions, "L'historique cognitif doit être restauré.");
            Assert(runtime.Events.Events.Select(item => item.GlobalSequence).SequenceEqual(Enumerable.Range(1, events).Select(value => (long)value)), "La séquence du journal doit rester continue.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestPersistenceRestoresMobilityAndTracking()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            VehicleTrip trip = runtime.Traffic.Start("sedan-alice", "house-north-01", "bank-centre", runtime.Clock.TotalMinutes)!;
            runtime.Advance(2);
            runtime.TrySet("vehicle", "sedan-alice", "locked", "false", out _);
            runtime.PoliceTracking.Report("sedan-alice", trip.CurrentLocationId, runtime.Clock.TotalMinutes, "camera-bank", 0.8f);
            string location = trip.CurrentLocationId;
            int elapsed = trip.ElapsedMinutes;
            runtime.Save(path);
            runtime.Traffic.Restore(Array.Empty<VehicleTrip>());
            runtime.PoliceTracking.Restore(Array.Empty<LastKnownSignal>());
            runtime.Load(path);
            VehicleTrip restored = runtime.Traffic.Trips["sedan-alice"];
            Assert(restored.ElapsedMinutes == elapsed && restored.CurrentLocationId == location, "La progression du trajet doit être restaurée.");
            Assert(!runtime.City.Vehicles["sedan-alice"].Locked, "L'état du véhicule doit être restauré.");
            Assert(runtime.PoliceTracking.Get("sedan-alice", runtime.Clock.TotalMinutes) is not null, "Le dernier signalement doit être restauré.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestPersistenceRestoresAbsenceAndIncidents()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            MakeAliceAbsent(runtime);
            runtime.Advance(30);
            runtime.Save(path);
            string stage = runtime.Absence.Cases["res-alice"].Stage.ToString();
            string incidentState = runtime.Safety.Incidents.Single().State.ToString();
            runtime.Absence.Restore(Array.Empty<AbsenceCase>(), Array.Empty<WorldEvent>());
            runtime.Safety.Restore(Array.Empty<SecurityIncident>());
            runtime.Load(path);
            Assert(runtime.Absence.Cases["res-alice"].Stage.ToString() == stage, "L'étape de l'absence doit être restaurée.");
            Assert(runtime.Absence.Cases["res-alice"].PoliceIncident is not null, "Le lien entre absence et incident doit être restauré.");
            Assert(runtime.Safety.Incidents.Single().State.ToString() == incidentState, "L'état de l'incident doit être restauré.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestPersistenceReplaysSameFuture()
    {
        string path = TemporarySavePath();
        try
        {
            var original = new CitySimulationRuntime();
            MakeAliceAbsent(original);
            original.Advance(15);
            original.Save(path);
            var restored = new CitySimulationRuntime();
            restored.Load(path);
            original.Advance(20);
            restored.Advance(20);
            Assert(original.Clock.TotalMinutes == restored.Clock.TotalMinutes, "Le temps doit progresser au même rythme après rechargement.");
            Assert(original.Absence.Cases["res-alice"].Stage == restored.Absence.Cases["res-alice"].Stage, "La réaction à l'absence doit être reproductible après rechargement.");
            Assert(original.Events.Events.Select(item => item.Event.Type).SequenceEqual(restored.Events.Events.Select(item => item.Event.Type)), "Le futur du journal doit être identique après rechargement.");
            Assert(original.Cognition.Brain.Evaluations == restored.Cognition.Brain.Evaluations, "Le compteur d'évaluations du MLP doit être restauré.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestRoutineMovesWorkers()
    {
        var runtime = new CitySimulationRuntime();
        runtime.Advance(10);
        Resident alice = runtime.City.Residents["res-alice"];
        Assert(alice.CurrentLocationId == "bank-centre" && alice.PresenceState == ResidentPresenceState.AtWork, "Le calendrier doit conduire Alice à son emploi.");
        Assert(runtime.Absence.Cases.Count == 0, "Un déplacement normal ne doit pas créer de fausse absence.");
        Assert(runtime.Routines.Events.Any(worldEvent => worldEvent.Type == "routine_vehicle_departed"), "Le départ en véhicule doit être historisé.");
    }

    private static void TestRoutinePurchase()
    {
        var runtime = new CitySimulationRuntime();
        runtime.Clock.RestoreTotalMinutes(5 * 1440 + 8 * 60 + 59);
        int stockBefore = runtime.City.Buildings["supermarket-commercial"].Inventory["produits-frais"];
        decimal cashBefore = runtime.City.Residents["res-alice"].PersonalCash;
        runtime.Advance(20);
        Household household = runtime.City.Households["home-martin"];
        Assert(runtime.Routines.Purchases.Any(purchase => purchase.ResidentId == "res-alice" && purchase.ItemId == "produits-frais"), "Une routine de courses doit produire un achat.");
        Assert(runtime.City.Buildings["supermarket-commercial"].Inventory["produits-frais"] < stockBefore, "Le stock du commerce doit diminuer.");
        Assert(household.Inventory.ContainsKey("produits-frais") && runtime.City.Residents["res-alice"].PersonalCash < cashBefore, "L'achat doit alimenter le foyer et débiter le résident.");
    }

    private static void TestRoutineLeisure()
    {
        var runtime = new CitySimulationRuntime();
        runtime.Clock.RestoreTotalMinutes(5 * 1440 + 13 * 60 + 59);
        runtime.Advance(40);
        Assert(runtime.Routines.Events.Any(worldEvent => worldEvent.Type == "leisure_started" && worldEvent.SourceNpcId == "res-alice" && worldEvent.TargetNpcId == "central-park"), "Une période de loisir doit apparaître dans les événements de routine.");
        Assert(runtime.City.Residents["res-alice"].CurrentLocationId == "central-park", "Le loisir doit conduire le résident au parc.");
    }

    private static void TestVacationLeavesAssetsInCity()
    {
        var runtime = new CitySimulationRuntime();
        runtime.Clock.RestoreTotalMinutes(14 * 1440 - 1);
        runtime.Tick();
        Resident alice = runtime.City.Residents["res-alice"];
        Assert(alice.AwayFromCity && alice.CurrentLocationId == "outside:coast" && alice.PresenceState == ResidentPresenceState.AwayOnVacation, "Le début des vacances doit sortir le résident de la ville.");
        Assert(runtime.Absence.Cases.Count == 0, "Un congé planifié ne doit pas créer une absence professionnelle.");
        Assert(runtime.City.Objects["bank-vault"].LocationId == "bank-centre", "Les biens du résident et de la ville restent dans leur lieu d'origine.");
        runtime.Clock.RestoreTotalMinutes(21 * 1440);
        runtime.Tick();
        Assert(!alice.AwayFromCity && alice.CurrentLocationId == alice.HomeBuildingId, "La fin des vacances doit ramener le résident à son domicile.");
    }

    private static void TestPersistenceRestoresRoutineState()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.Clock.RestoreTotalMinutes(5 * 1440 + 8 * 60 + 59);
            runtime.Advance(20);
            int purchases = runtime.Routines.Purchases.Count;
            decimal cash = runtime.City.Residents["res-alice"].PersonalCash;
            runtime.Save(path);
            runtime.Routines.Restore(Array.Empty<ResidentTravelTrip>(), new Dictionary<string, string>(), new Dictionary<string, string>(), Array.Empty<string>(), Array.Empty<WorldEvent>(), Array.Empty<PurchaseRecord>(), 0, 0, false);
            runtime.Load(path);
            Assert(runtime.Routines.Purchases.Count == purchases, "L'historique des achats doit être sauvegardé.");
            Assert(runtime.City.Residents["res-alice"].PersonalCash == cash, "L'argent personnel doit être sauvegardé.");
            Assert(runtime.City.Residents["res-alice"].Vacations.Count > 0, "Le calendrier de vacances doit être sauvegardé.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestCityFlowProducesLocalEvents()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.Tick();
        Assert(runtime.Flows.Events.Any(worldEvent => worldEvent.Type == "person_left_location" && worldEvent.SourceNpcId == "res-alice" && worldEvent.LocationId == "house-north-01"), "Le départ du domicile doit produire un flux.");
        Assert(runtime.Flows.Events.Any(worldEvent => worldEvent.Type == "person_arrived_location" && worldEvent.SourceNpcId == "res-alice" && worldEvent.LocationId == "bank-centre"), "L'arrivée à la banque doit produire un flux.");
        Assert(runtime.Flows.OccupantsAt(runtime.City, "bank-centre").Contains("res-alice"), "L'occupation de la banque doit être calculable.");
    }

    private static void TestFlowFeedsNearbyMemory()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.TrySet("resident", "res-claire", "location", "bank-centre", out _);
        runtime.Tick();
        Assert(runtime.Knowledge.For("res-claire").Any(memory => memory.Event.Type == "person_arrived_location" && memory.Event.SourceNpcId == "res-alice"), "Claire doit pouvoir observer l'arrivée d'Alice dans le même lieu.");
        Assert(!runtime.Knowledge.For("res-bruno").Any(memory => memory.Event.Type == "person_arrived_location" && memory.Event.SourceNpcId == "res-alice"), "Bruno ne doit pas recevoir une observation locale faite ailleurs.");
    }

    private static void TestEmploymentHistoryIsSeeded()
    {
        var city = SeedCity.Create();
        Resident alice = city.Residents["res-alice"];
        EmploymentRecord employment = alice.EmploymentHistory.Single();
        Assert(employment.IsActive && employment.BuildingId == "bank-centre" && employment.OrganizationId == "org-bank", "L'emploi courant doit être présent dans l'historique.");
    }

    private static void TestEndEmployment()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        Assert(runtime.EndEmployment("res-alice", out _), "La fin d'emploi doit réussir pour un emploi actif.");
        Assert(alice.Occupation == OccupationKind.Unemployed && alice.WorkplaceBuildingId is null && alice.EmploymentHistory.Single().EndedAtMinute == runtime.Clock.TotalMinutes, "L'état professionnel doit devenir inactif mais rester historisé.");
        Assert(!runtime.City.Buildings["bank-centre"].EmployeeIds.Contains(alice.Id) && !runtime.City.Organizations["org-bank"].MemberIds.Contains(alice.Id), "Les liens d'équipe doivent être retirés.");
        Assert(!alice.Schedule.Entries.Any(entry => entry.LocationId == "bank-centre" || entry.SecondaryLocationId == "bank-centre"), "Les créneaux liés à l'ancien emploi doivent être retirés.");
        Assert(runtime.Events.Events.Any(item => item.Event.Type == "employment_ended"), "La fin d'emploi doit être journalisée.");
    }

    private static void TestFormerEmployeeCanCreateOffer()
    {
        var runtime = new CitySimulationRuntime();
        Assert(runtime.EndEmployment("res-alice", out _), "Alice doit pouvoir quitter la banque.");
        runtime.City.Residents["res-claire"].WorkplaceBuildingId = "bank-centre";
        bool created = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Elle connaît les horaires du guichet.", 25m, out InformationOffer? offer, out string error);
        Assert(created && offer is not null, error);
        Assert(offer!.SellerId == "res-alice" && offer.TargetId == "res-claire" && offer.WorkplaceId == "bank-centre", "L'offre doit relier l'ancien emploi à la cible.");
    }

    private static void TestPaidInformationCreatesMemory()
    {
        var runtime = new CitySimulationRuntime();
        runtime.EndEmployment("res-alice", out _);
        runtime.City.Residents["res-claire"].WorkplaceBuildingId = "bank-centre";
        runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Elle connaît les horaires du guichet.", 25m, out InformationOffer? offer, out string error);
        Assert(offer is not null, error);
        decimal buyerCash = runtime.City.Residents["res-bruno"].PersonalCash;
        decimal sellerCash = runtime.City.Residents["res-alice"].PersonalCash;
        Assert(runtime.BuyInformation("res-bruno", offer!.Id, out error), error);
        Assert(runtime.City.Residents["res-bruno"].PersonalCash == buyerCash - 25m && runtime.City.Residents["res-alice"].PersonalCash == sellerCash + 25m, "La transaction doit déplacer l'argent.");
        Assert(runtime.InformationMarket.Transactions.Count == 1 && !offer.Available, "L'offre doit devenir indisponible après la vente.");
        Assert(runtime.Knowledge.For("res-bruno").Any(memory => memory.Event.Type == "paid_information" && memory.Event.TargetNpcId == "res-claire"), "L'acheteur doit conserver une mémoire de la source rémunérée.");
        Assert(runtime.Events.Events.Any(item => item.Event.Type == "paid_information"), "L'achat doit devenir un événement mondial.");
    }

    private static void TestInvalidInformationOfferRejected()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Residents["res-claire"].WorkplaceBuildingId = "bank-centre";
        bool created = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-bruno", "res-claire", "habitudes", "Information", 10m, out _, out string error);
        Assert(!created && error.Contains("ancien emploi", StringComparison.OrdinalIgnoreCase), "Un résident qui n'a pas quitté ce lieu ne doit pas pouvoir vendre cette information.");
    }

    private static void TestCognitionReadsInformationMemory()
    {
        var runtime = new CitySimulationRuntime();
        runtime.EndEmployment("res-alice", out _);
        runtime.City.Residents["res-claire"].WorkplaceBuildingId = "bank-centre";
        runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Horaires connus.", 20m, out InformationOffer? offer, out string error);
        Assert(offer is not null, error);
        Assert(runtime.BuyInformation("res-bruno", offer!.Id, out error), error);
        NpcPerception perception = new NpcPerceptionReader().Read(runtime.City, runtime.Clock, runtime.City.Residents["res-bruno"], runtime.Absence, runtime.Knowledge);
        Assert(perception.Facts.Contains("memory:paid-information:1"), "La perception envoyée au MLP doit exposer l'information rémunérée mémorisée.");
    }

    private static void TestPersistenceRestoresFlowsAndInformation()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
            runtime.Tick();
            runtime.EndEmployment("res-alice", out _);
            runtime.City.Residents["res-claire"].WorkplaceBuildingId = "bank-centre";
            runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Horaires connus.", 20m, out InformationOffer? offer, out string error);
            Assert(offer is not null, error);
            Assert(runtime.BuyInformation("res-bruno", offer!.Id, out error), error);
            runtime.Save(path);
            runtime.Flows.Restore(Array.Empty<KeyValuePair<string, string?>>(), Array.Empty<WorldEvent>(), 0);
            runtime.InformationMarket.Restore(Array.Empty<InformationOffer>(), Array.Empty<InformationTransaction>(), Array.Empty<WorldEvent>(), 0, 0, 0);
            runtime.Load(path);
            Assert(runtime.Flows.Events.Any(worldEvent => worldEvent.Type == "person_arrived_location"), "Les flux doivent être restaurés.");
            Assert(runtime.InformationMarket.Transactions.Count == 1 && runtime.InformationMarket.Events.Any(worldEvent => worldEvent.Type == "paid_information"), "Le marché d'information doit être restauré.");
            Assert(runtime.City.Residents["res-alice"].EmploymentHistory.Single().EndedAtMinute is not null, "L'historique d'emploi terminé doit être restauré.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestFlowInitializationIsSilent()
    {
        var city = SeedCity.Create();
        var clock = new WorldClock();
        var flows = new CityFlowSystem();
        flows.Initialize(city);
        flows.Tick(city, clock);
        Assert(flows.Events.Count == 0, "Initialiser le système sur l'état courant ne doit pas simuler de déplacement.");
    }

    private static void TestFlowDoesNotDuplicateWithoutMovement()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.Tick();
        int eventCount = runtime.Flows.Events.Count(item => item.SourceNpcId == "res-alice");
        runtime.Tick();
        Assert(runtime.Flows.Events.Count(item => item.SourceNpcId == "res-alice") == eventCount, "Un second tick sans changement de lieu ne doit pas dupliquer le flux du résident concerné.");
    }

    private static void TestFlowProducesOneDepartureAndArrival()
    {
        var city = SeedCity.Create();
        var clock = new WorldClock();
        var flows = new CityFlowSystem();
        flows.Initialize(city);
        city.Residents["res-alice"].CurrentLocationId = "bank-centre";
        flows.Tick(city, clock);
        WorldEvent[] aliceEvents = flows.Events.Where(item => item.SourceNpcId == "res-alice").ToArray();
        Assert(aliceEvents.Length == 2, "Un changement de lieu doit produire deux événements, départ et arrivée.");
        Assert(aliceEvents[0].Type == "person_left_location" && aliceEvents[0].LocationId == "house-north-01", "Le départ doit référencer l'ancien lieu.");
        Assert(aliceEvents[1].Type == "person_arrived_location" && aliceEvents[1].LocationId == "bank-centre", "L'arrivée doit référencer le nouveau lieu.");
    }

    private static void TestFlowOccupantsAreDeterministic()
    {
        var city = SeedCity.Create();
        var clock = new WorldClock();
        var flows = new CityFlowSystem();
        flows.Initialize(city);
        city.Residents["res-alice"].CurrentLocationId = "bank-centre";
        city.Residents["res-claire"].CurrentLocationId = "bank-centre";
        flows.Tick(city, clock);
        string[] occupants = flows.OccupantsAt(city, "bank-centre").ToArray();
        Assert(occupants.SequenceEqual(new[] { "res-alice", "res-claire" }), "Les occupants doivent être triés de manière reproductible.");
        Assert(flows.OccupancyCounts(city)["bank-centre"] == 2, "Le compteur d'occupation doit compter chaque résident une fois.");
    }

    private static void TestFlowOccupancyChangesAfterMovement()
    {
        var city = SeedCity.Create();
        var clock = new WorldClock();
        var flows = new CityFlowSystem();
        flows.Initialize(city);
        Resident alice = city.Residents["res-alice"];
        alice.CurrentLocationId = "bank-centre";
        flows.Tick(city, clock);
        alice.CurrentLocationId = "house-north-01";
        flows.Tick(city, clock);
        Assert(!flows.OccupantsAt(city, "bank-centre").Contains(alice.Id), "Un résident revenu chez lui ne doit plus occuper son ancien lieu.");
        Assert(flows.OccupantsAt(city, "house-north-01").Contains(alice.Id), "Le nouveau lieu doit refléter le retour du résident.");
    }

    private static void TestVacationProducesFlow()
    {
        var runtime = new CitySimulationRuntime();
        runtime.Clock.RestoreTotalMinutes(14 * 1440 - 1);
        runtime.Tick();
        Assert(runtime.Flows.Events.Any(item => item.SourceNpcId == "res-alice" && item.Type == "person_arrived_location" && item.LocationId == "outside:coast"), "Le départ en vacances doit produire une arrivée dans le lieu externe.");
        runtime.Clock.RestoreTotalMinutes(21 * 1440);
        runtime.Tick();
        Assert(runtime.Flows.Events.Any(item => item.SourceNpcId == "res-alice" && item.Type == "person_arrived_location" && item.LocationId == "house-north-01"), "Le retour de vacances doit produire une arrivée au domicile.");
    }

    private static void TestFlowIsPrivate()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.Tick();
        WorldEvent flow = runtime.Flows.Events.First(item => item.SourceNpcId == "res-alice" && item.Type == "person_arrived_location");
        Assert(!flow.PublicInformation && runtime.Events.Events.Any(item => item.Event == flow), "Un déplacement local ne doit pas être une information publique.");
    }

    private static void TestDepartureIsSeenAtOldLocation()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-claire", "location", "house-north-01", out _);
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.Tick();
        Assert(runtime.Knowledge.For("res-claire").Any(memory => memory.Event.Type == "person_left_location" && memory.Event.SourceNpcId == "res-alice" && memory.Event.LocationId == "house-north-01"), "Un observateur resté dans l'ancien lieu doit voir le départ.");
    }

    private static void TestFlowIsNotSeenFromElsewhere()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.TrySet("resident", "res-bruno", "location", "warehouse-industrial", out _);
        runtime.Tick();
        Assert(!runtime.Knowledge.For("res-bruno").Any(memory => memory.Event.SourceNpcId == "res-alice" && memory.Event.Type is "person_arrived_location" or "person_left_location"), "Un PNJ dans un autre lieu ne doit pas observer ce flux.");
    }

    private static void TestSimultaneousArrivalsRemainDistinct()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.TrySet("resident", "res-claire", "location", "bank-centre", out _);
        runtime.TrySet("resident", "res-david", "location", "bank-centre", out _);
        runtime.Tick();
        string[] sources = runtime.Knowledge.For("res-david")
            .Where(memory => memory.Event.Type == "person_arrived_location")
            .Select(memory => memory.Event.SourceNpcId)
            .Where(id => id is "res-alice" or "res-claire")
            .ToArray();
        Assert(sources.Distinct().Count() == 2, "Deux arrivées simultanées doivent rester deux souvenirs distincts.");
    }

    private static void TestFlowSequenceIsMonotonic()
    {
        var city = SeedCity.Create();
        var clock = new WorldClock();
        var flows = new CityFlowSystem();
        flows.Initialize(city);
        Resident alice = city.Residents["res-alice"];
        alice.CurrentLocationId = "bank-centre";
        flows.Tick(city, clock);
        alice.CurrentLocationId = "house-north-01";
        flows.Tick(city, clock);
        long[] sequences = flows.Events.Select(item => item.Sequence).ToArray();
        Assert(sequences.SequenceEqual(sequences.OrderBy(value => value)) && sequences.Distinct().Count() == sequences.Length, "Les événements locaux doivent avoir une séquence locale unique et croissante.");
    }

    private static void TestEndUnknownEmploymentRejected()
    {
        var runtime = new CitySimulationRuntime();
        Assert(!runtime.EndEmployment("unknown", out string unknownMessage) && unknownMessage.Contains("inconnu", StringComparison.OrdinalIgnoreCase), "Un résident inconnu doit être refusé.");
        Assert(!runtime.EndEmployment("res-quentin", out string unemployedMessage) && unemployedMessage.Contains("emploi", StringComparison.OrdinalIgnoreCase), "Un résident sans emploi doit être refusé.");
    }

    private static void TestEndEmploymentIsNotDuplicated()
    {
        var runtime = new CitySimulationRuntime();
        Assert(runtime.EndEmployment("res-alice", out _), "La première fin d'emploi doit réussir.");
        int eventCount = runtime.InformationMarket.Events.Count(item => item.Type == "employment_ended");
        Assert(!runtime.EndEmployment("res-alice", out _), "La seconde fin d'emploi doit être refusée.");
        Assert(runtime.InformationMarket.Events.Count(item => item.Type == "employment_ended") == eventCount, "Une fin d'emploi ne doit pas être journalisée deux fois.");
    }

    private static void TestEndedEmploymentRemainsInHistory()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        EmploymentRecord original = alice.EmploymentHistory.Single();
        runtime.EndEmployment(alice.Id, out _);
        Assert(alice.EmploymentHistory.Count == 1 && alice.EmploymentHistory[0] == original && !alice.EmploymentHistory[0].IsActive, "La fin d'emploi doit fermer l'enregistrement sans le supprimer.");
    }

    private static void TestEndedEmploymentLeavesOrganization()
    {
        var runtime = new CitySimulationRuntime();
        runtime.EndEmployment("res-alice", out _);
        Assert(!runtime.City.Organizations["org-bank"].MemberIds.Contains("res-alice"), "Un ancien employé ne doit plus être membre de son organisation.");
        Assert(!runtime.City.Buildings["bank-centre"].EmployeeIds.Contains("res-alice"), "Un ancien employé ne doit plus apparaître dans les employés du bâtiment.");
    }

    private static void TestEndEmploymentKeepsNonWorkSchedule()
    {
        var runtime = new CitySimulationRuntime();
        runtime.EndEmployment("res-alice", out _);
        Resident alice = runtime.City.Residents["res-alice"];
        Assert(alice.Schedule.Entries.Any(entry => entry.Activity == ActivityKind.Breakfast && entry.LocationId == alice.HomeBuildingId), "Les routines domestiques doivent rester après une fin d'emploi.");
        Assert(alice.Schedule.Entries.Any(entry => entry.Activity == ActivityKind.Dinner && entry.LocationId == alice.HomeBuildingId), "Le dîner doit rester planifié après une fin d'emploi.");
    }

    private static void TestActiveEmployeeCannotSellFormerEmployment()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Residents["res-claire"].WorkplaceBuildingId = "bank-centre";
        bool created = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "horaires", "Information", 10m, out _, out string error);
        Assert(!created && error.Contains("ancien emploi", StringComparison.OrdinalIgnoreCase), "Un emploi encore actif ne doit pas ouvrir une offre d'ancien employé.");
    }

    private static void TestTargetWithoutWorkplaceRejected()
    {
        var runtime = new CitySimulationRuntime();
        runtime.EndEmployment("res-alice", out _);
        bool created = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-quentin", "habitudes", "Information", 10m, out _, out string error);
        Assert(!created && error.Contains("lieu de travail", StringComparison.OrdinalIgnoreCase), "Une cible sans lieu de travail ne doit pas produire d'offre.");
    }

    private static void TestFormerEmploymentAtOtherPlaceRejected()
    {
        var runtime = new CitySimulationRuntime();
        runtime.EndEmployment("res-alice", out _);
        bool created = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Information", 10m, out _, out string error);
        Assert(!created && error.Contains("ancien emploi", StringComparison.OrdinalIgnoreCase), "Un ancien emploi dans un autre bâtiment ne doit pas être accepté.");
    }

    private static void TestFreeInformationOffer()
    {
        var runtime = PrepareInformationScenario(0m, out InformationOffer offer);
        Assert(offer.Price == 0m && offer.Available && runtime.InformationMarket.Offers.Count == 1, "Une offre gratuite doit rester une offre valide.");
    }

    private static void TestNegativeInformationPriceRejected()
    {
        var runtime = PrepareInformationRuntime();
        bool created = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Information", -1m, out _, out string error);
        Assert(!created && error.Contains("négatif", StringComparison.OrdinalIgnoreCase), "Un prix négatif doit être refusé.");
    }

    private static void TestEmptyInformationOfferRejected()
    {
        var runtime = PrepareInformationRuntime();
        bool emptyTopic = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "", "Information", 10m, out _, out string topicError);
        bool emptySummary = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "", 10m, out _, out string summaryError);
        Assert(!emptyTopic && !emptySummary && topicError.Contains("obligatoires", StringComparison.OrdinalIgnoreCase) && summaryError.Contains("obligatoires", StringComparison.OrdinalIgnoreCase), "Le sujet et le résumé sont obligatoires.");
    }

    private static void TestUnknownInformationPartiesRejected()
    {
        var runtime = PrepareInformationRuntime();
        bool unknownSeller = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "unknown", "res-claire", "habitudes", "Information", 10m, out _, out string sellerError);
        bool unknownTarget = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "unknown", "habitudes", "Information", 10m, out _, out string targetError);
        Assert(!unknownSeller && sellerError.Contains("Vendeur", StringComparison.OrdinalIgnoreCase), "Un vendeur inconnu doit être refusé.");
        Assert(!unknownTarget && targetError.Contains("Cible", StringComparison.OrdinalIgnoreCase), "Une cible inconnue doit être refusée.");
    }

    private static void TestInformationOfferIdsAreUnique()
    {
        var runtime = PrepareInformationRuntime();
        for (int index = 0; index < 3; index++)
            Assert(runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", $"sujet-{index}", "Information", 10m, out _, out string error), error);
        Assert(runtime.InformationMarket.Offers.Select(offer => offer.Id).Distinct().Count() == 3, "Chaque offre doit avoir un identifiant unique.");
    }

    private static void TestOfferCreationDoesNotMoveMoney()
    {
        var runtime = PrepareInformationRuntime();
        decimal sellerCash = runtime.City.Residents["res-alice"].PersonalCash;
        decimal buyerCash = runtime.City.Residents["res-bruno"].PersonalCash;
        Assert(runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Information", 25m, out _, out string error), error);
        Assert(runtime.City.Residents["res-alice"].PersonalCash == sellerCash && runtime.City.Residents["res-bruno"].PersonalCash == buyerCash, "Créer une offre ne doit pas effectuer la transaction.");
    }

    private static void TestInsufficientFundsBlockPurchase()
    {
        var runtime = PrepareInformationScenario(9999m, out InformationOffer offer);
        decimal cash = runtime.City.Residents["res-bruno"].PersonalCash;
        Assert(!runtime.BuyInformation("res-bruno", offer.Id, out string error) && error.Contains("Fonds", StringComparison.OrdinalIgnoreCase), "Un acheteur sans fonds doit être refusé.");
        Assert(offer.Available && runtime.InformationMarket.Transactions.Count == 0 && runtime.City.Residents["res-bruno"].PersonalCash == cash, "Un achat refusé ne doit rien modifier.");
    }

    private static void TestSelfInformationPurchaseRejected()
    {
        var runtime = PrepareInformationScenario(10m, out InformationOffer offer);
        decimal cash = runtime.City.Residents["res-alice"].PersonalCash;
        Assert(!runtime.BuyInformation("res-alice", offer.Id, out string error) && error.Contains("propre", StringComparison.OrdinalIgnoreCase), "Le vendeur ne doit pas pouvoir acheter sa propre offre.");
        Assert(offer.Available && runtime.City.Residents["res-alice"].PersonalCash == cash, "L'auto-achat refusé ne doit pas modifier l'argent.");
    }

    private static void TestInformationOfferCannotBeResold()
    {
        var runtime = PrepareInformationScenario(10m, out InformationOffer offer);
        Assert(runtime.BuyInformation("res-bruno", offer.Id, out string firstError), firstError);
        Assert(!runtime.BuyInformation("res-claire", offer.Id, out string secondError) && secondError.Contains("vendue", StringComparison.OrdinalIgnoreCase), "Une offre déjà vendue ne doit pas être rejouable.");
        Assert(runtime.InformationMarket.Transactions.Count == 1, "Une offre ne doit produire qu'une seule transaction.");
    }

    private static void TestFreeInformationPurchase()
    {
        var runtime = PrepareInformationScenario(0m, out InformationOffer offer);
        decimal cash = runtime.City.Residents["res-bruno"].PersonalCash;
        Assert(runtime.BuyInformation("res-bruno", offer.Id, out string error), error);
        Assert(runtime.City.Residents["res-bruno"].PersonalCash == cash && runtime.InformationMarket.Transactions.Single().Amount == 0m, "Un achat gratuit doit produire une transaction sans débit.");
    }

    private static void TestPaidInformationStaysFromTarget()
    {
        var runtime = PrepareInformationScenario(10m, out InformationOffer offer);
        Assert(runtime.BuyInformation("res-bruno", offer.Id, out string error), error);
        Assert(runtime.Knowledge.For("res-bruno").Any(memory => memory.Event.Type == "paid_information"), "L'acheteur doit connaître l'achat.");
        Assert(!runtime.Knowledge.For("res-claire").Any(memory => memory.Event.Type == "paid_information"), "La cible ne doit pas recevoir automatiquement le secret de l'information achetée.");
    }

    private static void TestPaidInformationKeepsWorkplace()
    {
        var runtime = PrepareInformationScenario(10m, out InformationOffer offer);
        Assert(runtime.BuyInformation("res-bruno", offer.Id, out string error), error);
        WorldEvent paidEvent = runtime.InformationMarket.Events.Single(item => item.Type == "paid_information");
        Assert(paidEvent.LocationId == "bank-centre" && paidEvent.TargetNpcId == "res-claire", "L'événement doit conserver le lieu de travail et la cible de l'information.");
    }

    private static void TestOldInformationReliabilityDecreases()
    {
        var runtime = PrepareInformationRuntime();
        runtime.Clock.Advance(10 * 1440);
        Assert(runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Information", 10m, out InformationOffer? offer, out string error), error);
        Assert(offer!.Reliability < 0.85f && offer.Reliability >= 0.35f, "La fiabilité d'une information ancienne doit diminuer sans sortir de ses bornes.");
    }

    private static void TestInformationSequencesContinueAfterRestore()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = PrepareInformationRuntime();
            Assert(runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "a", "Information", 10m, out InformationOffer? first, out string error), error);
            Assert(runtime.BuyInformation("res-bruno", first!.Id, out error), error);
            Assert(runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "b", "Information", 10m, out _, out error), error);
            runtime.Save(path);
            runtime.InformationMarket.Restore(Array.Empty<InformationOffer>(), Array.Empty<InformationTransaction>(), Array.Empty<WorldEvent>(), 0, 0, 0);
            runtime.Load(path);
            Assert(runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "c", "Information", 10m, out InformationOffer? third, out error), error);
            Assert(third!.Id == "info-offer-3", "La séquence des offres doit reprendre après restauration.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestUnpurchasedOfferPersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = PrepareInformationScenario(10m, out InformationOffer offer);
            runtime.Save(path);
            runtime.InformationMarket.Restore(Array.Empty<InformationOffer>(), Array.Empty<InformationTransaction>(), Array.Empty<WorldEvent>(), 0, 0, 0);
            runtime.Load(path);
            InformationOffer restored = runtime.InformationMarket.Offers.Single();
            Assert(restored.Id == offer.Id && restored.Available && restored.Summary == offer.Summary, "Une offre non vendue doit être restaurée intacte.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestPurchasedOfferPersistsAsUnavailable()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = PrepareInformationScenario(10m, out InformationOffer offer);
            Assert(runtime.BuyInformation("res-bruno", offer.Id, out string error), error);
            runtime.Save(path);
            runtime.InformationMarket.Restore(Array.Empty<InformationOffer>(), Array.Empty<InformationTransaction>(), Array.Empty<WorldEvent>(), 0, 0, 0);
            runtime.Load(path);
            Assert(!runtime.InformationMarket.Offers.Single().Available && runtime.InformationMarket.Transactions.Count == 1, "Une offre vendue doit rester indisponible après restauration.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestFlowIsNotRepublishedAfterRestore()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
            runtime.Tick();
            int savedFlowCount = runtime.Flows.Events.Count;
            runtime.Save(path);
            runtime.Flows.Restore(Array.Empty<KeyValuePair<string, string?>>(), Array.Empty<WorldEvent>(), 0);
            runtime.Load(path);
            runtime.Flows.Tick(runtime.City, runtime.Clock);
            Assert(runtime.Flows.Events.Count == savedFlowCount, "Un flux déjà sauvegardé ne doit pas être recréé si aucun résident ne bouge.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestCognitionReadsFlowMemory()
    {
        var runtime = new CitySimulationRuntime();
        runtime.TrySet("resident", "res-alice", "location", "bank-centre", out _);
        runtime.TrySet("resident", "res-claire", "location", "bank-centre", out _);
        runtime.Tick();
        NpcPerception perception = new NpcPerceptionReader().Read(runtime.City, runtime.Clock, runtime.City.Residents["res-claire"], runtime.Absence, runtime.Knowledge);
        Assert(perception.Facts.Any(fact => fact.StartsWith("memory:flow:", StringComparison.Ordinal)), "La perception du MLP doit exposer le volume de flux mémorisés.");
        Assert(perception.Features[5] > 0f, "Les flux mémorisés doivent influencer les caractéristiques transmises au MLP.");
    }

    private static void TestBehaviorProfilesAreBounded()
    {
        var profile = new NpcBehaviorProfile
        {
            RoutineCompliance = -1f,
            Punctuality = 2f,
            PurchaseReliability = -3f,
            Adaptability = 4f,
            StressSensitivity = -2f,
            MaximumDepartureDelayMinutes = 999
        };
        profile.Clamp();
        Assert(profile.RoutineCompliance == 0f && profile.Punctuality == 1f && profile.PurchaseReliability == 0f, "Les probabilités comportementales doivent être bornées.");
        Assert(profile.Adaptability == 1f && profile.StressSensitivity == 0f && profile.MaximumDepartureDelayMinutes == 120, "Les paramètres d'adaptation et de retard doivent être bornés.");
    }

    private static void TestDisabledVariabilityIsStable()
    {
        var city = SeedCity.Create();
        Resident alice = city.Residents["res-alice"];
        alice.Behavior.RoutineCompliance = 0f;
        alice.Behavior.Punctuality = 0f;
        alice.Behavior.PurchaseReliability = 0f;
        var model = new NpcVariabilityModel(42, false);
        var optional = new ScheduleEntry(WeekdayMask.EveryDay, 9 * 60, 10 * 60, ActivityKind.Recreation, "central-park");
        var commute = new ScheduleEntry(WeekdayMask.EveryDay, 7 * 60, 7 * 60 + 30, ActivityKind.Commute, "bank-centre");
        var purchase = new ScheduleEntry(WeekdayMask.EveryDay, 9 * 60, 10 * 60, ActivityKind.GroceryShopping, "supermarket-commercial");
        Assert(!model.ShouldSkip(alice, optional, 540) && model.DepartureDelay(alice, commute, 420) == 0 && model.ShouldPurchase(alice, purchase, 540), "La variabilité désactivée doit laisser les routines déterministes.");
    }

    private static void TestVariabilityIsReproducible()
    {
        var city = SeedCity.Create();
        Resident alice = city.Residents["res-alice"];
        var optional = new ScheduleEntry(WeekdayMask.EveryDay, 9 * 60, 10 * 60, ActivityKind.Recreation, "central-park");
        var commute = new ScheduleEntry(WeekdayMask.EveryDay, 7 * 60, 7 * 60 + 30, ActivityKind.Commute, "bank-centre");
        var purchase = new ScheduleEntry(WeekdayMask.EveryDay, 9 * 60, 10 * 60, ActivityKind.GroceryShopping, "supermarket-commercial");
        var first = new NpcVariabilityModel(77, true);
        var second = new NpcVariabilityModel(77, true);
        Assert(first.ShouldSkip(alice, optional, 540) == second.ShouldSkip(alice, optional, 540), "Une même graine doit produire le même choix d'activité.");
        Assert(first.DepartureDelay(alice, commute, 420) == second.DepartureDelay(alice, commute, 420), "Une même graine doit produire le même retard.");
        Assert(first.ShouldPurchase(alice, purchase, 540) == second.ShouldPurchase(alice, purchase, 540), "Une même graine doit produire le même choix d'achat.");
    }

    private static void TestZeroComplianceSkipsOptionalActivity()
    {
        var city = SeedCity.Create();
        Resident alice = city.Residents["res-alice"];
        alice.Behavior.RoutineCompliance = 0f;
        var activity = new ScheduleEntry(WeekdayMask.EveryDay, 9 * 60, 10 * 60, ActivityKind.Recreation, "central-park");
        Assert(new NpcVariabilityModel(1, true).ShouldSkip(alice, activity, 540), "Une observance nulle doit toujours permettre de manquer une activité optionnelle.");
    }

    private static void TestFullComplianceKeepsOptionalActivity()
    {
        var city = SeedCity.Create();
        Resident alice = city.Residents["res-alice"];
        alice.Behavior.RoutineCompliance = 1f;
        var activity = new ScheduleEntry(WeekdayMask.EveryDay, 9 * 60, 10 * 60, ActivityKind.Recreation, "central-park");
        Assert(!new NpcVariabilityModel(1, true).ShouldSkip(alice, activity, 540), "Une observance totale doit conserver une activité optionnelle.");
    }

    private static void TestZeroPunctualityUsesMaximumDelay()
    {
        var city = SeedCity.Create();
        Resident alice = city.Residents["res-alice"];
        alice.Behavior.Punctuality = 0f;
        alice.Behavior.MaximumDepartureDelayMinutes = 9;
        var commute = new ScheduleEntry(WeekdayMask.EveryDay, 7 * 60, 7 * 60 + 30, ActivityKind.Commute, "bank-centre");
        Assert(new NpcVariabilityModel(1, true).DepartureDelay(alice, commute, 420) == 9, "Une ponctualité nulle doit utiliser tout le retard autorisé.");
    }

    private static void TestFullPunctualityHasNoDelay()
    {
        var city = SeedCity.Create();
        Resident alice = city.Residents["res-alice"];
        alice.Behavior.Punctuality = 1f;
        alice.Behavior.MaximumDepartureDelayMinutes = 30;
        var commute = new ScheduleEntry(WeekdayMask.EveryDay, 7 * 60, 7 * 60 + 30, ActivityKind.Commute, "bank-centre");
        Assert(new NpcVariabilityModel(1, true).DepartureDelay(alice, commute, 420) == 0, "Une ponctualité totale ne doit pas retarder le départ.");
    }

    private static void TestZeroPurchaseReliabilitySkipsPurchase()
    {
        var runtime = new CitySimulationRuntime(4, true);
        Resident alice = runtime.City.Residents["res-alice"];
        alice.Behavior.RoutineCompliance = 1f;
        alice.Behavior.PurchaseReliability = 0f;
        runtime.Clock.RestoreTotalMinutes(6 * 1440 + 8 * 60 + 59);
        runtime.Advance(30);
        Assert(runtime.Routines.Events.Any(item => item.Type == "purchase_skipped" && item.SourceNpcId == alice.Id), "Une fiabilité d'achat nulle doit produire un renoncement observable.");
        Assert(runtime.Routines.Purchases.All(item => item.ResidentId != alice.Id), "Aucun achat ne doit être enregistré pour une fiabilité nulle.");
    }

    private static void TestFullPurchaseReliabilityAllowsPurchase()
    {
        var runtime = new CitySimulationRuntime(4, true);
        Resident alice = runtime.City.Residents["res-alice"];
        alice.Behavior.RoutineCompliance = 1f;
        alice.Behavior.PurchaseReliability = 1f;
        runtime.Clock.RestoreTotalMinutes(6 * 1440 + 8 * 60 + 59);
        runtime.Advance(30);
        Assert(runtime.Routines.Purchases.Any(item => item.ResidentId == alice.Id), "Une fiabilité d'achat totale doit laisser la routine acheter si le stock et l'argent le permettent.");
    }

    private static void TestNpcCanMissActivityAndAdapt()
    {
        var runtime = new CitySimulationRuntime(9, true);
        Resident alice = runtime.City.Residents["res-alice"];
        alice.Behavior.RoutineCompliance = 0f;
        runtime.Clock.RestoreTotalMinutes(6 * 1440 + 8 * 60 + 59);
        runtime.Tick();
        Assert(runtime.Routines.Events.Any(item => item.Type == "routine_activity_skipped" && item.SourceNpcId == alice.Id), "Le PNJ doit pouvoir manquer une activité optionnelle.");
        Assert(alice.Adaptation.MissedActivities > 0 && alice.CurrentLocationId == alice.HomeBuildingId, "Le PNJ doit rester dans son lieu de repli et enregistrer l'adaptation.");
    }

    private static void TestNpcDelayIsRemembered()
    {
        var runtime = new CitySimulationRuntime(3, true);
        Resident alice = runtime.City.Residents["res-alice"];
        alice.LocationManualOverride = true;
        runtime.Tick();
        alice.LocationManualOverride = false;
        alice.Behavior.Punctuality = 0f;
        alice.Behavior.MaximumDepartureDelayMinutes = 5;
        runtime.Clock.RestoreTotalMinutes(1440 + 7 * 60 + 29);
        runtime.Tick();
        Assert(runtime.Routines.Events.Any(item => item.Type == "routine_departure_delayed" && item.SourceNpcId == alice.Id), "Le retard doit apparaître dans les événements de routine.");
        Assert(alice.Adaptation.DelayedDepartures > 0, "Le PNJ doit conserver la trace de son retard.");
    }

    private static void TestBlockedRouteCreatesAdaptation()
    {
        var runtime = new CitySimulationRuntime(8, true);
        foreach (RoadSegment segment in runtime.Roads.Segments.Values) segment.Closed = true;
        runtime.Advance(2);
        Resident alice = runtime.City.Residents["res-alice"];
        Assert(runtime.Routines.Events.Any(item => item.Type == "routine_travel_blocked" && item.SourceNpcId == alice.Id), "Un itinéraire bloqué doit être observable.");
        Assert(alice.Adaptation.Disruptions > 0 && alice.Adaptation.DisruptionLevel > 0f, "Un itinéraire bloqué doit alimenter l'état d'adaptation.");
    }

    private static void TestAdaptationRecovers()
    {
        var adaptation = new NpcAdaptationState();
        adaptation.RecordDisruption(10, "route fermée");
        float initial = adaptation.DisruptionLevel;
        adaptation.Recover(20, 1f);
        Assert(adaptation.DisruptionLevel < initial, "L'adaptation doit récupérer progressivement selon l'adaptabilité.");
        Assert(adaptation.Disruptions == 1 && adaptation.LastReason == "route fermée", "La récupération ne doit pas effacer l'historique de la perturbation.");
    }

    private static void TestBehaviorStatePersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime(22, true);
            Resident alice = runtime.City.Residents["res-alice"];
            alice.Behavior.RoutineCompliance = 0.12f;
            alice.Behavior.Punctuality = 0.34f;
            alice.Adaptation.RecordMissed(runtime.Clock.TotalMinutes, "test");
            runtime.Save(path);
            alice.Behavior.RoutineCompliance = 1f;
            alice.Adaptation.Restore(0, 0, 0, 0, -1, 0f, null);
            runtime.Load(path);
            Assert(Math.Abs(alice.Behavior.RoutineCompliance - 0.12f) < 0.001f && Math.Abs(alice.Behavior.Punctuality - 0.34f) < 0.001f, "Le profil comportemental doit être restauré.");
            Assert(alice.Adaptation.MissedActivities == 1 && alice.Adaptation.LastReason == "test", "L'état d'adaptation doit être restauré.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestVariabilityConfigurationPersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime(1234, true);
            runtime.Save(path);
            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Assert(restored.Variability.Enabled && restored.Variability.Seed == 1234, "La graine et l'activation de la variabilité doivent être restaurées.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestAutonomousRunnerAdvancesAndReports()
    {
        var runner = new WorldAutonomousRunner(17);
        IReadOnlyList<WorldRunSnapshot> reports = runner.Run(120, 60);
        Assert(reports.Count == 2, "Deux rapports doivent être produits pour 120 minutes avec une périodicité de 60 minutes.");
        Assert(runner.Runtime.Clock.TotalMinutes == 7 * 60 + 50 + 120, "L'exécuteur autonome doit avancer l'horloge du nombre exact de minutes demandé.");
        Assert(reports[^1].FlowEvents > 0 && reports[^1].ResidentsInCity > 0, "Le rapport autonome doit exposer un monde vivant.");
    }

    private static void TestAutonomousRunnerIsReproducible()
    {
        var first = new WorldAutonomousRunner(88).Run(240, 60).Select(report => report.Format()).ToArray();
        var second = new WorldAutonomousRunner(88).Run(240, 60).Select(report => report.Format()).ToArray();
        Assert(first.SequenceEqual(second), "Une même graine doit permettre de rejouer exactement le même scénario autonome.");
    }

    private static void TestAutonomousRunnerReportsAdaptationMetrics()
    {
        var runner = new WorldAutonomousRunner(17);
        WorldRunSnapshot report = runner.Run(24 * 60, 24 * 60).Single();
        Assert(report.MissedActivities >= 0 && report.DelayedDepartures >= 0 && report.Disruptions >= 0, "Les métriques d'adaptation doivent rester valides.");
        Assert(report.AdaptedResidents <= runner.Runtime.City.Residents.Count, "Le nombre de PNJ adaptés doit rester borné par la population.");
    }

    private static void TestAutonomousRunnerReportsInstitutions()
    {
        var runner = new WorldAutonomousRunner(17);
        WorldRunSnapshot report = runner.Run(120, 120).Single();
        Assert(report.InstitutionRequests >= report.InstitutionResolved, "Le nombre de demandes institutionnelles résolues ne peut pas dépasser les demandes produites.");
        Assert(report.InstitutionDispatches >= 0 && report.InstitutionPatrols >= 0, "Les métriques de dispatch et de patrouille doivent être positives ou nulles.");
        Assert(report.BusyInstitutionUnits <= runner.Runtime.Institutions.Units.Count, "Le nombre d'unités occupées doit rester borné par les unités présentes.");
    }

    private static void TestWorldTraceWritesTicksAndEvents()
    {
        string path = TemporarySavePath() + ".jsonl";
        try
        {
            var runner = new WorldAutonomousRunner(17);
            WorldTraceResult result = WorldSimulationTrace.RunAndWrite(runner, 30, path, 10);
            string[] lines = File.ReadAllLines(path);
            Assert(result.Snapshots == 30 && result.Events > 0, "Le journal doit enregistrer chaque tick et les événements produits.");
            Assert(lines.Length == result.Lines, "Le nombre de lignes annoncé doit correspondre au fichier.");
            Assert(lines.Any(line => line.Contains("\"Kind\":\"event\"", StringComparison.Ordinal)), "Le journal doit contenir des lignes d'événements.");
            Assert(lines.Any(line => line.Contains("\"Kind\":\"tick\"", StringComparison.Ordinal)), "Le journal doit contenir des lignes de tick.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestWorldTraceIsReproducible()
    {
        string firstPath = TemporarySavePath() + ".jsonl";
        string secondPath = TemporarySavePath() + ".jsonl";
        try
        {
            WorldSimulationTrace.RunAndWrite(new WorldAutonomousRunner(21), 45, firstPath, 15);
            WorldSimulationTrace.RunAndWrite(new WorldAutonomousRunner(21), 45, secondPath, 15);
            Assert(File.ReadAllText(firstPath) == File.ReadAllText(secondPath), "Une même graine doit produire un journal identique.");
        }
        finally
        {
            DeleteTemporarySave(firstPath);
            DeleteTemporarySave(secondPath);
        }
    }

    private static void TestExpandedCityContainsDeviance()
    {
        CityWorld city = SeedCity.Create();
        Assert(city.Residents.Count >= 40, "La ville étendue doit dépasser la population du prototype initial.");
        Assert(city.Residents.Values.Any(resident => resident.Archetype == NpcArchetype.Dealer), "La ville doit contenir au moins un dealer.");
        Assert(city.Residents.Values.Any(resident => resident.Archetype == NpcArchetype.Pickpocket), "La ville doit contenir au moins un voleur à la tire.");
        Assert(city.CriminalGroups.Count >= 2 && city.CrimePoints.Count >= 3, "Les groupes et points criminels doivent être des données du monde.");
        Assert(city.Buildings.Values.Any(building => building.ControllingGroupId is not null), "Au moins un bâtiment doit être contrôlé par un groupe criminel.");
        Assert(city.Validate().Count == 0, string.Join("; ", city.Validate()));
    }

    private static void TestExpandedRoadNetworkIsConnected()
    {
        CityWorld city = SeedCity.Create();
        string origin = city.Buildings.Keys.OrderBy(id => id, StringComparer.Ordinal).First();
        foreach (string destination in city.Buildings.Keys)
            Assert(city.Roads.FindRoute(origin, destination) is not null, $"Aucun itinéraire étendu vers {destination}.");
    }

    private static void TestTrafficSignsAreReadable()
    {
        CityWorld city = SeedCity.Create();
        Assert(city.Roads.TrafficSigns.Values.Any(sign => sign.ControlKind == TrafficControlKind.Stop), "La ville doit contenir un stop.");
        Assert(city.Roads.TrafficSigns.Values.Any(sign => sign.ControlKind == TrafficControlKind.Yield), "La ville doit contenir un cédez-le-passage.");
        TrafficSign sign = city.Roads.TrafficSigns.Values.First();
        TrafficRuleObservation observation = TrafficRuleReader.Read(city.Roads, sign.RoadSegmentId, 120);
        Assert(observation.SegmentId == sign.RoadSegmentId && observation.SpeedLimitKmh > 0 && observation.SignId == sign.Id, "Un PNJ doit pouvoir lire la vitesse et le contrôle du segment.");
    }

    private static void TestCriminalActivityEmerges()
    {
        var runtime = new CitySimulationRuntime(12, true);
        Resident dealer = runtime.City.Residents["res-dealer-east"];
        CrimePoint point = runtime.City.CrimePoints["crimepoint-east-nightclub"];
        Resident customer = runtime.City.Residents["res-quentin"];
        dealer.CurrentLocationId = point.BuildingId;
        customer.CurrentLocationId = point.BuildingId;
        customer.Economy.DrugDemandUnits = 1;
        customer.PersonalCash = point.UnitPrice;
        runtime.Clock.RestoreTotalMinutes(12 * 60);
        runtime.Economy.ResolveMarkets(runtime.City, runtime.Clock);
        Assert(runtime.Economy.Events.Any(worldEvent => worldEvent.Type == "drug_sale" && worldEvent.SourceNpcId == dealer.Id), "Une vente doit émerger d'une demande solvable et d'une présence au point.");
    }

    private static void TestWageIsPaid()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        Organization employer = runtime.City.Organizations["org-bank"];
        decimal before = alice.PersonalCash;
        decimal employerBefore = employer.Cash;
        runtime.Clock.RestoreTotalMinutes(8 * 60 - 1);
        runtime.Tick();
        Assert(alice.PersonalCash == before + alice.Economy.DailyWage - alice.Economy.WeeklyRentShare, "Le salaire doit augmenter l'argent personnel puis sa part de loyer doit être prélevée.");
        Assert(employer.Cash == employerBefore - alice.Economy.DailyWage, "Le salaire doit sortir de la trésorerie de l'employeur.");
        Assert(runtime.Economy.Events.Any(worldEvent => worldEvent.Type == "wage_paid" && worldEvent.TargetNpcId == alice.Id), "Le paiement doit être journalisé.");
    }

    private static void TestRentIsPaid()
    {
        var runtime = new CitySimulationRuntime();
        Household household = runtime.City.Households["home-martin"];
        Resident[] residents = household.ResidentIds.Select(id => runtime.City.Residents[id]).ToArray();
        foreach (Resident resident in residents) resident.Economy.DailyWage = 0m;
        decimal before = residents.Sum(resident => resident.PersonalCash);
        runtime.Clock.RestoreTotalMinutes(8 * 60 - 1);
        runtime.Tick();
        decimal after = residents.Sum(resident => resident.PersonalCash);
        Assert(after == before - household.WeeklyRent && household.RentArrears == 0m, "Chaque PNJ doit payer sa part du loyer hebdomadaire.");
        Assert(runtime.Economy.Events.Any(worldEvent => worldEvent.Type == "rent_paid" && worldEvent.TargetNpcId == household.AddressBuildingId), "Le loyer payé doit être journalisé.");
    }

    private static void TestRentCreatesArrears()
    {
        var runtime = new CitySimulationRuntime();
        Household household = runtime.City.Households["home-martin"];
        foreach (string residentId in household.ResidentIds)
        {
            Resident resident = runtime.City.Residents[residentId];
            resident.PersonalCash = 0m;
            resident.Economy.DailyWage = 0m;
            resident.Economy.RentArrears = 0m;
        }
        runtime.Clock.RestoreTotalMinutes(8 * 60 - 1);
        runtime.Tick();
        Assert(household.RentArrears == household.WeeklyRent, "Un manque de trésorerie doit créer un arriéré.");
        Assert(runtime.Economy.Events.Any(worldEvent => worldEvent.Type == "rent_missed"), "Le loyer impayé doit être journalisé.");
    }

    private static void TestFoodConsumption()
    {
        var runtime = new CitySimulationRuntime();
        Household household = runtime.City.Households["home-martin"];
        Resident alice = runtime.City.Residents["res-alice"];
        alice.Economy.FoodUnits = 0;
        runtime.Clock.RestoreTotalMinutes(7 * 60 - 1);
        runtime.Tick();
        Assert(alice.Economy.FoodUnits == 0 && alice.Economy.LastFoodConsumptionDay == runtime.Clock.Day, "La consommation quotidienne doit réduire le stock alimentaire du PNJ.");
        Assert(runtime.Economy.Events.Any(worldEvent => worldEvent.Type == "food_shortage" && worldEvent.SourceNpcId == alice.Id), "Une consommation supérieure au stock doit créer une pénurie individuelle.");
    }

    private static void TestFoodNeedTriggersShopping()
    {
        var runtime = new CitySimulationRuntime();
        Household household = runtime.City.Households["home-martin"];
        Resident alice = runtime.City.Residents["res-alice"];
        alice.Economy.FoodUnits = 0;
        runtime.Clock.RestoreTotalMinutes(17 * 60 + 29);
        runtime.Tick();
        Assert(runtime.Economy.PriorityActivity(runtime.City, alice, runtime.Clock) is not null, "Le stock bas doit produire une activité de ravitaillement individuelle.");
        runtime.Advance(20);
        Assert(runtime.Economy.FoodPurchases.Any(purchase => purchase.ResidentId == alice.Id), "Le déplacement vers le fournisseur doit aboutir à l'achat du PNJ concerné.");
        Assert(household.FoodUnits > 0, "L'achat doit restaurer le stock du foyer.");
    }

    private static void TestGenericProductNeedTriggersSupplier()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        alice.Economy.FoodUnits = alice.Economy.FoodCapacity;
        alice.ProductThresholds["produits-menagers"] = 0;
        runtime.Clock.RestoreTotalMinutes(17 * 60 + 29);
        runtime.Tick();
        ScheduleEntry? activity = runtime.Economy.PriorityActivity(runtime.City, alice, runtime.Clock);
        Assert(activity is not null && activity.LocationId == "supermarket-commercial" && activity.Note == "economic-product:produits-menagers", "Un manque générique doit sélectionner le fournisseur déclaré.");
        runtime.Advance(20);
        Assert(runtime.Economy.FoodPurchases.Any(purchase => purchase.ItemId == "produits-menagers"), "Le même mécanisme doit effectuer l'achat du produit générique.");
    }

    private static void TestDrugSaleRequiresEconomicState()
    {
        var runtime = new CitySimulationRuntime();
        Resident dealer = runtime.City.Residents["res-dealer-east"];
        Resident customer = runtime.City.Residents["res-quentin"];
        CrimePoint point = runtime.City.CrimePoints["crimepoint-east-nightclub"];
        dealer.CurrentLocationId = point.BuildingId;
        customer.CurrentLocationId = point.BuildingId;
        customer.Economy.DrugDemandUnits = 1;
        customer.PersonalCash = point.UnitPrice;
        int stock = point.Stock;
        decimal cash = customer.PersonalCash;
        runtime.Clock.RestoreTotalMinutes(20 * 60);
        runtime.Economy.ResolveMarkets(runtime.City, runtime.Clock);
        Assert(runtime.Economy.Events.Any(worldEvent => worldEvent.Type == "drug_sale" && worldEvent.TargetNpcId == customer.Id), "La transaction doit exister.");
        Assert(customer.PersonalCash == cash - point.UnitPrice && point.Stock == stock - 1 && customer.Economy.DrugDemandUnits == 0, "La transaction doit déplacer argent, stock et demande.");
    }

    private static void TestDrugSaleNeedsSolvency()
    {
        var runtime = new CitySimulationRuntime();
        Resident dealer = runtime.City.Residents["res-dealer-east"];
        Resident customer = runtime.City.Residents["res-quentin"];
        CrimePoint point = runtime.City.CrimePoints["crimepoint-east-nightclub"];
        dealer.CurrentLocationId = point.BuildingId;
        customer.CurrentLocationId = point.BuildingId;
        customer.Economy.DrugDemandUnits = 1;
        customer.PersonalCash = 0m;
        runtime.Clock.RestoreTotalMinutes(20 * 60);
        runtime.Economy.ResolveMarkets(runtime.City, runtime.Clock);
        Assert(!runtime.Economy.Events.Any(worldEvent => worldEvent.Type == "drug_sale"), "Une demande sans argent ne doit pas produire de transaction.");
        Assert(customer.Economy.DrugDemandUnits == 1, "La demande non solvable doit rester en attente.");
    }

    private static void TestEconomicResolutionIsDeterministic()
    {
        var first = new CitySimulationRuntime();
        var second = new CitySimulationRuntime();
        ConfigureDrugTest(first);
        ConfigureDrugTest(second);
        first.Clock.RestoreTotalMinutes(20 * 60);
        second.Clock.RestoreTotalMinutes(20 * 60);
        first.Economy.ResolveMarkets(first.City, first.Clock);
        second.Economy.ResolveMarkets(second.City, second.Clock);
        Assert(first.Economy.Events.Select(item => item.Type).SequenceEqual(second.Economy.Events.Select(item => item.Type)), "Les transactions doivent suivre le même résultat à état identique.");
        Assert(first.City.CrimePoints["crimepoint-east-nightclub"].Stock == second.City.CrimePoints["crimepoint-east-nightclub"].Stock, "Le stock final doit être identique.");
    }

    private static void TestEconomicStatePersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            Resident alice = runtime.City.Residents["res-alice"];
            alice.Economy.FoodUnits = 3;
            alice.Economy.RentArrears = 55m;
            runtime.City.Residents["res-quentin"].Economy.DrugDemandUnits = 2;
            runtime.Save(path);
            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Resident restoredAlice = restored.City.Residents["res-alice"];
            Assert(restoredAlice.Economy.FoodUnits == 3 && restoredAlice.Economy.RentArrears == 55m, "Le stock et les arriérés individuels doivent être restaurés.");
            Assert(restored.City.Residents["res-quentin"].Economy.DrugDemandUnits == 2, "La demande économique du PNJ doit être restaurée.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestEconomicStateIsPerResident()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        Resident bruno = runtime.City.Residents["res-bruno"];
        alice.Economy.FoodUnits = 0;
        bruno.Economy.FoodUnits = bruno.Economy.FoodCapacity;
        runtime.Clock.RestoreTotalMinutes(17 * 60 + 29);
        runtime.Tick();
        Assert(runtime.Economy.PriorityActivity(runtime.City, alice, runtime.Clock) is not null, "Le PNJ en pénurie doit chercher son produit.");
        Assert(runtime.Economy.PriorityActivity(runtime.City, bruno, runtime.Clock) is null, "Le PNJ du même foyer qui possède encore du stock ne doit pas être envoyé acheter le même produit.");
        runtime.Advance(20);
        Assert(alice.Inventory.GetValueOrDefault("food-ration") > 0, "L'achat doit appartenir à Alice.");
        Assert(bruno.Inventory.GetValueOrDefault("food-ration") == 0, "Bruno ne doit pas recevoir l'inventaire d'Alice.");
    }

    private static void TestRentIsPerResident()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        Resident bruno = runtime.City.Residents["res-bruno"];
        alice.Economy.DailyWage = 0m;
        bruno.Economy.DailyWage = 0m;
        alice.PersonalCash = 0m;
        bruno.PersonalCash = bruno.Economy.WeeklyRentShare;
        runtime.Clock.RestoreTotalMinutes(8 * 60 - 1);
        runtime.Tick();
        Assert(alice.Economy.RentArrears == alice.Economy.WeeklyRentShare, "La dette doit rester sur le PNJ incapable de payer.");
        Assert(bruno.Economy.RentArrears == 0m, "Le PNJ solvable doit payer sa propre part.");
        Assert(runtime.Economy.Events.Any(item => item.Type == "rent_missed" && item.SourceNpcId == alice.Id), "Le défaut doit identifier le PNJ concerné.");
        Assert(runtime.Economy.Events.Any(item => item.Type == "rent_paid" && item.SourceNpcId == bruno.Id), "Le paiement doit identifier le PNJ concerné.");
    }

    private static void TestSocialRelationsAreDirectedAndBounded()
    {
        var city = SeedCity.Create();
        SocialRelationState? forward = city.FindSocialRelation("res-alice", "res-claire");
        SocialRelationState? reverse = city.FindSocialRelation("res-claire", "res-alice");
        if (forward is null || reverse is null) throw new InvalidOperationException("Chaque relation sociale doit être disponible dans les deux directions.");
        Assert(forward.Opinion is >= -100 and <= 100 && reverse.Opinion is >= -100 and <= 100, "Les opinions doivent être bornées.");
        Assert(forward.Id != reverse.Id, "Les opinions des deux PNJ doivent être stockées séparément.");
    }

    private static void TestReportingChangesTargetOpinion()
    {
        var runtime = new CitySimulationRuntime();
        SocialRelationState targetView = runtime.City.FindSocialRelation("res-alice", "res-claire")!;
        SocialRelationState sourceView = runtime.City.FindSocialRelation("res-claire", "res-alice")!;
        int targetBefore = targetView.Opinion;
        int sourceBefore = sourceView.Opinion;
        WorldEvent report = new(1, runtime.Clock.Day, runtime.Clock.MinuteOfDay, "npc_intent_NotifySupervisor", "res-claire", "res-alice", "Claire signale l'absence d'Alice.", false);
        IReadOnlyList<SocialChange> changes = runtime.Social.ApplyEvent(runtime.City, report, runtime.Clock.TotalMinutes);
        Assert(changes.Count == 2, "Un événement relationnel doit actualiser les deux points de vue.");
        Assert(targetView.Opinion == targetBefore - 12, "Le PNJ signalé doit dégrader l'opinion qu'il a du rapporteur.");
        Assert(sourceView.Opinion == sourceBefore + 1, "Le rapporteur doit aussi recevoir la contrepartie positive prévue par la règle.");
    }

    private static void TestGenericSocialEventUsesSameEngine()
    {
        var runtime = new CitySimulationRuntime();
        SocialRelationState targetView = runtime.City.FindSocialRelation("res-alice", "res-claire")!;
        int before = targetView.Opinion;
        WorldEvent betrayal = new(1, runtime.Clock.Day, runtime.Clock.MinuteOfDay, "custom_betrayal", "res-claire", "res-alice", "Événement de test.", false);
        runtime.Social.ApplyEvent(runtime.City, betrayal, runtime.Clock.TotalMinutes);
        Assert(targetView.Opinion < before, "Un événement générique doit pouvoir produire une conséquence sociale sans code dédié dans le scénario.");
    }

    private static void TestSocialImpactsStayBounded()
    {
        var runtime = new CitySimulationRuntime();
        SocialRelationState relation = runtime.City.FindSocialRelation("res-alice", "res-claire")!;
        for (int index = 0; index < 30; index++)
            runtime.Social.ApplyEvent(runtime.City, new WorldEvent(index + 1, 1, index, "social_betrayal", "res-claire", "res-alice", "test", false), index);
        Assert(relation.Opinion == -100 && relation.Trust == -100, "Les impacts négatifs accumulés doivent être plafonnés à -100.");
        for (int index = 0; index < 30; index++)
            runtime.Social.ApplyEvent(runtime.City, new WorldEvent(index + 100, 1, index, "social_help", "res-claire", "res-alice", "test", false), index);
        Assert(relation.Opinion is >= -100 and <= 100 && relation.Trust is >= -100 and <= 100, "Les impacts contradictoires doivent rester dans l'intervalle.");
    }

    private static void TestSocialStatePersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            SocialRelationState relation = runtime.City.FindSocialRelation("res-alice", "res-claire")!;
            runtime.Social.ApplyEvent(runtime.City, new WorldEvent(1, 1, 1, "npc_intent_NotifySupervisor", "res-claire", "res-alice", "test", false), 1);
            int opinion = relation.Opinion;
            int interactions = relation.InteractionCount;
            runtime.Save(path);
            var restored = new CitySimulationRuntime();
            restored.Load(path);
            SocialRelationState restoredRelation = restored.City.FindSocialRelation("res-alice", "res-claire")!;
            Assert(restoredRelation.Opinion == opinion && restoredRelation.InteractionCount == interactions, "L'état social dirigé doit être restauré.");
            Assert(restored.Social.Events.Count == runtime.Social.Events.Count, "Le journal social doit être restauré.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestCognitionPublishesSocialConsequences()
    {
        var runtime = new CitySimulationRuntime();
        MakeAliceAbsent(runtime);
        SocialRelationState relation = runtime.City.FindSocialRelation("res-alice", "res-claire")!;
        int before = relation.Opinion;
        runtime.Advance(75);
        Assert(runtime.Social.Events.Any(item => item.Type == "social_opinion_changed"), "Une action cognitive publiée doit alimenter le journal social.");
        Assert(relation.Opinion != before, "L'opinion doit évoluer lorsque le PNJ absent devient la cible d'une réaction.");
    }

    private static void TestCausalRuleSchedulesDelayedConsequence()
    {
        var runtime = new CitySimulationRuntime();
        WorldEvent shortage = new(1, 1, 100, "food_shortage", "res-alice", "house-north-01", "Pénurie de test", false)
        {
            EventId = "event-shortage-test",
            CausalChainId = "chain-shortage-test"
        };
        runtime.Causality.Observe(shortage, 100);
        Assert(runtime.Causality.Pending.Count == 1 && runtime.Causality.Pending[0].ExecuteAtMinute == 160, "Une pénurie doit programmer une conséquence à +60 minutes.");
        runtime.Clock.RestoreTotalMinutes(159);
        Assert(runtime.Causality.Advance(runtime.Clock).Count == 0, "La conséquence ne doit pas être produite avant son échéance.");
        runtime.Clock.Advance(1);
        Assert(runtime.Causality.Advance(runtime.Clock).Single().Type == "economic_stress", "La conséquence doit apparaître à l'échéance.");
    }

    private static void TestCausalEventKeepsAncestry()
    {
        var runtime = new CitySimulationRuntime();
        WorldEvent shortage = new(1, 1, 100, "food_shortage", "res-alice", "house-north-01", "Pénurie de test", false)
        {
            EventId = "event-parent-test",
            CausalChainId = "chain-test"
        };
        runtime.Causality.Observe(shortage, 100);
        runtime.Clock.RestoreTotalMinutes(160);
        WorldEvent consequence = runtime.Causality.Advance(runtime.Clock).Single();
        Assert(consequence.ParentEventId == "event-parent-test" && consequence.CausalChainId == "chain-test", "Une conséquence doit conserver son parent et sa chaîne causale.");
    }

    private static void TestCausalEventIsDeduplicated()
    {
        var runtime = new CitySimulationRuntime();
        WorldEvent shortage = new(1, 1, 100, "food_shortage", "res-alice", "house-north-01", "Pénurie de test", false)
        {
            EventId = "event-duplicate-test"
        };
        runtime.Causality.Observe(shortage, 100);
        runtime.Causality.Observe(shortage, 100);
        Assert(runtime.Causality.Pending.Count == 1, "Le même événement publié deux fois ne doit programmer qu'une conséquence.");
    }

    private static void TestRuntimePublishesCausalConsequence()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        alice.Economy.FoodUnits = 0;
        runtime.Clock.RestoreTotalMinutes(6 * 1440 + 7 * 60 - 1);
        runtime.Tick();
        Assert(runtime.Economy.Events.Any(item => item.Type == "food_shortage" && item.SourceNpcId == alice.Id), "Le fait initial de pénurie doit être produit par l'économie.");
        runtime.Advance(60);
        StoredWorldEvent consequence = runtime.Events.Events.FirstOrDefault(item => item.Event.Type == "economic_stress")
            ?? throw new InvalidOperationException("La conséquence économique différée n'a pas été publiée.");
        Assert(consequence.Event.ParentEventId is not null && consequence.Event.CausalChainId is not null, "Le runtime doit publier l'ascendance de la conséquence.");
    }

    private static void TestCausalQueuePersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            WorldEvent shortage = new(1, 1, 100, "food_shortage", "res-alice", "house-north-01", "Pénurie de test", false)
            {
                EventId = "event-persistent-causal"
            };
            runtime.Causality.Observe(shortage, runtime.Clock.TotalMinutes);
            runtime.Save(path);
            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Assert(restored.Causality.Pending.Count == 1 && restored.Causality.ObservedEventIds.Contains("event-persistent-causal"), "La file et la déduplication causales doivent être sauvegardées.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestVisibleEventProducesIndividualReactions()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Residents["res-alice"].CurrentLocationId = "parking-centre";
        runtime.City.Residents["res-elise"].CurrentLocationId = "parking-centre";
        WorldEvent pickpocket = new(1, 1, 1, "pickpocket_attempt", "res-pickpocket-east", "res-alice", "Vol à la tire observé.", false)
        {
            EventId = "event-reaction-visible",
            LocationId = "parking-centre"
        };

        IReadOnlyList<NpcReactionDecision> decisions = runtime.Reactions.Observe(runtime.City, runtime.Knowledge, pickpocket, runtime.Clock.TotalMinutes);
        NpcReactionDecision victim = decisions.Single(decision => decision.ObserverId == "res-alice");
        NpcReactionDecision police = decisions.Single(decision => decision.ObserverId == "res-elise");
        Assert(victim.Perception.IsTarget, "La victime doit percevoir l'événement comme une atteinte directe.");
        Assert(victim.SelectedReaction != police.SelectedReaction, "Deux PNJ différents ne doivent pas être obligés de choisir la même réaction.");
        Assert(runtime.Reactions.Events.Count == decisions.Count, "Chaque réaction sélectionnée doit devenir un événement observable.");
    }

    private static void TestInvisibleEventProducesNoReaction()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Residents["res-alice"].CurrentLocationId = "house-north-01";
        WorldEvent hidden = new(1, 1, 1, "pickpocket_attempt", "res-pickpocket-east", "res-bruno", "Vol hors de vue.", false)
        {
            EventId = "event-reaction-hidden",
            LocationId = "parking-centre"
        };

        IReadOnlyList<NpcReactionDecision> decisions = runtime.Reactions.Observe(runtime.City, runtime.Knowledge, hidden, runtime.Clock.TotalMinutes);
        Assert(decisions.All(decision => decision.ObserverId is "res-pickpocket-east" or "res-bruno"), "Un PNJ extérieur ne doit pas recevoir un événement privé hors de sa vue.");
        Assert(!decisions.Any(decision => decision.ObserverId == "res-alice"), "Alice ne doit pas réagir à un événement privé éloigné.");
    }

    private static void TestReactionKeepsPerceivedEventParent()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Residents["res-alice"].CurrentLocationId = "parking-centre";
        WorldEvent accident = new(1, 1, 1, "traffic_accident", "res-deviant-driver", "vehicle-driver", "Accident observé.", true)
        {
            EventId = "event-reaction-parent",
            CausalChainId = "chain-reaction-parent",
            LocationId = "parking-centre"
        };

        runtime.Reactions.Observe(runtime.City, runtime.Knowledge, accident, runtime.Clock.TotalMinutes);
        Assert(runtime.Reactions.Events.Any(item => item.ParentEventId == "event-reaction-parent" && item.CausalChainId == "chain-reaction-parent"), "Une réaction doit conserver la filiation de l'événement perçu.");
    }

    private static void TestReactionStatePersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.City.Residents["res-alice"].CurrentLocationId = "parking-centre";
            WorldEvent eventToObserve = new(1, 1, 1, "traffic_accident", "res-deviant-driver", "vehicle-driver", "Accident persistant.", true)
            {
                EventId = "event-reaction-persistent",
                LocationId = "parking-centre"
            };
            runtime.Reactions.Observe(runtime.City, runtime.Knowledge, eventToObserve, runtime.Clock.TotalMinutes);
            runtime.Save(path);

            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Assert(restored.Reactions.Decisions.Count == runtime.Reactions.Decisions.Count, "Les décisions de réaction doivent être restaurées.");
            Assert(restored.Reactions.Events.Count == runtime.Reactions.Events.Count, "Les événements de réaction doivent être restaurés.");
            Assert(restored.Reactions.ObservedEventKeys.Contains("event-reaction-persistent"), "La déduplication des réactions doit être restaurée.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestCausalConsequenceChangesResidentState()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        int stressBefore = alice.Stress;
        WorldEvent consequence = new(1, 1, 1, "economic_stress", "res-alice", "res-alice", "Stress économique.", false)
        {
            EventId = "event-state-stress"
        };

        runtime.Consequences.Apply(runtime.City, runtime.Safety, consequence, runtime.Clock.TotalMinutes);
        Assert(alice.Stress > stressBefore, "Une conséquence économique doit modifier le stress du résident.");
        Assert(runtime.Consequences.Events.Any(item => item.Type == "state_economic_stress_applied"), "La modification d'état doit être historisée.");
    }

    private static void TestVigilanceConsequenceIsIdempotent()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        WorldEvent consequence = new(1, 1, 1, "victim_alerted", "causality-system", "res-alice", "Victime alertée.", false)
        {
            EventId = "event-state-vigilance"
        };

        runtime.Consequences.Apply(runtime.City, runtime.Safety, consequence, runtime.Clock.TotalMinutes);
        int suspicionAfterFirst = alice.Suspicion;
        runtime.Consequences.Apply(runtime.City, runtime.Safety, consequence, runtime.Clock.TotalMinutes);
        Assert(alice.Suspicion == suspicionAfterFirst, "Une même conséquence ne doit pas être appliquée deux fois.");
        Assert(runtime.Consequences.Events.Count(item => item.Type == "state_vigilance_increased") == 1, "La conséquence de vigilance doit être unique.");
    }

    private static void TestEmergencyConsequenceCreatesIncident()
    {
        var runtime = new CitySimulationRuntime();
        WorldEvent consequence = new(1, 1, 1, "emergency_dispatch_requested", "causality-system", "res-bruno", "Secours demandés.", true)
        {
            EventId = "event-state-dispatch",
            LocationId = "road-centre"
        };

        runtime.Consequences.Apply(runtime.City, runtime.Safety, consequence, runtime.Clock.TotalMinutes);
        Assert(runtime.Safety.Incidents.Count == 1 && runtime.Safety.Incidents[0].State == IncidentState.Reported, "Un dispatch causal doit créer une intervention signalée.");
        Assert(runtime.Consequences.Events.Any(item => item.Type == "state_emergency_dispatch_created"), "La création du dispatch doit être historisée.");
    }

    private static void TestConsequenceStatePersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            WorldEvent consequence = new(1, 1, 1, "economic_stress", "res-alice", "res-alice", "Stress persistant.", false)
            {
                EventId = "event-state-persistent"
            };
            runtime.Consequences.Apply(runtime.City, runtime.Safety, consequence, runtime.Clock.TotalMinutes);
            runtime.Save(path);

            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Assert(restored.Consequences.Events.Count == runtime.Consequences.Events.Count, "Les effets de conséquence doivent être restaurés.");
            Assert(restored.Consequences.AppliedEventKeys.Contains("event-state-persistent"), "La déduplication des effets doit être restaurée.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestReactionBrainChoosesAccessibleReaction()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Residents["res-alice"].CurrentLocationId = "parking-centre";
        WorldEvent eventToObserve = new(1, 1, 1, "pickpocket_attempt", "res-pickpocket-east", "res-alice", "Vol observable.", false)
        {
            EventId = "event-reaction-brain",
            LocationId = "parking-centre"
        };

        NpcReactionDecision decision = runtime.Reactions.Observe(runtime.City, runtime.Knowledge, eventToObserve, runtime.Clock.TotalMinutes)
            .Single(item => item.ObserverId == "res-alice");
        Assert(decision.Candidates.Any(candidate => candidate.Kind == decision.SelectedReaction), "Le cerveau doit choisir une réaction parmi les actions accessibles.");
        Assert(runtime.Reactions.Brain.Evaluations > 0, "Le cerveau de réaction doit être évalué.");
    }

    private static void TestReactionBrainLearningPersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.City.Residents["res-alice"].CurrentLocationId = "parking-centre";
            WorldEvent eventToObserve = new(1, 1, 1, "pickpocket_attempt", "res-pickpocket-east", "res-alice", "Vol d'apprentissage.", false)
            {
                EventId = "event-reaction-learning",
                LocationId = "parking-centre"
            };
            NpcReactionDecision decision = runtime.Reactions.Observe(runtime.City, runtime.Knowledge, eventToObserve, runtime.Clock.TotalMinutes)
                .Single(item => item.ObserverId == "res-alice");
            runtime.Reactions.Learn(runtime.City, decision, 1f);
            runtime.Save(path);

            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Assert(restored.Reactions.Brain.LearningUpdates == 1, "L'apprentissage du cerveau de réaction doit être restauré.");
            Assert(restored.Reactions.Training.ArchivedCount == 1, "L'archive compacte de l'apprentissage doit être restaurée.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestInjectedEventTraversesWorldChain()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Residents["res-alice"].CurrentLocationId = "parking-centre";
        runtime.City.Residents["res-elise"].CurrentLocationId = "parking-centre";
        runtime.InjectWorldEvent("pickpocket_attempt", "res-pickpocket-east", "res-alice", "parking-centre", false, "Tentative de vol injectée pour test.");
        Assert(runtime.Events.Events.Any(item => item.Event.Type == "pickpocket_attempt"), "L'événement injecté doit entrer dans le journal mondial.");
        Assert(runtime.Reactions.Events.Any(item => item.Type.StartsWith("npc_reaction_", StringComparison.Ordinal)), "L'événement injecté doit produire au moins une réaction.");
    }

    private static void TestFleeReactionAdaptsPlan()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        int adjustmentsBefore = alice.Adaptation.PlanAdjustments;
        WorldEvent reaction = new(1, 1, 1, "npc_reaction_flee", "res-alice", "res-pickpocket-east", "Alice se retire.", false)
        {
            EventId = "event-reaction-flee",
            LocationId = "parking-centre"
        };

        runtime.Consequences.Apply(runtime.City, runtime.Safety, reaction, runtime.Clock.TotalMinutes);
        Assert(alice.Adaptation.PlanAdjustments == adjustmentsBefore + 1, "Une fuite doit enregistrer une adaptation de plan.");
        Assert(alice.AvoidedLocationsUntil.ContainsKey("parking-centre"), "Une fuite doit enregistrer temporairement le lieu à éviter.");
        Assert(runtime.Consequences.Events.Any(item => item.Type == "state_route_avoidance_applied"), "L'adaptation de trajet doit être historisée.");
    }

    private static void TestReactionReportCreatesIncident()
    {
        var runtime = new CitySimulationRuntime();
        WorldEvent reaction = new(1, 1, 1, "npc_reaction_notifyauthorities", "res-elise", null, "Élise signale une menace.", true)
        {
            EventId = "event-reaction-report",
            LocationId = "parking-centre"
        };

        runtime.Consequences.Apply(runtime.City, runtime.Safety, reaction, runtime.Clock.TotalMinutes);
        Assert(runtime.Safety.Incidents.Count == 1, "Un signalement d'autorité doit créer une intervention.");
    }

    private static void TestAvoidedLocationPersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.City.Residents["res-alice"].AvoidedLocationsUntil["central-park"] = runtime.Clock.TotalMinutes + 120;
            runtime.Save(path);
            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Assert(restored.City.Residents["res-alice"].AvoidedLocationsUntil.ContainsKey("central-park"), "Le lieu évité doit être restauré.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void TestAvoidedLocationReplansRoutine()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        alice.Schedule.Add(new ScheduleEntry(WeekdayMask.EveryDay, 3 * 60, 4 * 60, ActivityKind.Recreation, "central-park"));
        alice.AvoidedLocationsUntil["central-park"] = runtime.Clock.TotalMinutes + 120;
        runtime.Clock.RestoreTotalMinutes(2 * 60 + 59);
        runtime.Tick();
        Assert(runtime.Routines.Events.Any(item => item.Type == "routine_location_avoided" && item.SourceNpcId == alice.Id), "La routine doit abandonner temporairement le lieu évité.");
        Assert(alice.CurrentLocationId == alice.HomeBuildingId, "La replanification doit maintenir le PNJ dans une destination sûre.");
    }

    private static void TestWorldSemanticDrivesReaction()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.AddEventSemantics("custom_public_threat", new NpcEventSemantics(new[] { "threat", "public_safety" }, 0.9f, 0.5f, 0f, 0.9f, 1f));
        IReadOnlyList<NpcReactionDecision> decisions = runtime.Reactions.Observe(
            runtime.City,
            runtime.Knowledge,
            new WorldEvent(1, 1, 1, "custom_public_threat", "external-source", null, "Menace définie par les données du monde.", true)
            {
                EventId = "event-custom-semantic"
            },
            runtime.Clock.TotalMinutes);
        Assert(decisions.Count > 0, "Une règle sémantique ajoutée aux données du monde doit être interprétable sans nouveau code de scénario.");
    }

    private static void TestReactionValidatorBlocksMissingCapability()
    {
        var runtime = new CitySimulationRuntime();
        Resident alice = runtime.City.Residents["res-alice"];
        alice.PhoneEnabled = false;
        alice.CurrentLocationId = "parking-centre";
        IReadOnlyList<NpcReactionDecision> decisions = runtime.Reactions.Observe(
            runtime.City,
            runtime.Knowledge,
            new WorldEvent(1, 1, 1, "pickpocket_attempt", "res-pickpocket-east", alice.Id, "Vol sans téléphone.", false)
            {
                EventId = "event-reaction-no-phone",
                LocationId = "parking-centre"
            },
            runtime.Clock.TotalMinutes);
        NpcReactionDecision? victim = decisions.SingleOrDefault(item => item.ObserverId == alice.Id);
        Assert(victim is not null && victim.Candidates.All(candidate => candidate.Kind != NpcReactionKind.SeekHelp), "Le validateur doit retirer une demande d'aide impossible sans téléphone.");
    }

    private static void TestInstitutionalUnitsAreSeeded()
    {
        var runtime = new CitySimulationRuntime();
        Assert(runtime.City.Buildings["city-hall"].Kind == BuildingKind.CityHall, "La mairie doit être une infrastructure du monde.");
        Assert(runtime.City.Buildings["police-station"].Kind == BuildingKind.PoliceStation, "Le commissariat doit être une infrastructure du monde.");
        Assert(runtime.City.Buildings["fire-station"].Kind == BuildingKind.FireStation, "La caserne doit être une infrastructure du monde.");
        Assert(runtime.City.Buildings["hospital"].Kind == BuildingKind.Hospital, "L'hôpital doit être une infrastructure du monde.");
        Assert(runtime.Institutions.Units.Any(unit => unit.Service == InstitutionServiceKind.Police && unit.VehicleId == "police-elise"), "Une unité de police doit être reliée à son véhicule.");
        Assert(runtime.Institutions.Units.Any(unit => unit.Service == InstitutionServiceKind.Fire && unit.VehicleId == "fire-engine-franck"), "Une unité de pompiers doit être reliée à son camion.");
        Assert(runtime.Institutions.Units.Any(unit => unit.Service == InstitutionServiceKind.Medical && unit.VehicleId == "ambulance-laure"), "Une unité médicale doit être reliée à son ambulance.");
        Assert(runtime.Institutions.Units.Any(unit => unit.Service == InstitutionServiceKind.Municipal && unit.VehicleId is null), "La mairie doit pouvoir traiter une demande administrative sans véhicule d'urgence.");
        Assert(runtime.City.Validate().Count == 0, string.Join("; ", runtime.City.Validate()));
    }

    private static void TestCriticalAccidentDispatchesAllServices()
    {
        var runtime = new CitySimulationRuntime();
        runtime.InjectWorldEvent("traffic_accident", "res-deviant-driver", "vehicle-driver", "bank-centre", true, "Accident critique avec blessé grave et véhicule bloqué.");
        InstitutionRequest[] requests = runtime.Institutions.Requests.ToArray();
        Assert(requests.Length == 3, "Un accident critique doit produire trois demandes coordonnées.");
        Assert(requests.Select(request => request.Service).ToHashSet().SetEquals(new[] { InstitutionServiceKind.Police, InstitutionServiceKind.Fire, InstitutionServiceKind.Medical }), "Les trois filières d'urgence doivent être mobilisées.");
        Assert(requests.All(request => request.Severity == InstitutionSeverity.Critical), "La gravité critique doit être propagée à chaque service.");
        runtime.Tick();
        Assert(requests.All(request => request.State == InstitutionRequestState.Dispatched || request.State == InstitutionRequestState.OnScene), "Chaque service doit commencer son intervention dès qu'une unité est disponible.");
    }

    private static void TestInstitutionalSeverityPrioritizesQueue()
    {
        var runtime = new CitySimulationRuntime();
        InstitutionRequest routine = runtime.Institutions.DispatchManual(runtime.City, InstitutionServiceKind.Police, InstitutionSeverity.Routine, "school", null, "Présence administrative.", runtime.Clock.TotalMinutes)!;
        InstitutionRequest secondRoutine = runtime.Institutions.DispatchManual(runtime.City, InstitutionServiceKind.Police, InstitutionSeverity.Routine, "market-south", null, "Présence administrative.", runtime.Clock.TotalMinutes)!;
        InstitutionRequest critical = runtime.Institutions.DispatchManual(runtime.City, InstitutionServiceKind.Police, InstitutionSeverity.Critical, "bank-centre", null, "Menace critique.", runtime.Clock.TotalMinutes)!;
        runtime.Tick();
        Assert(critical.State == InstitutionRequestState.Dispatched || critical.State == InstitutionRequestState.OnScene, "La demande critique doit passer avant la demande de routine.");
        Assert(routine.State != InstitutionRequestState.Queued || secondRoutine.State == InstitutionRequestState.Queued, "La priorité doit laisser au moins une demande de routine en attente quand les unités sont occupées.");
    }

    private static void TestInstitutionalRouteIsTracked()
    {
        var runtime = new CitySimulationRuntime();
        int now = runtime.Clock.TotalMinutes;
        InstitutionRequest request = runtime.Institutions.DispatchManual(runtime.City, InstitutionServiceKind.Fire, InstitutionSeverity.Urgent, "bank-centre", null, "Fumée observée.", now)!;
        runtime.Tick();
        Assert(request.AssignedUnitId == "unit-fire-centre", "Le dispatch doit choisir l'unité de pompiers.");
        Assert(request.RouteSignature is not null && request.RouteSignature.Contains("fire-station", StringComparison.Ordinal) && request.RouteSignature.Contains("bank-centre", StringComparison.Ordinal), "L'itinéraire institutionnel doit être enregistré.");
        Assert(request.ExpectedArrivalMinute > now, "Une intervention éloignée doit avoir une arrivée estimée dans le futur.");
    }

    private static void TestInstitutionalUnavailableUnitQueuesRequest()
    {
        var runtime = new CitySimulationRuntime();
        runtime.City.Vehicles["police-elise"].Available = false;
        InstitutionRequest request = runtime.Institutions.DispatchManual(runtime.City, InstitutionServiceKind.Police, InstitutionSeverity.Urgent, "bank-centre", null, "Unité indisponible.", runtime.Clock.TotalMinutes)!;
        runtime.Tick();
        Assert(request.State == InstitutionRequestState.Queued && request.AssignedUnitId is null, "Une unité indisponible ne doit pas recevoir la demande.");
        runtime.City.Vehicles["police-elise"].Available = true;
        runtime.Tick();
        Assert(request.State == InstitutionRequestState.Dispatched || request.State == InstitutionRequestState.OnScene, "La demande doit être reprise quand le véhicule redevient disponible.");
    }

    private static void TestInstitutionalRequestLifecycle()
    {
        var runtime = new CitySimulationRuntime();
        InstitutionRequest request = runtime.Institutions.DispatchManual(runtime.City, InstitutionServiceKind.Municipal, InstitutionSeverity.Routine, "school", null, "Panne d'éclairage public.", runtime.Clock.TotalMinutes)!;
        runtime.Tick();
        Assert(request.State == InstitutionRequestState.OnScene, "L'unité municipale doit pouvoir traiter directement une demande locale.");
        runtime.Advance(request.TreatmentMinutes);
        Assert(request.State == InstitutionRequestState.Resolved && request.ResolvedAtMinute is not null, "La demande doit être clôturée après son temps de traitement.");
        Assert(runtime.Institutions.Units.Single(unit => unit.Id == "unit-municipal-centre").State == InstitutionUnitState.Available, "L'unité municipale doit redevenir disponible.");
    }

    private static void TestInstitutionalPatrolsProduceEvents()
    {
        CityWorld city = SeedCity.Create();
        var response = InstitutionalResponseSystem.CreateFromCity(city);
        var traffic = new TrafficSimulation(city.Roads);
        var clock = new WorldClock();
        clock.RestoreTotalMinutes(8 * 60);
        response.Tick(city, city.Roads, traffic, clock);
        InstitutionUnit police = response.Units.Single(unit => unit.Id == "unit-police-centre");
        Assert(response.Events.Any(worldEvent => worldEvent.Type == "institution_patrol_started"), "Une unité de police disponible doit commencer une patrouille.");
        Assert(traffic.Trips.ContainsKey(police.VehicleId!), "La patrouille doit utiliser le système de trajets partagé.");
        traffic.Advance(traffic.Trips[police.VehicleId!].Route.EstimatedMinutes);
        clock.Advance(traffic.Trips[police.VehicleId!].Route.EstimatedMinutes);
        response.Tick(city, city.Roads, traffic, clock);
        Assert(response.Events.Any(worldEvent => worldEvent.Type == "institution_patrol_completed"), "La fin de patrouille doit être enregistrée.");
    }

    private static void TestMunicipalRequestLifecycle()
    {
        var runtime = new CitySimulationRuntime();
        InstitutionRequest request = runtime.Institutions.DispatchManual(runtime.City, InstitutionServiceKind.Municipal, InstitutionSeverity.Elevated, "central-park", null, "Un équipement municipal doit être vérifié.", runtime.Clock.TotalMinutes)!;
        runtime.Tick();
        Assert(request.AssignedUnitId == "unit-municipal-centre", "Une demande municipale doit être affectée à la mairie.");
        Assert(runtime.Institutions.Events.Any(worldEvent => worldEvent.Type == "institution_unit_arrived" && worldEvent.SourceNpcId == "unit-municipal-centre"), "L'arrivée de l'agent municipal doit être journalisée.");
    }

    private static void TestInstitutionalEventIsIdempotent()
    {
        var runtime = new CitySimulationRuntime();
        WorldEvent accident = new(1, 1, 1, "traffic_accident", "res-deviant-driver", "vehicle-driver", "Accident critique.", true)
        {
            EventId = "institution-idempotent",
            LocationId = "bank-centre"
        };
        int first = runtime.Institutions.ObserveWorldEvent(runtime.City, accident, runtime.Clock.TotalMinutes).Count;
        int second = runtime.Institutions.ObserveWorldEvent(runtime.City, accident, runtime.Clock.TotalMinutes).Count;
        Assert(first == 3 && second == 0, "Le même fait ne doit pas remobiliser les services.");
    }

    private static void TestInstitutionalStatePersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime();
            runtime.InjectWorldEvent("medical_emergency", "res-alice", null, "bank-centre", true, "Urgence médicale.");
            runtime.Tick();
            runtime.Save(path);
            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Assert(restored.Institutions.Requests.Count == runtime.Institutions.Requests.Count, "Les demandes institutionnelles doivent être restaurées.");
            Assert(restored.Institutions.Events.Count == runtime.Institutions.Events.Count, "Le journal institutionnel doit être restauré.");
            Assert(restored.Institutions.ObservedEventKeys.Count == runtime.Institutions.ObservedEventKeys.Count, "La déduplication des signalements doit être restaurée.");
            Assert(restored.Institutions.Units.Select(unit => unit.State).SequenceEqual(runtime.Institutions.Units.Select(unit => unit.State)), "L'état des unités doit être restauré.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static void ConfigureDrugTest(CitySimulationRuntime runtime)
    {
        CrimePoint point = runtime.City.CrimePoints["crimepoint-east-nightclub"];
        runtime.City.Residents["res-dealer-east"].CurrentLocationId = point.BuildingId;
        runtime.City.Residents["res-quentin"].CurrentLocationId = point.BuildingId;
        runtime.City.Residents["res-quentin"].Economy.DrugDemandUnits = 1;
        runtime.City.Residents["res-quentin"].PersonalCash = point.UnitPrice;
    }

    private static void TestDeviantDriverCanCauseAccident()
    {
        var runtime = new CitySimulationRuntime(12, true);
        Resident driver = runtime.City.Residents["res-dealer-east"];
        driver.Deviance.SpeedingProbability = 1f;
        driver.Deviance.SignalViolationProbability = 1f;
        driver.Deviance.AccidentProbability = 1f;
        TrafficSign sign = runtime.Roads.TrafficSigns.Values.First(item => item.ControlKind is TrafficControlKind.Stop or TrafficControlKind.Yield);
        RoadSegment segment = runtime.Roads.Segments[sign.RoadSegmentId];
        var trip = new VehicleTrip(driver.VehicleId!, new RoutePlan(new[] { segment.From, segment.To }, new[] { segment.Id }, segment.CurrentTravelMinutes), runtime.Clock.TotalMinutes);
        runtime.Traffic.Restore(new[] { trip });
        runtime.Deviance.Tick(runtime.City, runtime.Clock, runtime.Roads, runtime.Traffic);
        Assert(runtime.Deviance.Events.Any(worldEvent => worldEvent.Type == "traffic_speeding"), "Un conducteur déviant doit pouvoir dépasser la vitesse.");
        Assert(runtime.Deviance.Events.Any(worldEvent => worldEvent.Type == "traffic_signal_violation"), "Un conducteur déviant doit pouvoir ignorer un stop ou un cédez-le-passage.");
        Assert(runtime.Deviance.Events.Any(worldEvent => worldEvent.Type == "traffic_accident"), "Une infraction avec un risque d'accident maximal doit produire un accident.");
        Assert(runtime.City.Vehicles[driver.VehicleId!].Damaged, "L'accident doit modifier l'état du véhicule.");
    }

    private static void TestNearbyCrimePointsCanConflict()
    {
        var runtime = new CitySimulationRuntime(12, true);
        foreach (CriminalGroup group in runtime.City.CriminalGroups.Values) group.Aggression = 1f;
        runtime.Clock.RestoreTotalMinutes(6 * 60);
        runtime.Deviance.Tick(runtime.City, runtime.Clock, runtime.Roads, runtime.Traffic);
        Assert(runtime.Deviance.Events.Any(worldEvent => worldEvent.Type == "territory_attack"), "Des points concurrents proches doivent pouvoir générer un conflit territorial.");
    }

    private static void TestDevianceStatePersists()
    {
        string path = TemporarySavePath();
        try
        {
            var runtime = new CitySimulationRuntime(12, true);
            Resident dealer = runtime.City.Residents["res-dealer-east"];
            dealer.Deviance.CrimeActivityProbability = 0.91f;
            runtime.City.CrimePoints["crimepoint-east-nightclub"].Heat = 0.44f;
            runtime.Save(path);
            var restored = new CitySimulationRuntime();
            restored.Load(path);
            Assert(restored.City.Residents[dealer.Id].Archetype == NpcArchetype.Dealer, "L'archétype déviant doit être restauré.");
            Assert(Math.Abs(restored.City.Residents[dealer.Id].Deviance.CrimeActivityProbability - 0.91f) < 0.001f, "Le profil de déviance doit être restauré.");
            Assert(Math.Abs(restored.City.CrimePoints["crimepoint-east-nightclub"].Heat - 0.44f) < 0.001f, "La chaleur d'un point criminel doit être restaurée.");
        }
        finally
        {
            DeleteTemporarySave(path);
        }
    }

    private static CitySimulationRuntime PrepareInformationRuntime()
    {
        var runtime = new CitySimulationRuntime();
        runtime.EndEmployment("res-alice", out _);
        runtime.City.Residents["res-claire"].WorkplaceBuildingId = "bank-centre";
        return runtime;
    }

    private static CitySimulationRuntime PrepareInformationScenario(decimal price, out InformationOffer offer)
    {
        var runtime = PrepareInformationRuntime();
        bool created = runtime.InformationMarket.CreateFormerEmployeeOffer(runtime.City, runtime.Clock, "res-alice", "res-claire", "habitudes", "Information de test", price, out InformationOffer? createdOffer, out string error);
        if (!created || createdOffer is null) throw new InvalidOperationException(error);
        offer = createdOffer;
        return runtime;
    }

    private static void MakeAliceAbsent(CitySimulationRuntime runtime)
    {
        runtime.TrySet("resident", "res-alice", "location", "unknown", out _);
        runtime.TrySet("resident", "res-alice", "incapacitated", "true", out _);
        runtime.TrySet("resident", "res-alice", "handcuffed", "true", out _);
    }

    private static string TemporarySavePath()
        => Path.Combine(Path.GetTempPath(), $"crimetime-{Guid.NewGuid():N}.json");

    private static void DeleteTemporarySave(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }

    private static SharedDecisionContext CreateContext()
    {
        var clock = new WorldClock();
        var section = new NpcSection("test", "office", "Matin", "employés", new[] { "travailler" });
        return SharedDecisionContext.Build(clock, section, new[] { "absence" }, new[] { NpcActionKind.Wait, NpcActionKind.ReportAbsence });
    }

    private static DecisionResult CreateDecision(SharedDecisionContext context)
        => new(new ProposedAction(NpcActionKind.Wait), new Dictionary<NpcActionKind, double> { [NpcActionKind.Wait] = 1d }, 1d, "test", 0, 100, context.Signature);

    private static NpcProfile TestProfile(string id)
        => new(id, id, "test", "neutre", 0, 0, 1, id.Length * 100 + id[0], 0);

    private static bool IsOpen(CityBuilding building, int minute)
        => building.OpenToPublic && minute >= building.OpeningMinute && minute < building.ClosingMinute;

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
