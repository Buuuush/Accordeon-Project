# Accordéon Project — Documentation technique

## Décisions
- C# / .NET 10, WinUI 3 (Windows App SDK), application non empaquetée.
- NAudio (WASAPI) pour le micro, `MediaPlayer` pour la lecture.
- Données en fichiers JSON (et non SQLite, prévu dans l’étude) : simples à sauvegarder.
- Installateur Inno Setup (et non Velopack) : sans modification du démarrage, sans mise à jour automatique.
- Tout est local : aucune donnée ni aucun son n’est envoyé.

## Projets (`src`)
| Projet | Rôle |
|---|---|
| `Accordeon_Project.Core` | notes, claviers, détection, progression ; sans interface |
| `Accordeon_Project.App` | interface WinUI |
| `Accordeon_Project.Prototype` | console : essais, enregistrements, auto-test |

## Audio
- **Note seule** : `PitchDetector` (méthode MPM), passe-haut, médiane de fenêtres (`NoteAnalyzer`, `AnswerListener`).
- **Main gauche** : `LeftDetector`. Une composante sous 170 Hz indique une basse ; sinon on cherche fondamentale et quinte. L’octave n’est pas jugée.
- **Accords** : `ChordRecognizer`. Le spectre est décomposé sur les 60 notes seules (moindres carrés non négatifs).
  Essai sur les enregistrements : 117/122 accords validés (réglage fait sur ces mêmes sons).

## Claviers
- Main droite : `Keyboard.cs` (La4 = 440 Hz). Positions à l’écran : `Layout.cs`.
- Main gauche : `LeftHand.cs`. Accords : `Chords.cs`, déduits du clavier.
- Modifier le clavier demande aujourd’hui de changer ces fichiers et de refaire les enregistrements.

## Données (`%LOCALAPPDATA%\Accordeon_Project`)
`progression.json`, `journal.json`, `selection.json`, `reglages.json`, `todo.json`.

## Compiler, tester, livrer
- Compiler et lancer : `.\lancer-application.cmd`.
- Tester : `.\lancer.cmd`, choix 4 (détection et progression, sur sons de synthèse). L’interface n’a pas de test automatisé.
- Installateur : `creer-installateur.ps1` (Inno Setup requis).

## Dépendances
.NET et NAudio : licence MIT. Windows App SDK : conditions Microsoft. Inno Setup : voir sa licence.

## Limites connues
Clavier non modifiable depuis l’application, pas de mise à jour automatique.
