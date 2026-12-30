# Accordéon Project

Application Windows d'apprentissage de l'accordéon diatonique. Elle écoute au micro
(NAudio / WASAPI), détecte les notes, les basses et les accords joués, et propose des
exercices adaptatifs : main droite, main gauche, accords, parcours, progression et
professeur personnel.

Tout est **local** : aucune donnée ni aucun son n'est envoyé. Les données sont stockées
en JSON dans `%LOCALAPPDATA%\Accordeon_Project`.

## Technologies

- **C# / .NET 10** — WinUI 3 (Windows App SDK 2.7.2), application non empaquetée (`WindowsPackageType=None`), x64.
- **NAudio.Wasapi 3.3.0** — capture micro et lecture audio.
- **xUnit** — tests unitaires de la bibliothèque `Core` (125 tests).
- **Inno Setup 6** — installateur Windows.

## Structure du dépôt

| Chemin | Rôle |
|---|---|
| `src/Accordeon_Project.Core` | Logique métier sans interface : notes, claviers, détection de hauteur (`PitchDetector`, `NoteAnalyzer`, `AnswerListener`), main gauche (`LeftDetector`), accords (`ChordRecognizer`), progression, recommandations. Cible `net10.0`. |
| `src/Accordeon_Project.App` | Interface WinUI 3 (accueil, entraînement, clavier, progression, paramètres…). Cible `net10.0-windows10.0.19041.0`. |
| `src/Accordeon_Project.Prototype` | Programme console d'essais, enregistrements et auto-test. Cible `net10.0-windows`. |
| `src/Accordeon_Project.Tests` | Tests xUnit sur `Core`. |
| `installer/Accordeon-Setup.iss` | Script Inno Setup de l'installateur. |
| `publish.ps1` | Publie l'application en Release et compile l'installateur. |
| `docs/` | Documentation complémentaire : `GUIDE.md` (utilisation), `TECHNIQUE.md`, `AUDIT.md`. |
| `resultats/`, `resultats-gauche/`, `resultats-accords/` | Enregistrements audio générés (conservés pour la lecture des sons de référence). |

## Prérequis

- **Windows 10 (build 19041) ou supérieur**, x64.
- **SDK .NET 10** :

  ```powershell
  winget install Microsoft.DotNet.SDK.10
  ```

  Fermez puis rouvrez le terminal après l'installation.
- **Accès micro autorisé** : Paramètres > Confidentialité et sécurité > Microphone,
  avec l'accès activé pour les applications de bureau.
- **Internet** lors de la première compilation (téléchargement des paquets NuGet :
  NAudio, Windows App SDK). Ensuite, tout fonctionne hors ligne.

## Installation et lancement

### Lancer depuis les sources (développement)

- **Application WinUI** : double-cliquez sur `lancer-application.cmd`
  (équivalent : `dotnet run -c Release --project src\Accordeon_Project.App -p:Platform=x64`).
  La première compilation peut prendre quelques minutes.
- **Prototype console** : double-cliquez sur `lancer.cmd`, puis choisissez :
  - **4 (auto-test)** — vérifie la détection et la progression sur sons de synthèse ;
  - **2 (écoute libre)** — vérifie que le micro réagit ;
  - **1 (test guidé)** — test guidé au micro, dans une pièce calme, micro à 30-50 cm.

### Installer l'application (utilisateur final)

Exécutez l'installateur `Accordeon-Setup.exe` s'il vous a été fourni. L'installation se
fait **pour l'utilisateur courant, sans droits administrateur**, dans
`%LOCALAPPDATA%\Programs\Accordeon`, avec raccourci Bureau optionnel.

## Compiler, tester, publier

```powershell
# Compiler la solution
dotnet build Accordeon_Project.sln

# Lancer les tests unitaires (Core)
dotnet test src\Accordeon_Project.Tests

# Publier en Release + compiler l'installateur
.\publish.ps1
```

`publish.ps1` effectue trois étapes :
1. `dotnet publish src\Accordeon_Project.App -c Release -o publish` (et copie les dossiers
   `resultats` et `resultats-gauche` dans `publish`, car l'application en a besoin pour ne
   pas être muette) ;
2. recherche d'Inno Setup 6 (`ISCC.exe`) ;
3. compilation de `installer\Accordeon-Setup.iss` → `installer\Output\Accordeon-Setup.exe`.

Si Inno Setup n'est pas installé, installez-le puis relancez le script :

```powershell
winget install JRSoftware.InnoSetup
```

## Configuration

### Dans l'application

Ouvrez la page **Paramètres** :
- choix du **micro** ;
- **référence d'accord** (441 Hz pour cet instrument) ;
- **tolérance de justesse** (appliquée aux notes seules de la main droite) ;
- **objectif quotidien** ;
- **export / import** de la progression (archive `.zip`).

### Clavier droit configurable

Le clavier droit est piloté par un fichier de réglage intégré :
`src/Accordeon_Project.Core/Keyboard/default.json` (profil « Sol/Do » par défaut). Il
décrit la géométrie des rangées et les notes poussées/tirées de chaque rangée
(extérieure, médiane, intérieure), ainsi que le parcours pédagogique. Après modification,
relancez l'application ; les enregistrements de référence devront être refaits si la
géométrie change.

### Données persistantes

Emplacement : `%LOCALAPPDATA%\Accordeon_Project`

| Fichier | Contenu |
|---|---|
| `progression.json` | Maîtrise de chaque bouton (niveaux 0 à 5, révision espacée) |
| `journal.json` | Historique des séances |
| `selection.json` | Sélection personnalisée de boutons |
| `reglages.json` | Réglages (micro, objectif, justesse…) |
| `todo.json` | Liste de tâches intégrée |

Les enregistrements audio (`.wav`) restent dans `resultats`, `resultats-gauche` et
`resultats-accords` à côté de l'application ; ils ne sont pas inclus dans l'export.

## Détection audio (résumé technique)

- **Note seule (main droite)** : méthode MPM (`PitchDetector`), passe-haut, médiane de
  fenêtres (`NoteAnalyzer`, `AnswerListener`). La4 = 440 Hz.
- **Main gauche** : `LeftDetector` — une composante sous 170 Hz indique une basse ; sinon
  recherche de fondamentale et quinte. L'octave n'est pas jugée.
- **Accords** : `ChordRecognizer` — décomposition du spectre sur les 60 notes seules
  (moindres carrés non négatifs).

## Documentation complémentaire

- [`docs/GUIDE.md`](docs/GUIDE.md) — guide d'utilisation détaillé (pages, exercices,
  progression, sauvegarde).
- [`docs/TECHNIQUE.md`](docs/TECHNIQUE.md) — décisions techniques et architecture.
- [`docs/AUDIT.md`](docs/AUDIT.md) — audit, refonte et validation.

## Licence des dépendances

- .NET et NAudio : licence MIT.
- Windows App SDK : conditions Microsoft.
- Inno Setup : voir sa licence.