# Audit — Couplage au clavier Sol/Do 3 rangées (phase 2 : clavier configurable)

> Audit en lecture seule, aucune modification de code. Objectif : inventorier tout membre
> qui présuppose le tuning en dur (Sol/Do, 3 rangées, 11/10/9 boutons, Poussé/Tiré) pour
> préparer un clavier configurable, et proposer un design minimal rétro-compatible.

Légère imprécision assumée : les numéros de ligne cités proviennent de l'audit du
`src/` courant (décembre 2026) et peuvent dériver de quelques lignes après d'autres
modifications.

---

## 1. Inventaire des membres qui présupposent le tuning fixe

### 1.1 Cœur (`src/Accordeon_Project.Core`)

| Fichier | Membres couplés | Nature du couplage |
|---|---|---|
| `Keyboard.cs` | `Rows` (:8-16), `RightHand` (:18-21), `RowOf` (:24), `RightHandRow` (:27-28) | Table de 6 entrées (3 rangées × Poussé/Tiré) avec noms de notes Sol/Do en littéral (`"Si2 Ré3 Sol3…"`). 30 boutons → 60 positions. `RowOf` compte les `'` (structure, pas tuning) ; `RightHandRow` filtre par `RowOf`. |
| `Layout.cs` | `Width=300, Height=845, Diameter=68` (:6), `Y[][]` (:8-13, 11/10/9 entrées), `X=[78,150,222]` (:14), `Center()` (:17-23) | Géométrie relevée sur la photo de l'instrument Sol/Do. `Center` fait `X[row]` (une colonne par rangée) et `Y[row][int.Parse(Button.TrimEnd('\'')) - 1]` → casse si nb de rangées ou nb de boutons change. |
| `Coach.cs` | `Course` (:11-21), `Row` (:24), `Count` (:27-29) | 9 étapes en français figées sur les rangées 0/1/2 (« extérieure », « médiane », « intérieure »). `Row` délègue à `Keyboard.RightHandRow`. |
| `SelfTest.cs` | assertions :30-31 | `keys.Count == 60` et `38 notes différentes` en dur. |
| `Recordings.cs` | :8-10 | Nom de fichier WAV `« {index:00}_{midi}.wav »` où `index` = position dans `Keyboard.RightHand` → dépendant de l'ordre ET du MIDI. |
| `LeftHand.cs` | `Buttons` (:12-15, 12 boutons), `All` (:22-29) | Table 12 boutons avec X/Y littéraux et noms d'accords stradella Sol/Do (`b♭/e♭`, `B♭/E♭`, `b/g♭`…), basses MIDI 34/35/39/44, offset `extra = bass ? 0 : 100`. Sous-système indépendant du clavier droit. |
| `Chords.cs` | `Roots` (:17-18), `Build` (:26-44) | Voicings dérivés de `Keyboard.RightHand` filtré par classes de hauteur (:31) → s'adapte automatiquement si `Keyboard` change, mais `Roots` suppose la convention de noms français (`Mib`, `Sib`…). |
| `Melody.cs` | :99-103, :111-116 | Résolution des noms de notes du répertoire via `Keyboard.RightHand` (privilégie les rangées non-primées) ; `FormatException « Note inconnue »` si absent. Doc : le répertoire n'utilise que les rangées 1 et 1′. |
| `Note.cs` | — | Générique (noms scientifiques, `Parse`, `Name`, `Frequency`) : **non couplé**. |
### 1.2 Application (`src/Accordeon_Project.App`)

| Fichier | Lignes | Couplage |
|---|---|---|
| `ExplorerView.xaml.cs` | :31, :62 | Filtre `Keyboard.RightHand` par souffle ; regroupe par nom de note (doublons possibles en Sol/Do). |
| `Store.cs` | :33 | `Keyboard.RightHandRow(0)` + libellé en dur « Rangée extérieure » pour le rapport. |
| `ProgressView.cs` | :54, :65 | Parcourt `Keyboard.RightHand` complet (MIDI distincts × 2 soufflets). |
| `HomeView.cs` | :104 | `progress.Weakest(Keyboard.RightHand, 3)`. |
| `SequenceView.cs` | :172-173 | Résout les noms de notes des presets via `Keyboard.RightHand.First(...)` → dépendance runtime au tuning. |
| `KeyboardView.cs` | :15-16, :29-33, :46-48 | Consomme `Layout.Width/Height/Diameter/Center` pour la taille du canvas et le placement. |
| `ChallengeView.xaml.cs` | :18-24, :54, :187, :285-286, :392-402 | Switch sur `Rows.SelectedIndex` → `_ => Keyboard.RightHandRow(Rows.SelectedIndex)` ; index 4 = « Ma sélection » (magique, :54 et :402) ; `Rows.SelectedIndex = 3` (:187) ; tonalité de référence en dur `Note.Name(k.Midi) == "Sol4"` affichée « Référence : Sol » (:285-286) ; chaînes de souffle Poussé/Tiré (:392-402). |
| `ChallengeView.xaml` | combo `Rows` | 5 entrées en dur (Extérieure / Médiane / Intérieure / Clavier droit complet / Ma sélection). |

### 1.3 Tests (`src/Accordeon_Project.Tests`)

| Fichier | Couplage |
|---|---|
| `NoteAndKeyboardTests.cs` | 60 positions, 38 MIDI distincts, comptages par rangée 22/20/18, sémantique de `RowOf`, `RightHandRow(0)` = boutons 1–11, `RightHandRow(2)` = 1–9, noms de notes exacts de la rangée extérieure. |
| `LeftHandTests.cs` | 24 entrées / 12 boutons, basses 0–99 vs accords 100–199, libellés littéraux `"MG b♭/e♭"`, `"MG B♭/E♭"`. |
| `ProgressAndCoachTests.cs` :174-208 | 9 étapes de `Coach.Course`, rangées `[0,0,1,1,2,2,0,1,2]`, `Coach.Row(0/1/2)` = 22/20/18 = 60, comptage d'apostrophes. |
| `SequenceExerciseTests.cs` :5-9 | Positions auto-portées (`La'`, `Si'`, `Do'`) : convention de nommage Sol/Do mais **aucune dépendance à `Keyboard`** → non cassant. |
| `MelodyRepertoireTests.cs` | Tempo 160, comptages de boutons 12/24 (dépend du contenu du répertoire, pas du tuning directement). |
| `SelfTestRegressionTests.cs`, `NoteAnalyzerTests.cs`, `AnswerListenerTests.cs`, `SessionStateTests.cs` | **Aucun couplage tuning** (le `60` de `AnswerListenerTests.cs:42` est une fréquence Do4, sans rapport). |

