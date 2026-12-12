# CrimeTime

CrimeTime est un prototype de jeu d'opérations criminelles construit autour
d'une simulation persistante de petite ville. Le projet sépare le prototype
Godot de son backbone de simulation C# afin de pouvoir tester le monde, ses
habitants et ses conséquences sans dépendre d'une scène visuelle.

Dépôt officiel : [github.com/ANLEXISS/CrimeTime](https://github.com/ANLEXISS/CrimeTime)

## État actuel

Le backbone couvre actuellement :

- une ville structurée avec bâtiments, habitants, foyers, organisations,
  véhicules, objets et relations sociales ;
- une horloge persistante, des calendriers hebdomadaires, des routines, des
  déplacements, des achats et des flux économiques individuels ;
- les perceptions, croyances, mémoire, cognition MLP, variations individuelles
  et décisions partagées entre PNJ ;
- la circulation, les itinéraires, les véhicules, les accidents, les
  infractions et le suivi des derniers signalements ;
- les institutions, la police, les secours, les demandes d'intervention, les
  dispatchs, les arrivées et les résolutions ;
- un journal causal reliant une action initiale à toutes ses conséquences
  terminales ;
- une mémoire temporelle segmentée : semaine courante et deux semaines
  précédentes chargées, segments plus anciens archivés par liens ;
- un simulateur console permettant d'injecter un fait, d'avancer l'horloge et
  d'observer les réactions au fil des ticks.

Le projet est au stade de prototype de simulation : la chaîne causale et les
règles du monde sont testées, mais le comportement visuel Godot et le MLP
entraîné à grande échelle restent à approfondir.

## Architecture

```text
CrimeTime/
├── project.godot                 # Projet Godot 4 .NET
├── scenes/                       # Scènes du prototype visuel
├── scripts/                      # Contrôleurs et objets Godot
└── simulation/
    ├── CityModel.cs              # Monde, bâtiments, habitants et ressources
    ├── SeedCity.cs               # Petite ville de départ
    ├── WorldClock.cs             # Temps simulé
    ├── NpcCognition.cs           # Lecture du monde et décision des PNJ
    ├── NpcReactionSystem.cs      # Réactions génériques aux faits observés
    ├── WorldEventStore.cs        # Faits et événements enregistrés
    ├── WorldConsequenceSystem.cs # Propagation par règles du monde
    ├── WorldCausalLedger.cs      # Chaînes causales et événements terminaux
    ├── WorldMemorySegments.cs    # Mémoire chaude et archive temporelle
    ├── InstitutionalServices.cs  # Police, secours et institutions
    ├── SimulationPersistence.cs  # Sauvegarde et restauration
    └── console/                  # Observateur et manipulateur console
```

La règle centrale est la suivante : une action publie un fait. Les systèmes
lisent ce fait selon leur rôle, leurs informations disponibles, leurs
objectifs, leurs relations et le temps écoulé. Ils produisent alors de
nouveaux événements. Les conséquences ne sont donc pas directement affectées
à un PNJ par un script de scénario.

```text
action → fait enregistré → perceptions → interprétations → intentions
       → événements du monde → conséquences institutionnelles/sociales
       → résolution ou nouvelle chaîne causale
```

## Pré-requis

- .NET SDK 10 pour la simulation et la console ;
- .NET 8 compatible avec le projet Godot ;
- Godot 4 .NET pour lancer le prototype visuel.

Les dossiers `.godot/`, `bin/`, `obj/` et `logs/` sont générés localement et
ne font pas partie du dépôt.

## Compiler et tester la simulation

Depuis la racine du dépôt :

```bash
dotnet build simulation/CrimeTime.Simulation.csproj -f net10.0
dotnet run --project simulation/CrimeTime.Simulation.csproj -f net10.0
```

Le second programme exécute la suite de tests puis lance une démonstration
temporelle de cognition PNJ. L'état de référence actuel est de **242 tests
réussis sur 242**.

Compiler la console :

```bash
dotnet build simulation/console/CrimeTime.Console.csproj
```

## Simuler un monde autonome

Lancer une simulation d'une journée, avec un rapport toutes les 12 heures et
la graine `1337` :

```bash
dotnet run --project simulation/console/CrimeTime.Console.csproj -- run-world 1440 720 1337
```

Produire un journal JSONL complet :

```bash
dotnet run --project simulation/console/CrimeTime.Console.csproj -- run-world-log 10080 logs/world-7days.jsonl 720 1337
```

Les journaux sont volontairement ignorés par Git afin de conserver le dépôt
léger. Ils peuvent être générés localement pour analyser l'évolution d'une
ville.

## Console interactive

Lancer la console sans scénario automatique :

```bash
dotnet run --project simulation/console/CrimeTime.Console.csproj
```

Commandes principales :

```text
help
status
tick 1
tick 35
demo-absence res-alice
inject traffic_accident res-alice res-bruno public-road public accident-critique
chain event-1
log
cognition
exit
```

Exemple : `demo-absence res-alice` rend Alice introuvable, incapable et
menottée. Les ticks suivants permettent d'observer les contacts, l'alerte de
la direction, la demande de vérification policière, le dispatch institutionnel
et la résolution. La commande `chain` affiche le lien complet entre le fait
initial et ses conséquences terminales.

## Prototype Godot

Après installation de Godot 4 .NET, ouvrir le fichier `project.godot` dans
l'éditeur puis lancer la scène principale. Le prototype contient notamment une
ruelle, un bureau à deux entrées, deux personnages sélectionnables, un garde,
une caméra désactivable, une clé USB et une zone d'extraction.

La simulation console reste la référence pour les tests du monde. La
validation de compilation C# ne remplace pas encore une validation visuelle
complète dans l'éditeur Godot.

## Principes de développement

- Le monde est la source de vérité ; les réactions sont dérivées de règles
  générales et d'informations disponibles.
- Les faits, les perceptions, les croyances et les décisions restent séparés.
- Les événements importants portent leur identifiant causal et leur parent.
- Les systèmes doivent produire des événements plutôt que modifier directement
  l'état final d'un autre système.
- Les tests doivent couvrir les chaînes complètes, les conflits, les
  institutions, la mémoire et les longues simulations.

## Licence

Le projet est distribué sous une licence propriétaire restrictive. Aucune
utilisation, copie, modification ou redistribution n'est autorisée sans
accord écrit préalable. Voir [LICENSE](LICENSE).
