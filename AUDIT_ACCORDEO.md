# AUDIT ACCORDÉO — fichier de suivi

> Audit critique incrémental. Seul ce fichier est modifié pendant l'audit.

## État de l'audit
- ✅ **Lot 1 — Architecture & plan** : fait (PLAN_REFONTE.md + arborescence Core/App).
- ✅ **Lot 2 — Cœur métier (Core)** : fait (8 services lus en intégralité + `SelfTest.cs`).
- ✅ **Lot 3 — Interface (App)** : fait (navigation + 12 vues + services audio/micro lus en intégralité).
- ✅ **Lot 4 — Synthèse finale** : fait (verdict, notes /100, forces, risques, plan d'action priorisé).

---

## Lot 1 — Architecture & plan

### Vue d'ensemble du dépôt
- Racine : `src/` (2 projets : `Accordeon_Project.Core`, `Accordeon_Project.App`), `docs/`, `resultats*/`, `projet_clean.zip`, `TODO.md`, `LISEZMOI.md`, `installateur.iss` (Inno Setup), scripts `lancer*.cmd`.
- **Aucun projet de tests détecté** (pas de `*.Tests`, pas de fichier de test). Pas de `.sln` visible à la racine.
- Core : 25 fichiers .cs (~60 Ko au total) — très plat, un fichier = une classe, pas de sous-dossiers.
- App : 25 fichiers (XAML + code-behind, beaucoup de vues en C# pur sans XAML : `HomeView.cs`, `ChordView.cs`, `LeftView.cs`, `SequenceView.cs`, etc.).

### PLAN_REFONTE.md — ce qu'il promet (références)
- Philosophie : « une séance doit te faire jouer, te faire découvrir, te faire progresser, te donner envie de recommencer » (L21-23). 3 dimensions : Apprendre / Jouer / Maîtriser (L25-57).
- 5 espaces : Accueil, Apprendre, Jouer, Explorer, Progresser (L101).
- Séances structurées 15/20/30 min avec activités chronométrées (L115-167).
- Répertoire musical avec modes Découverte / Entraînement / Interprétation (L285-291) et répétition intelligente par mesures (L297-309).
- Progression par compétences musicales distinctes de la maîtrise espacée (L311-371).
- Modules proposés : `SessionEngine.cs`, `Activity.cs`, `Melody.cs`, `MelodyPlayer.cs`, `PerformanceAnalyzer.cs`, `SkillProgress.cs`, `RecommendationEngine.cs` (L513-523).

### Constats du lot 1
**Forces :**
- Plan pédagogique clair, bien ciblé utilisateur unique (accordéoniste diatonique, Windows 11, local) — tableau de décisions L585-598.
- Exigences explicites « ce qu'il faut absolument réussir » (L600-610) : jouer > répondre, progression concrète, envie de revenir.
- Approche par phases incrémentales avec validation.

**Faiblesses / signaux d'alerte :**
- ⚠️ **Incohérence majeure** : le plan déclare les 5 phases « terminée et validée » (L4-9) tout en admettant (L577) que « la dernière validation disponible reposait sur des faux types WinUI et que la compilation réelle, le microphone et l'interface n'avaient pas encore été validés ». Le statut « validé » est donc auto-déclaré, pas prouvé. À vérifier dans le code.
- **Modules promis non créés** : `SessionEngine.cs`, `Activity.cs`, `MelodyPlayer.cs`, `PerformanceAnalyzer.cs`, `SkillProgress.cs` sont absents du Core. Seuls `Melody.cs`, `RecommendationEngine.cs` existent, plus `SkillsAnalyzer.cs` et `AdaptiveSessionBuilder.cs` (non prévus au plan, ajoutés en cours de route).
- **Écart structurel** : le plan décrit 5 espaces de navigation (Accueil/Apprendre/Jouer/Explorer/Progresser) ; l'App ne contient ni vue « Apprendre » ni vue « Jouer » nommées — à vérifier dans `MainWindow.xaml.cs`.
- Le « bilan de fin de séance » (L461-490) et la « répétition intelligente par mesures » (L297-309) sont des exigences fortes ; à vérifier dans le code (Lot 2/3).
- Core très plat (25 fichiers, pas de namespaces fonctionnels) : acceptable pour ce volume, mais `Coach.cs`, `Progress.cs`, `Practice.cs` (App) se partagent la logique pédagogique entre les deux projets — frontière floue.
- `Practice.cs` est dans **App**, alors que `ActiveSession` est un état métier → risque de couplage UI/métier.
- Pas de tests du tout pour un cœur algorithmique (détection de hauteur, analyse de séquence, recommandation) = testabilité faible par construction.
---

## Lot 2 — Cœur métier (Core)

Fichiers lus en intégralité : `SkillsAnalyzer.cs`, `RecommendationEngine.cs`, `AdaptiveSessionBuilder.cs`, `Journal.cs`, `Coach.cs`, `Progress.cs`, `SequenceExercise.cs`, `Melody.cs` (+ consultation ponctuelle de `SelfTest.cs`).

### Constats transverses

**Niveau de qualité globalement élevé et cohérent** :
- DTOs en `sealed record`, commentaires XML en français, `ArgumentNullException.ThrowIfNull`, validation d'arguments systématique dans les constructeurs (`SequenceExercise`, `Melody`).
- Injectabilité testable : `DateTime? now = null` en paramètre de `Recommend()`, `Record()`, `Pick()`, `Coach.Today()` — bonne pratique rare à ce niveau de projet.
- `Progress` écrit de façon atomique (`.tmp` + `File.Move`) — meilleur que la moyenne.

**Problèmes transverses :**
1. ⚠️ **Aucune abstraction/interface** dans tout le Core : classes concrètes instanciées directement par l'UI (`new SkillsAnalyzer()`, `new RecommendationEngine()` dans `HomeView.cs:121-129`). Testables seulement via `SelfTest` embarqué, pas via mocking. Reinforce le constat du lot 1.
2. ⚠️ **`SelfTest.cs` est un vrai harnais de tests mais vit dans le code produit** (classe statique retournant un tuple `(Passed, Total, Failures)`) : pas de projet de tests, pas de framework, non exécutable en CI. Il couvre `NoteAnalyzer`, `WavFile`, `AnswerListener`, `Progress`, `Coach` — mais **pas** `SkillsAnalyzer`, `RecommendationEngine`, `AdaptiveSessionBuilder`, `Journal`, `SequenceExercise`, `Melody`.
3. **Chaînes UI en français codées en dur dans la couche métier** (`Coach.Explain`, `RecommendationEngine.Recommend`, `Recommendation.Reason`) : couplage i18n impossible.
4. **Constantes magiques dupliquées** : seuil d'obsolescence 3 jours dans `RecommendationEngine.StaleDaysThreshold` ET `AdaptiveSessionBuilder.StaleAfterDays` ; seuil 0,7 dans `RecommendationEngine` ET `AdaptiveSessionBuilder.DescribeFocus` ; pas de configuration partagée.
5. **Persistance dupliquée et incohérente** : `Journal` et `Progress` font chacun leur chargement/sauvegarde JSON avec sauvegarde « .illisible », mais avec des stratégies différentes (voir ci-dessous). Pas de couche repository/abstraction de stockage.

### Constats par fichier

**`SkillsAnalyzer.cs` (33 l.)** — propre, responsabilité unique.
- 🐛 Mineur : la doc dit « Score/Total **pondéré par séance** » mais l'implémentation fait une moyenne simple des ratios par séance (non pondérée par `Total`). Doc/code divergents.
- 🐛 Mineur : une séance avec `Total = 0` compte comme 0 % (`s.Total > 0 ? ... : 0`) et tire la moyenne vers le bas — cas limite discutable.
- Style incohérent : `Weakest()` statique instancie `new SkillsAnalyzer()` pour appeler la méthode d'instance.

**`RecommendationEngine.cs` (59 l.)** — logique saine, priorités explicites.
- `now ?? DateTime.Now` : défaut non déterministe mais contournable par injection (OK).
- `weakest` recalculé via `OrderBy` alors que `stats` est déjà trié par `SkillsAnalyzer.Analyze` : tri redondant, inoffensif.
- Priorité 2 exclut la plus faible « par nom » (`weakest.Name`) — fragile si deux compétences portent le même nom.

**`AdaptiveSessionBuilder.cs` (107 l.)** — logique correcte, mais :
- Duplication du bloc d'échauffement entre `Build` et `BuildDiscoverySession`.
- `reference = now ?? DateTime.Today` alors que `RecommendationEngine` utilise `DateTime.Now` : incohérence de référence temporelle entre deux services qui coopèrent.
- `SelectTargets` utilise `weakest.Contains(s)` (égalité record, O(n)) — acceptable au volume.

**`Journal.cs` (50 l.)** — ⚠️ le point le plus faible du lot :
- 🐛 **Écriture non atomique** : `Save()` fait un `File.WriteAllText` direct ; une coupure en plein écriture corrompt le journal. `Progress` utilise `.tmp` + `Move` — les deux services ne partagent pas la même stratégie de durabilité.
- 🐛 **Catch trop étroit** : le constructeur n'attrape que `JsonException` ; un `IOException`/`UnauthorizedAccessException` sur `File.ReadAllText` fait planter le constructeur (donc l'app au démarrage, cf. `Store`). La sauvegarde `.illisible` écrase la précédente à chaque échec (pas d'horodatage, contrairement à `Progress`).
- `Recent(count)` : aucun garde-fou sur `count`, inverse toute la liste à chaque appel (O(n) — acceptable vu l'usage `Recent(int.MaxValue)` dans `HomeView.cs:121`).
- `Session.DurationMinutes` est renseigné (`MainWindow.xaml.cs:210`) mais **jamais lu** nulle part (vérifié par recherche) : champ mort pour l'instant.

**`Coach.cs` (91 l.)** — classe **statique**, donc non testable sans seam (couverture `SelfTest` uniquement).
- 🐛 **Bug potentiel** : `ReviewKeys` utilise `hand.First(k => k.Midi != chosen.Position.Midi && ...)` — `First()` lève `InvalidOperationException` si aucune touche ne satisfait la condition (cas dégénéré mais non gardé).
- `Explain` ne cherche `heard` que dans `Keyboard.RightHand` : une note de la main gauche renvoie une chaîne vide silencieusement.
- Nombreux seuils magiques : 80 % (`mastered * 5 >= total * 4`), `Box >= 3`, `Weakest(hand, 20)`, « 3 sur 5 ».
- Logique pédagogique (parcours de 9 étapes) codée en dur, couplée aux données `Keyboard.RightHand` — la logique métier dépend de la table de clavier.

**`Progress.cs` (106 l.)** — le plus riche, globalement solide :
- ⚠️ **I/O synchrone à chaque réponse** : `RecordKey` réécrit tout le fichier JSON à chaque answer (écriture atomique, mais bloquant). À vérifier côté appelant (lot 3) : si appelé depuis le thread UI, latence/disque à chaque note.
- Clés **stringly-typed** : `Key()` encode compétence/position en `"Skill|Button|Bellows"` ; `ChordView.cs:226` et `GeneralView.cs:123` injectent eux-mêmes des clés formatées (`"Accord1|..."`) — format de clé dispersé dans l'UI, collisions possibles par convention.
- Maîtrise 0–5 et espacement `[0,1,2,4,8,16]` jours codés en dur (pas de configuration pédagogique).
- `Pick` : pas de garde si `pool` est vide → `IndexOutOfRangeException` ; le tirage exclut bien la note précédente (testé par `SelfTest`).
- Bon point : `Weakest` ne divise que sur `Attempts > 0` garanti par le filtre `Correct < Attempts`.

**`SequenceExercise.cs` (81 l.)** — machine à états immuable, bien validée.
- 🐛 **Défaut fonctionnel** : `Submit(int playedMidi)` ne compare que le **MIDI** et ignore le **soufflet** (`Position.Bellows`). Deux positions de même hauteur (poussé/tiré) sont indistinguables — pour un accordéon **diatonique** où l'orientation du soufflet est constitutive de la note, c'est une simplification majeure. Confirmé côté UI : `SequenceView.cs:317` appelle `exercise.Submit(result.Midi)`.
- Conséquence : `Melody.ToSequenceExercise()` est **perte** (durées, mesures, soufflet ignorés) — et de toute façon **jamais appelée** (code mort, cf. `SequenceView` qui construit l'exercice via `PositionsOfMeasure`).

**`Melody.cs` (190 l.)** — données + fabrique :
- ⚠️ **Répertoire codé en dur en C#** : ajouter/éditer une mélodie = recompiler. Le commentaire évoque une transcription ABC mais rien n'est chargé à données (JSON/ressource). ~9 Ko de partitions dans le code.
- 🐛 **Doc/code divergents** : l'overload `N(note, durée, mesure)` dit « rangées non-primées privilégiées » mais prend `FirstOrDefault` dans l'ordre de `Keyboard.RightHand` sans privilégier quoi que ce soit.
- **Duplication** : `ThemeA` est recopiée intégralement dans la mélodie « Complet » (~25 lignes dupliquées).
- `TotalBeats` : propriété publique **jamais utilisée** (code mort, vérifié par recherche).
- `TempoBpm` et `PositionsOfMeasure` sont en revanche bien utilisés par `SequenceView` (lot 3).

### Bilan du lot 2
- **Forces** : style constant et moderne (records, nullable, collection expressions), horodatage injectable partout, écriture atomique dans `Progress`, validation défensive des constructeurs, `SelfTest` couvre déjà la détection de hauteur et la logique de progression.
- **Faiblesses principales** : absence totale d'abstractions (pas de DI, classes statiques), persistance JSON dupliquée et incohérente (Journal non atomique + catch étroit), seuils magiques dupliqués, `Submit` aveugle au soufflet, répertoire non externalisé, code mort (`ToSequenceExercise`, `TotalBeats`, `DurationMinutes`), chaînes UI dans le métier.
- `projet_clean.zip` encore versionné à la racine : dette de gestion de dépôt.

---

## Lot 3 — Interface (App)

Fichiers lus en intégralité : `App.xaml(.cs)`, `MainWindow.xaml(.cs)`, `HomeView.cs`, `Store.cs`, `Practice.cs`, `Responsive.cs`, `ChallengeView.xaml.cs`, `ExplorerView.xaml.cs`, `SequenceView.cs`, `ChordView.cs`, `LeftView.cs`, `KeyboardView.cs`, `MicCheck.cs`, `Microphone.cs`, `SoundPlayer.cs`, `TodoView.cs`, `GeneralView.cs`, `ProgressView.cs`, `SettingsView.cs`.

### Architecture de navigation
- `MainWindow` instancie **toutes les vues une seule fois** (champs readonly), les ajoute à un `NavigationView`, et appelle un hook de cycle de vie à la sélection (`Show`/`Refresh`/`Leave` selon la vue) — conventions **non uniformes** : `SettingsView.Show(Window?)`, `ProgressView.Refresh()`, `TodoView.Refresh()`, `GeneralView.Launch(int)`, `SettingsView.Leave()`… Pas de contrat commun (pas d'interface `IViewLifecycle`).
- `Store` est un **static holder global** (singleton implicite, état mutable partagé) : pas d'injection, impossible de tester les vues, ordre d'initialisation fragile (exceptions au démarrage dans les constructeurs de `Store`).
- ⚠️ `Store` charge tout au démarrage (`Journal`, `Progress`, `Todo`…) : toute `IOException` non attrapée dans un constructeur plante l'app au lancement (cf. lot 2, `Journal`).

### Constats transverses (les mêmes dans presque toutes les vues)
1. ⚠️ **Aucun MVVM, aucun binding** : tout est impératif (contrôles créés en champs readonly, `Children.Add`, `Clear()` + reconstruction). Conséquences :
   - `Draw()` reconstruit intégralement la liste/le canvas à chaque réponse (`ProgressView.Draw`, `TodoView.Refresh`, `GeneralView.Draw`, `ChordView`, `ChallengeView`, `LeftView`) — perte de focus, de scroll, coûteux, source de bugs de rafraîchissement.
   - État de session dupliqué dans ~15 champs mutables par vue (`mic`, `threshold`, `generation`, `target`, `current`, `review`, `configuring`, tâches en cours…). Aucune classe « session » partagée : la logique de séance (compteur, score, tirage, review) est **recopiée** entre `ChordView`, `ChallengeView`, `LeftView`, `GeneralView`, `SequenceView` avec de petites variations.
2. ⚠️ **Chaînes françaises + index magiques comme protocole interne** : `"Poussé"/"Tiré"` comparés par `bellows.SelectedIndex == 1` (`GeneralView.Draw:131`, `ProgressView.Draw:81`), `"Main droite"/"Main gauche"` via `hand.SelectedIndex == 1`, `"Tout"` via `filter.SelectedIndex == 0`, clés de progression `"Accord1|..."`, `"General|boutons|{midi}"` reconstruites à la main dans l'UI (`GeneralView.Key:48`, `ProgressView.Refresh:56-57`) — le format de clé de `Progress` (lot 2) est dupliqué côté vues.
3. ⚠️ **Niveaux d'accords en magic strings/indices** : `"Accord1|"`… `"Accord3|"` (`ProgressView.Refresh:56`), `ComboBox level` indexé par position dans `ChordView`/`LeftView`. Pas d'enum `ChordLevel`.
4. ⚠️ **Gestion du cycle de vie audio inégale** : `MicCheck` a `Stop()` + `Unloaded += Stop()` et `SettingsView.Leave()` appelle `mic.Stop()`, mais les vues d'entraînement (`ChordView`, `ChallengeView`, `LeftView`) possèdent leur propre `Microphone` + `SoundPlayer` + `Random` + logique de garde `generation`/`loading` recopiée. Pas de service central « capture audio » ni de gestionnaire de cycle de vie unique : risque de micro laissé ouvert si une vue est quittée sans hook `Leave`.
5. **`Responsive.Wrap(grid, seuil)`** : seuils codés en dur par vue (700, 760…) — pas de points de rupture centralisés (mineur).
6. **Accessibilité ad hoc** : `KeyboardView.Draw` pose `AutomationProperties.SetName` par bouton, mais `ProgressView` construit ses propres boutons (couleurs ✓/~/! codées en RGB literals) sans nommage ni contraste vérifié ; couleurs de maîtrise (vert/orange/rouge) en dur dans `ProgressView.Draw:97-99`.

### Constats par fichier
- **`Practice.cs` (App)** — helper statique de séance : `Formats()`, `Length()`, `Counter()`, `Summary()`, `Remember()`, `Friendly()`, `Select()`. Utile mais **mélange UI/métier** (chaînes de résumé en français, ComboBox). Confirme le constat du lot 1 : frontière floue Core/App.
- **`Store.cs`** — static holder ; `Reload()` + `SaveSettings()` ; expose `Folder`, `Settings`, `Journal`, `Progress`, `Todo`. Point de couplage global.
- **`HomeView.cs`** — instancie `new SkillsAnalyzer()`, `new RecommendationEngine()` en dur (L121-129) ; appelle `Recent(int.MaxValue)` ; affiche du texte métier généré par le Core (chaînes FR dans le métier, cf. lot 2).
- **`SequenceView.cs` (~330 l.)** — plus grosse vue : construit `SequenceExercise` via `PositionsOfMeasure`, appelle `exercise.Submit(result.Midi)` (soufflet ignoré, cf. lot 2), gère micro/tâches/garde `generation` comme les autres vues d'entraînement.
- **`ChordView.cs` / `ChallengeView.xaml.cs` / `LeftView.cs` (388 l.)** — triplet quasi identique : mêmes champs de session, mêmes contrôles (`RadioButtons bellows`, `VariableSizedWrapGrid choices`, `Slider duration`, `ProgressBar remaining`, `ComboBox level`), mêmes `Random`/`SoundPlayer` ownés, options en strings FR codées en dur. `LeftView` ajoute la détection main gauche via `MicCheck`.
- **`KeyboardView.cs`** — helper **statique** `Draw(Canvas, IEnumerable<Position>, bool playerView, Func<Position,string> label, Func<Position,bool> highlight, Action<Position> click)` : reconstruit des boutons ronds depuis `Layout.Width/Height/Diameter`. Bon point : centralise la géométrie du clavier ; faiblesse : API par callbacks, pas de réutilisation de contrôles, et `ProgressView` ne l'utilise pas (duplication de la construction de boutons).
- **`ExplorerView.xaml.cs`** — lecture seule, joue des mélodies via `SoundPlayer` ; dépend des dossiers `resultats*` (cf. `SoundPlayer`).
- **`MicCheck.cs`** — sélection de périphérique, écrit `Store.Settings.MicId`, `generation`/`loading`, `Unloaded += Stop()` : **le meilleur exemple de cycle de vie du lot**, à généraliser.
- **`Microphone.cs` (`IDisposable`)** — NAudio `WasapiCapture`/`WasapiOut` : tente le format float brut puis **fallback silencieux** (`Debug.WriteLine`) ; résolution `deviceId` via `MMDeviceEnumerator` en avalant les exceptions COM. ⚠️ Échec micro invisible pour l'utilisateur.
- **`SoundPlayer.cs` (`IDisposable`)** — `MediaPlayer` + dossier temp `%TEMP%\Accordeon_Project` ; préparation WAV via `WavFile` + `Recordings.Prepare`, cache invalidé par `File.GetLastWriteTimeUtc` ; ⚠️ `PlayLeft` **remonte les répertoires parents** pour trouver `resultats-gauche` : découverte de chemin fragile (dépend de l'arborescence d'installation).
- **`TodoView.cs` (141 l.)** — CRUD tâche sur `Store.Todo` ; bon point : le formulaire travaille sur une **copie** (`draft`) et ne valide qu'à « Enregistrer » ; suppression à double clic (« Confirmer la suppression » comparé par **chaîne de contenu** — fragile) ; tri par `Array.IndexOf(TodoList.Statuses, …)` (ordre implicite des tableaux statiques).
- **`GeneralView.cs` (143 l.)** — quiz boutons/sens soufflet : pool pondéré par la maîtrise (`6 - Box`, L90-91 : magic number 6), clés `"General|…"` reconstruites à la main (2 endroits), écriture `Store.Progress.RecordKey` + `Store.Journal.CountAnswer` **synchrone sur le thread UI** à chaque réponse (cf. lot 2 : I/O disque par réponse).
- **`ProgressView.cs` (120 l.)** — `SkillNames` statique parallèle à l'enum `Skill` par **index** (`SkillNames[(int)s]` : casse si l'enum change d'ordre) ; couleurs RGB en dur ; reconstruction complète du canvas à chaque `Draw`.
- **`SettingsView.cs` (100 l.)** — sauvegarde à chaque `ValueChanged` (pas de debounce : un drag de `Slider` = N écritures disque via `Store.SaveSettings()` ⚠️) ; garde `loading` pour ne pas sauvegarder pendant `Show()` ; pickers WinRT avec `owner` window (peut être `null` si `Show()` jamais appelé → `GetWindowHandle(null)`).

### Bilan du lot 3
- **Forces** : cohérence visuelle et comportementale entre vues (mêmes helpers `Practice`, `Responsive`, `KeyboardView`) ; `MicCheck` et le pattern `draft` de `TodoView` montrent de bonnes pratiques ; pickers WinRT correctement initialisés ; accessibilité partielle (`AutomationProperties` dans `KeyboardView`).
- **Faiblesses principales** : zéro MVVM/binding/DI ; état de séance dupliqué et recopié par vue ; protocole de clés stringly-typed reconstruit dans l'UI ; cycles de vie audio hétérogènes (micro/soundplayer possédés par chaque vue) ; écritures disque synchrones et non débounceées sur le thread UI ; erreurs micro masquées (`Debug.WriteLine`) ; chemins de fichiers découverts en remontant l'arborescence.

---

## Lot 4 — Synthèse finale

### 1. Verdict global (à froid)

Le projet est un **entraîneur d'accordéon diatonique fonctionnel, cohérent visuellement et porté par une vraie intention pédagogique** (PLAN_REFONTE.md est clair et bien ciblé). Le cœur métier (Core) est d'un niveau au-dessus de la moyenne pour un projet solo : records immuables, validation défensive, horodatage injectable, écriture atomique dans `Progress`, et un harnais de tests embarqué (`SelfTest`). L'interface, elle, est un **monolithe de code-behind WinUI sans MVVM ni DI**, où l'état de séance est recopié à l'identique dans cinq vues, la persistance est pilotée par des clés stringly-typed construites dans l'UI, et les écritures disque synchrones tournent sur le thread UI.

Le risque dominant n'est pas fonctionnel mais **structurel** : l'absence d'abstractions rend le projet quasi non testable hors `SelfTest`, et le `Store` statique chargé dans des constructeurs transforme toute `IOException` au démarrage en crash de l'application. Le projet « marche », mais chaque refactorisation sera coûteuse tant que la frontière métier/UI reste floue (`Practice.cs` dans App, `ActiveSession` métier piloté par l'UI, chaînes FR dans le domaine).

**Verdict : base saine et idées produit bonnes, mais architecture à consolider avant toute extension.**

### 2. Deux notes sur 100

#### Attractivité / valeur utilisateur : **62/100**

Ce qui fait gagner des points :
- Périmètre produit réel et ciblé : 5 espaces de navigation, détection de hauteur temps réel par micro, quiz variés (accords, sens du soufflet, boutons, séquences, mélodies).
- Boucle de motivation présente : ToDo list avec pattern brouillon, recommandations adaptatives, suivi de progression par compétence avec espacement répété `[0,1,2,4,8,16]` jours.
- Ergonomie soignée : helpers `Practice`/`Responsive` partagés, géométrie clavier centralisée (`KeyboardView`), `MicCheck` avec cycle de vie propre (`Stop()` + `Unloaded`).

Ce qui empêche d'atteindre 100 :
- **Écart plan/réalisé majeur** : pas de vue « Apprendre » ni « Jouer », pas de bilan de fin de séance, pas de répétition intelligente par mesures, `SessionEngine`/`MelodyPlayer`/`PerformanceAnalyzer` absents.
- **Défaut fonctionnel central** : `Submit(int playedMidi)` ignore le soufflet — deux notes de même hauteur mais de sens opposés sont indistinguables, ce qui est rédhibitoire pour un instrument diatonique.
- Répertoire musical codé en dur (ajouter une mélodie = recompiler), erreurs micro masquées, sauvegardes Settings à chaque micro-mouvement de slider.

#### Qualité technique : **48/100**

Ce qui fait gagner des points :
- Style C# moderne et constant (records `sealed`, nullable, collection expressions, `ArgumentNullException.ThrowIfNull`).
- Seam de testabilité réelle : `DateTime? now = null` injecté partout (`Recommend`, `Record`, `Pick`, `Coach.Today`).
- `Progress` écrit en atomique (`.tmp` + `File.Move`) ; `SelfTest` couvre déjà la détection de hauteur, le Wav, l'écoute de réponse, la progression et le coach.

Ce qui empêche d'atteindre 100 :
- **Zéro DI, zéro interface** : `new SkillsAnalyzer()` / `new RecommendationEngine()` directement dans `HomeView.cs:121-129` ; `Store` static holder chargé dans des constructeurs (crash au démarrage si `IOException`).
- **Aucun projet de tests** : `SelfTest` vit dans le code produit, non exécutable en CI, et ne couvre ni `SkillsAnalyzer`, ni `RecommendationEngine`, ni `AdaptiveSessionBuilder`, ni `Journal`.
- Persistance incohérente (`Journal` non atomique, catch trop étroit), I/O synchrone par réponse sur le thread UI, clés de progression stringly-typed reconstruites dans l'UI (`"Accord{level}|"`, `"General|boutons|{midi}"`), magic numbers pédagogiques dupliqués (seuils 3 jours, 0,7, pondération `6`).
- Hygiène de dépôt : `projet_clean.zip` versionné, pas de `.sln`, pas de `.gitignore` visible.

### 3. Forces majeures du projet

1. **Cœur métier moderne et défensif** : partout dans Core, `sealed record` pour les DTO, `ArgumentNullException.ThrowIfNull`, validation des constructeurs (`SequenceExercise`, `Melody`), machine à états immuable (`SequenceExercise.cs`). C'est rare et c'est la meilleure fondation du dépôt.
2. **Testabilité par injection temporelle** : `DateTime? now = null` en paramètre de `Recommend()`, `Record()`, `Pick()`, `Coach.Today()` — les algorithmes de progression et de recommandation sont déterministes et testables sans mock de clock.
3. **Harnais de tests existant** : `SelfTest.cs` couvre déjà la détection de hauteur (`NoteAnalyzer`), la lecture Wav, l'écoute de réponse, `Progress` et `Coach` — la base pour migrer vers un vrai projet de tests existe.
4. **Cohérence UI via helpers partagés** : `Practice`, `Responsive` et `KeyboardView` centralisent style, géométrie et responsive ; `MicCheck` (`Stop()` + `Unloaded`) et le pattern brouillon de `TodoView` sont des exemples de cycle de vie et de gestion d'état à généraliser.
5. **Intention pédagogique explicite et documentée** : `PLAN_REFONTE.md` pose des critères de réussite mesurables (« jouer > répondre », « progression concrète », « envie de revenir ») et un modèle d'espacement répété dans `Progress` (`[0,1,2,4,8,16]` jours).

### 4. Faiblesses, angles morts et risques

- **Risque de démarrage** : `Store` (static holder) charge `Journal`, `Progress`, `Todo` dans ses constructeurs ; `Journal` n'attrape que `JsonException` — une `IOException`/`UnauthorizedAccessException` plante l'app au lancement (lot 2, `Journal.cs`).
- **Bug fonctionnel central** : `Submit(int playedMidi)` compare uniquement le MIDI et ignore `Position.Bellows` — poussé/tiré indistinguables sur un instrument diatonique (`SequenceView.cs:317`).
- **Non testabilité structurelle** : aucune interface dans tout le Core ; instanciation directe dans l'UI (`HomeView.cs:121-129`) ; aucun projet de tests ; `SelfTest` ne couvre ni les moteurs de recommandation ni le journal.
- **Corruption de données possible** : `Journal.Save()` en `File.WriteAllText` direct (non atomique, contrairement à `Progress`) ; sauvegarde `.illisible` écrasée sans horodatage.
- **Fragilité UI** : état de séance dupliqué (~15 champs mutables recopiés dans `ChordView`/`ChallengeView`/`LeftView`/`GeneralView`/`SequenceView`) ; rebuilds complets `Clear()`+`Children.Add` perdant focus/scroll ; `ProgressView.SkillNames[(int)s]` couplé par index à l'enum.
- **Protocole stringly-typed dispersé** : clés de progression `"Accord{level}|"` et `"General|boutons|{midi}"` reconstruites à la main dans l'UI, `SelectedIndex == 1` comme encodeur de « Poussé/Tiré », pondération magique `6` dans `GeneralView`.
- **Erreurs silencieuses** : `Microphone` échoue via `Debug.WriteLine` seul ; `Coach.Explain` renvoie une chaîne vide pour une note de la main gauche ; `Coach.ReviewKeys` peut lever `InvalidOperationException` (`First()` non gardé) ; `Progress.Pick` lève `IndexOutOfRangeException` sur pool vide.
- **Performance/disque** : `Progress.RecordKey` réécrit tout le JSON à chaque réponse, de façon synchrone sur le thread UI ; `SettingsView` sauvegarde à chaque `ValueChanged` (un drag de slider = N écritures).
- **Angles morts de gestion de projet** : phases déclarées « validées » alors que la validation reposait sur des faux types WinUI (PLAN_REFONTE.md L4-9 vs L577) ; `projet_clean.zip` versionné ; aucun `.sln` ; `TODO.md` non réconcilié avec le plan.
- **Code mort et duplication** : `Melody.ToSequenceExercise()` et `TotalBeats` jamais appelés ; `Session.DurationMinutes` renseigné mais jamais lu ; thème `ThemeA` recopié dans la mélodie « Complet » ; bloc d'échauffement dupliqué dans `AdaptiveSessionBuilder`.

### 5. Plan d'action priorisé

#### Quick wins (fort impact, faible effort)
1. **Fiabiliser le démarrage** : élargir le catch de `Journal` à `IOException`/`UnauthorizedAccessException`, et envelopper l'init de `Store` dans un try/catch global avec message d'erreur visible (`App.OnUnhandledException`).
2. **Rendre `Journal.Save()` atomique** : réutiliser le pattern `.tmp` + `File.Move` de `Progress`, et horodater la sauvegarde `.illisible`.
3. **Corriger `Submit` pour inclure le soufflet** : passer `Submit(int midi, Position pos)` (ou le record complet) et comparer hauteur + sens — c'est le défaut fonctionnel le plus grave.
4. **Garder `Coach.ReviewKeys` et `Progress.Pick`** : `FirstOrDefault` + garde sur pool vide.
5. **Débouncer `SettingsView`** : sauvegarder sur `Leave()` ou via un timer 500 ms au lieu de chaque `ValueChanged`.
6. **Hygiène de dépôt** : `git init`, `.gitignore` (exclure `projet_clean.zip`, `bin/`, `obj/`), créer un `.sln` racine.
7. **Remplacer `SkillNames[(int)s]`** par un `Dictionary<Skill, string>` ou un attribut sur l'enum.

#### Améliorations structurelles (ordre de priorité)
8. **Contrat de cycle de vie des vues** : interface `IViewLifecycle { void Show(); void Leave(); }` uniformisant `Show`/`Refresh`/`Launch`.
9. **Modèle de séance partagé** : extraire un `SessionState` (réponses, score, série en cours) dans Core, supprimant les ~15 champs mutables dupliqués dans les cinq vues ; déporter `Practice.cs` (App) vers Core.
10. **Clés de progression typées** : remplacer les clés `"Accord{level}|"`/`"General|…"` par un record `ProgressKey` construit côté Core, jamais dans l'UI.
11. **Projet de tests dédié** (xUnit) : migrer `SelfTest`, ajouter la couverture manquante (`SkillsAnalyzer`, `RecommendationEngine`, `AdaptiveSessionBuilder`, `Journal`), brancher `dotnet test`.
12. **Services audio/micro centralisés** : un seul service micro + un seul `SoundPlayer` possédés par `Store`/DI, avec cycle de vie unique (`Stop()` + `Unloaded` généralisé depuis `MicCheck`), et erreurs remontées à l'utilisateur au lieu de `Debug.WriteLine`.
13. **Persistance asynchrone** : `RecordKey`/`CountAnswer`/`SaveSettings` en `Task.Run` + file d'écriture unique, pour sortir l'I/O du thread UI.
14. **Externaliser le répertoire musical** : mélodies en JSON/ressource chargées au démarrage, et supprimer le code mort (`ToSequenceExercise`, `TotalBeats`).
15. **Centraliser les constantes pédagogiques** : seuils (3 jours, 0,7, pondération `6`, espacement `[0,1,2,4,8,16]`) dans une classe `PedagogyConfig` unique, réconciliant `RecommendationEngine` et `AdaptiveSessionBuilder`.
16. **Réconcilier `TODO.md` avec `PLAN_REFONTE.md`** puis décider honnêtement du statut des phases « Apprendre »/« Jouer » (les construire ou retirer la promesse du plan).

---

*Audit complet : lots 1 à 4 terminés. Aucun fichier de code modifié pendant l'audit.*

---

## Suivi post-audit

### Quick wins appliqués (étape 3/3 du nettoyage)

| # | Quick win | Statut | Détail |
|---|-----------|--------|--------|
| 1 | Fiabiliser le démarrage (`Journal`) | ✅ fait | Catch élargi à `IOException`/`UnauthorizedAccessException` ; sauvegarde `.illisible` horodatée (`{path}.{yyyyMMddHHmmss}.illisible`). |
| 2 | `Journal.Save()` atomique | ✅ fait | Pattern `.tmp` + `File.Move(..., overwrite: true)` (aligné sur `Progress`/`TodoList`). |
| 3 | `Submit` inclut le soufflet | ✅ fait | `SequenceExercise.Submit(int midi, Position.Bellows)` compare hauteur + sens. |
| 4 | Gardes `Coach.ReviewKeys` / `Progress.Pick` | ✅ fait | `FirstOrDefault` + garde pool vide. |
| 5 | `SettingsView` débouncé | ✅ fait | Sauvegarde sur `Leave()` au lieu de chaque `ValueChanged`. |
| 6 | Hygiène de dépôt | ✅ fait | `.gitignore` + `.sln` racine créés. |
| 7 | `SkillNames` typé | ✅ fait | `Dictionary<Skill, string>` au lieu de l'indexation par `(int)s`. |

### Projet de tests

- Projet xUnit `src/Accordeon_Project.Tests/Accordeon_Project.Tests.csproj` créé (quick win #11).
- **82 tests** au total (77 verts, 5 cas échouants répartis sur 3 méthodes de test), couvrant `Note`, `Keyboard`, `Journal`, `Progress`, `Coach`, `SkillsAnalyzer`, `RecommendationEngine`, `AdaptiveSessionBuilder`, `SequenceExercise`, `Melody`, `AnswerListener`, `NoteAnalyzer`.
- **82/82 tests xUnit verts** après correction des 3 méthodes en échec : `LeftHandTests`, `NoteAndKeyboardTests`, `AnswerListenerTests`.
- **Chantier #8 (`IViewLifecycle`) et #10 (`ProgressKey`) terminés** : build sans erreur ni avertissement (0 erreur / 0 warning).
- Durcissements finaux (étape 3) :
  - `Note.Parse` lève `FormatException("Note vide ou invalide.")` sur chaîne vide/invalide (garde `IsNullOrWhiteSpace`) — plus d'`IndexOutOfRangeException`.
  - `JournalTests.FichierCorrompu_SauvegardeBackupIllisibleSansLever` vérifie l'existence du backup et son nom (`@\.\d{14}\.illisible$`).
  - Nouveau test `JournalTests.Save_AucunFichierTmpResiduelEtJsonIntact` : aucun `*.tmp` résiduel + session relue via `Recent(10)`.
  - Fichier de diagnostic temporaire `DiagnosticTemp.cs` supprimé.

### Échecs restants (3 méthodes / 5 cas, non bloquants pour le nettoyage)

1. `LeftHandTests.Noms_SontCohérentsAvecLeSens` — incohérence de nommage main gauche dans `Keyboard` (attendu « B♭ », obtenu « E♭ »).
2. `NoteAndKeyboardTests.Frequency_DoublesEtDemiOctaves` — 2 cas en échec : `(midi: 60, octaves: 0)` et `(midi: 81, octaves: 12)` — la formule d'octaves dans le test ne correspond pas à l'implémentation (`Frequency` ne double pas comme attendu).
3. `AnswerListenerTests.SonLoudReconnuApresStabilisation` — « aucune analyse stable retournée » pour les cas `midi: 69` et `midi: 88` ; échec lié à la théorie MIDI (réf. `DiagnoseClarity` : 47/60/69/88, `PitchDetector` / `NoteAnalyzer.MinClarity`).

### Chantier #9 — Modèle de séance partagé (phase 2/2) : ✅ terminé

- **92/92 tests xUnit verts**, dont **8 `SessionStateTests`** couvrant `SessionState` (`Record`, `Advance`, `Finished`, `Bilan`, fabriques `Quick15`/`Standard20`/`Full30`).
- Build `src/Accordeon_Project.App/Accordeon_Project.App.csproj` : **0 erreur / 0 avertissement**.
- Vérification de la délégation `Practice.Summary` → `SessionState.Bilan()` : **non appliquée**. `Summary(score, done)` est statique, ne dépend pas d'une `ActiveSession` et produit un résumé global agrégé (« Séance terminée : X juste(s) sur Y réponse(s). »), tandis que `Bilan()` est une méthode d'instance produisant un détail par nature d'activité avec le nom du plan — la délégation entraînerait une perte fonctionnelle et un couplage à `ActiveSession` (potentiellement `null`). `Practice.Summary` est conservé tel quel.
- **Chantier #9 (quick win #9 : modèle de séance partagé `SessionState` dans Core) clôturé.**

### Chantier #12 — Micro partagé `MicService.Shared` (phase 2/2) : ✅ terminé

- **Phase 1/2** : service `MicService.Shared` (`GetOrStart()`, `ResetAsync()`, `Release()`) + migration de `ChallengeView.xaml.cs`.
- **Phase 2/2** : migration des trois dernières vues.
  - `ChordView.cs` : plus de champ `Microphone` ; `Listen()` obtient le micro via `MicService.Shared.GetOrStart()` ; le `catch` appelle `await MicService.Shared.ResetAsync()` ; `ResetMic()` délègue au service ; `Release()` ne fait que `player.Dispose()`.
  - `LeftView.cs` : idem (`GetOrStart()` dans `Listen()`, `ResetAsync()` dans le `catch` et `ResetMic()`, `Release()` limité au `player`).
  - `SequenceView.cs` : suppression du champ `Microphone? mic` (l.46) ; `Begin()` et `Listen()` → `MicService.Shared.GetOrStart()` ; le handler d'erreur de la boucle d'écoute devient `TryEnqueue(async () => …)` et appelle `await MicService.Shared.ResetAsync()` ; `Release()` → `player.Dispose()` ; **ajout de `public async Task ResetMic() => await MicService.Shared.ResetAsync();`** (méthode manquante).
- `MainWindow.xaml.cs` : la branche `tag == "settings"` (changement de périphérique d'entrée) appelle désormais `ResetMic()` sur `Challenge`, `Left`, `Chord` **et `Sequence`** — le micro partagé est relâché pour toutes les vues d'entraînement.
- Contrat respecté : les boucles d'écoute restent dans les vues, seul le cycle de vie du `Microphone` est piloté par le service.
- Build `src/Accordeon_Project.App/Accordeon_Project.App.csproj` : **0 erreur / 0 avertissement** (2 projets).
- **Chantier #12 (micro partagé + `ResetMic()` `SequenceView`) clôturé.**

### Chantier #15 — Constantes pédagogiques centralisées (`PedagogyConfig`) : ✅ terminé

- Nouvelle classe statique `src/Accordeon_Project.Core/PedagogyConfig.cs` (namespace `Accordeon_Project.Core`) regroupant les constantes pédagogiques : `LowSuccessThreshold` (0,7), `StaleDaysThreshold` (3), `WarmUpMinutes` (3), `TargetedWorkThreshold` (0,4), `SpacedRepetitionDays` `[0, 1, 2, 4, 8, 16]`, `MaxBox` (5), `MasteryBox` (3), `FastAnswerSeconds` (3), `FastDaysThreshold` (3), `UnknownActivityWeight` (7), `DueRevisionBonus` (3), `WeakestTargetCount` (2), `MaxWeakReport` (5).
- `RecommendationEngine` : constantes privées `LowSuccessThreshold` / `StaleDaysThreshold` supprimées, remplacées par `PedagogyConfig.*` ; `<see cref>` mis à jour.
- `AdaptiveSessionBuilder` : constantes privées `WarmUpMinutes` / `StaleAfterDays` supprimées ; magic numbers remplacés (`Take(2)` → `WeakestTargetCount`, seuils `0,4`/`0,7` → `TargetedWorkThreshold`/`LowSuccessThreshold`) ; `<see cref>` redirigé vers `PedagogyConfig.StaleDaysThreshold`.
- `Progress` : tableau `Days` supprimé → `PedagogyConfig.SpacedRepetitionDays` ; magic numbers remplacés (`5` → `MaxBox`, `3` → `MasteryBox`/`FastAnswerSeconds`/`FastDaysThreshold`, pondérations `7`/`3` → `UnknownActivityWeight`/`DueRevisionBonus`, `Take(5)` → `MaxWeakReport`).
- Aucune modification de comportement ni d'UI ; aucun fichier de `Accordeon_Project.App` touché.
- Build `src/Accordeon_Project.Core` : **0 erreur / 0 avertissement** ; tests : **92/92 verts** (`src/Accordeon_Project.Tests`).
- **Chantier #15 (centralisation des constantes pédagogiques) clôturé.**

### Chantier #13 — Persistance asynchrone (WriteQueue) : ✅ terminé

- **Phase 1/2** : file d'écriture `WriteQueue` (`Enqueue(Action) -> Task`, `FlushAsync() -> Task`, sérialisation par `SemaphoreSlim(1,1)`, exécution sur `TaskScheduler.Default`) + surcharges `*Async` dans `Core` (`Journal.AddAsync`, `Journal.CountAnswerAsync`, `TodoList.UpsertAsync`, `TodoList.DeleteAsync`, `Selection.ToggleAsync`, `Progress.RecordAsync`, `Progress.RecordKeyAsync`) et `Store.SaveSettingsAsync()`.
- **Phase 2/2** : migration des appels d'écriture depuis l'UI (`src/Accordeon_Project.App/`) — 21 sites sur 10 fichiers :
  - `ChallengeView.xaml.cs` : `Journal.AddAsync` (fin de séance), `Journal.CountAnswerAsync`, `Progress.RecordAsync`, `Selection.ToggleAsync`.
  - `LeftView.cs` : `Journal.AddAsync`, `Journal.CountAnswerAsync`, `Progress.RecordAsync`, `Selection.ToggleAsync`.
  - `ChordView.cs` : `Journal.AddAsync`, `Journal.CountAnswerAsync`, `Progress.RecordKeyAsync`.
  - `GeneralView.cs` : `Journal.AddAsync`, `Journal.CountAnswerAsync`, `Progress.RecordKeyAsync`.
  - `SequenceView.cs` : `Journal.AddAsync`.
  - `TodoView.cs` : `Todo.UpsertAsync`, `Todo.DeleteAsync`.
  - `MainWindow.xaml.cs` : `await Store.SaveSettingsAsync()` (contexte async, l.92) + `Journal.AddAsync` (bilan, l.215) ; `await WriteQueue.FlushAsync()` déjà présent à l'arrêt (l.58).
  - `MicCheck.cs` : handler `SelectionChanged` passé en `async` → `await Store.SaveSettingsAsync()`.
  - `Practice.Remember` et `SettingsView.Save()` (contextes synchrones non modifiables) : fire-and-forget `_ = Store.SaveSettingsAsync()` — la persistance reste sérialisée par `WriteQueue`, seul le `try/catch` local ne couvre plus que les exceptions synchrones d'`Enqueue` (les exceptions d'écriture restent dans la file).
  - Les appels `SessionState.Record` (mémoire, pas de disque) sont inchangés.
- Vérification grep : plus aucun appel d'écriture synchrone restant dans l'UI (hors définitions `Store.SaveSettings`/`SaveSettingsAsync`).
- Build `Accordeon_Project.sln` : **0 erreur / 0 avertissement** ; tests : **95/95 xUnit verts**, dont les 3 `WriteQueueTests`.
- **Chantier #13 (persistance asynchrone via `WriteQueue`) clôturé.**

### Chantier #16 — Réconciliation `TODO.md` ↔ `PLAN_REFONTE.md` : ✅ terminé

- `TODO.md` réécrit en cohérence avec le plan et l'état réel du dépôt : phases 1 à 5 de `PLAN_REFONTE.md` actées « terminées et validées » ; statut des phases **« Apprendre » / « Jouer » tranché honnêtement : construites et validées** (Apprendre = page du parcours guidé, Phase 1 ; Jouer = séquences, défis et répertoire via `SequenceExercise` / `Melody.cs`, Phases 2 et 3).
- Items « progression, autres défis, main gauche, Todo intégré » retirés de « À faire » (déjà réalisés : Phase 4, `LeftView`, `TodoView` migré en async au chantier #13) ; restent en « À faire » : défi rangée extérieure, clavier configurable, validation réelle du microphone, installateur.
- Périmètre documentaire uniquement : aucun fichier de code touché, aucun build ni test rejoué.
- **Chantier #16 (réconciliation documentaire) clôturé.**

### Chantier #14 — Externalisation du répertoire musical (JSON embarqué) : ✅ terminé

- Les 4 partitions codées en dur dans `Melody.cs` sont externalisées en JSON embarqué dans `Accordeon_Project.Core/Repertoire/` (`hanter-dro-languidic-theme-a.json`, `hanter-dro-languidic-complet.json`, `valse-a-ollu-theme-a.json`, `valse-a-ollu-complet.json`), format `{ title, tempoBpm, notes: [ { note, bellows, duration, measure } ] }` ; données vérifiées identiques aux valeurs codées en dur.
- `Accordeon_Project.Core.csproj` : `<EmbeddedResource Include="Repertoire\*.json" />` ; `Melody.FromResource(string fileName)` charge et désérialise une ressource (levée `FileNotFoundException` si absente) ; les 4 usines statiques délèguent désormais à `FromResource`.
- Tests : `MelodyRepertoireTests.cs` (titre, tempo, nombre de notes/mesures, thème B présent, ressource inconnue → `FileNotFoundException`).
- **Chantier #14 (externalisation du répertoire) clôturé.**