### 1.4 Prototype et répertoire

- `Prototype/Program.cs` : itère `Keyboard.RightHand` (:76), `LeftHand.All` (:124), `Chords.All` (:149) pour un auto-test CSV → s'adapte structurellement, mais les attendu CSV sont figés sur Sol/Do.
- Répertoires JSON (`Core/Repertoire/*.json`, ex. `hanter-dro-languidic-theme-a.json`) : format `{note, bellows, duration, measure}` avec noms scientifiques (`Mi5`, `Ré5`…) et **aucune référence bouton** → format sûr, mais la résolution runtime passe par `Keyboard.RightHand` (`Melody.cs:99-116`, `SequenceView.cs:172-173`) → **dépendance runtime au tuning**.
---

## 2. Analyse de casse

### 2.1 Changement de tonalité (re-tuning des notes des rangées)

| Impact | Gravité | Détail |
|---|---|---|
| Mapping bouton → MIDI | 🔴 | Toutes les tables de `Keyboard.Rows` changent ; `RowOf`/`RightHandRow` (basés apostrophes/index) restent structurellement valides. |
| Répertoires JSON | 🔴 | Les noms de notes (`Mi5`…) ne correspondent plus → `FormatException « Note inconnue »` (`Melody.cs:103/116`, `SequenceView.cs:172-173`). Les fichiers doivent être re-transposés. |
| Enregistrements WAV | 🔴 | Noms `{index:00}_{midi}.wav` (`Recordings.cs:10`) : les MIDI changent → enregistrements existants orphelins. |
| `Chords.cs` | 🟢 | `Build` filtre par classes de hauteur depuis `Keyboard.RightHand` → les voicings se recalculent d'eux-mêmes. `Roots` ne casse que si la convention de noms français change. |
| `SelfTest` | 🟡 | L'assertion « 38 notes différentes » peut devenir fausse (le compte 60 reste si la structure est conservée). |
| Tests à noms exacts | 🔴 | `NoteAndKeyboardTests` (noms de la rangée extérieure), libellés `LeftHandTests` (si le système de basse change — hors périmètre). |
| Libellés positionnels | 🟢 | `Coach.Course`, `Store.cs`, `ChallengeView` : basés sur l'index de rangée, non sur les noms de notes — sauf la référence « Sol4 » de `ChallengeView.xaml.cs:285-286`. |
| `LeftHand` | 🟢 | Sous-système stradella indépendant du clavier droit. |

### 2.2 Changement du nombre de rangées (2, 3 ou 4)

| Impact | Gravité | Détail |
|---|---|---|
| `Layout.X[row]` | 🔴 | Table de 3 entrées → `IndexOutOfRangeException` pour une rangée ≥ 3 ; géométrie manquante si moins de rangées. |
| `Keyboard.RightHandRow(n)` | 🟡 | Retourne une liste vide pour n ≥ 3 (pas d'exception, mais UX cassée : `ChallengeView`, `Store`). |
| `Coach.Course` | 🔴 | 9 étapes figées sur les rangées 0–2. |
| Combo `ChallengeView.xaml` | 🔴 | 5 entrées en dur (3 rangées + complet + sélection). |
| `Layout.Width/Height/Diameter` | 🟡 | Constantes calées sur l'instrument 3 rangées 845 px de haut. |
| Tests | 🔴 | Comptages 22/20/18, cours 9 étapes (`ProgressAndCoachTests`), 60 positions (`NoteAndKeyboardTests`, `SelfTest`). |
| Vues itératives | 🟢 | `ProgressView`, `HomeView`, `ExplorerView` parcourent `RightHand` complet → s'adaptent structurellement. |

### 2.3 Changement du nombre de boutons par rangée

| Impact | Gravité | Détail |
|---|---|---|
| `Layout.Y[row][index]` | 🔴 | Table 11/10/9 entrées → hors limites via `Center()` (`int.Parse(Button) - 1`). |
| `Recordings` | 🔴 | L'index dans `RightHand` décale → tous les WAV au-delà du point de modification deviennent invalides. |
| `SelfTest` / tests | 🔴 | Assertions 60/38 et comptages par rangée. |
| Vues itératives | 🟢 | `ExplorerView`, `ProgressView`, `Chords`, `Melody` s'adaptent structurellement. |

---

## 3. Design minimal rétro-compatible proposé (phase 2)

### 3.1 Principe

Un profil embarqué `KeyboardProfile` (JSON), dont l'instance par défaut reproduit
**exactement** le layout Sol/Do actuel. Toutes les API publiques existantes
(`Keyboard.RightHand`, `RowOf`, `RightHandRow`, `Layout.Center`, `Coach.Course`,
`SelfTest`) conservent leur signature et leur comportement avec le profil par défaut
→ **aucun test existant n'a besoin de changer en phase 2**.

### 3.2 Forme proposée

```csharp
public sealed record KeyboardProfile
{
    public string Name { get; init; } = "Sol/Do 3 rangées";
    public RowProfile[] Rows { get; init; } = [];      // une entrée par rangée
    public double Width { get; init; }
    public double Height { get; init; }
    public double Diameter { get; init; }
    public double[] RowX { get; init; }                // un X par rangée (actuel : [78,150,222])
    public double[][] RowY { get; init; }              // Y par index de bouton (actuel : 11/10/9)
    public string[] RowNames { get; init; } = [];      // « extérieure », « médiane », « intérieure »
    public CourseStep[]? Course { get; init; }         // étapes du coach (optionnel)
    public string? ReferenceNote { get; init; }        // tonalité de référence (actuel : "Sol4")
}

public sealed record RowProfile(string Suffix, string[] Push, string[] Pull);
public sealed record CourseStep(string Title, int Row, string Skill);
```

- `Keyboard`, `Layout`, `Coach`, `SelfTest` lisent `KeyboardProfile.Current`
  (statique, remplaçable, défaut = profil embarqué généré depuis les tables actuelles).
- Le JSON du profil par défaut est embarqué en ressource
  (`AssemblyGetManifestResourceStream`) et régénéré depuis `Keyboard.Rows` +
  `Layout.Y/X` + `Coach.Course` pour garantir un comportement identique à l'existant.
- `Recordings` : conserver le schéma de nommage mais dériver l'index du profil actif ;
  documenter l'invalidation des WAV au changement de profil (ou basculer sur
  `{midi}_{soufflet}.wav` dans une phase ultérieure, hors rétro-compatibilité stricte).

### 3.3 Chaînes littérales à paramétriser (petit ensemble)

1. `ChallengeView.xaml.cs:285-286` — « Référence : Sol » + `Note.Name(k.Midi) == "Sol4"`
   → `profile.ReferenceNote`.
2. `Store.cs:33` — libellé « Rangée extérieure » → `profile.RowNames[0]`.
3. `ChallengeView.xaml` — combo 5 entrées → généré depuis `profile.Rows` (+ « complet »
   et « Ma sélection » fixes).
4. `Coach.cs:11-21` — titres d'étapes → dérivés de `profile.Course` / `RowNames`.
5. `Keyboard.cs:5,23` et `Layout.cs:3` — commentaires de doc citant les rangées
   (cosmétique).
6. `LeftHand.cs:12-15` — libellés stradella : **hors périmètre phase 2** (le système de
   basse est indépendant du clavier droit).

### 3.4 Ce qui n'est PAS affecté (validé)

- `Note.cs` (générique), `AnswerListener`, `SessionState`, `NoteAnalyzer`.
- Format des répertoires JSON (sûr par nom de note ; seule la résolution runtime via
  `Keyboard.RightHand` dépend du tuning).
- `SequenceExerciseTests` (positions auto-portées), `SelfTestRegressionTests`,
  `NoteAnalyzerTests`, `AnswerListenerTests`, `SessionStateTests`.
- `LeftHand` et le sous-système basse (sauf si le système stradella lui-même change).

---

## 4. Recommandations pour la phase 2

1. Commencer par extraire le profil par défaut en ressource embarquée +
   `KeyboardProfile.Current`, sans toucher aux appelants : vérifier que
   `rtk dotnet test` reste vert à l'identique.
2. Brancher `Keyboard`/`Layout`/`Coach`/`SelfTest` sur le profil, un membre à la fois.
3. Paramétriser ensuite les 5 chaînes littérales de la section 3.3.
4. Mettre à jour les tests **uniquement** pour couvrir les nouveaux comportements
   (profil alternatif), jamais pour réparer des tests existants — le profil par défaut
   doit les garder verts.
5. Documenter l'invalidation des enregistrements WAV au changement de profil dans
   `docs/GUIDE.md`.