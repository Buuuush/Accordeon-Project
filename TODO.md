# Todo

> Réconcilié avec `PLAN_REFONTE.md` (chantier #16 clôturé) — état aligné sur le dépôt.

## Terminé
### Fondations instrument
- [x] Choix : WinUI 3, deux modes pour les notes en double, ordre des rangées
- [x] 3e rangée vérifiée sur l'instrument ; 2 voix à la main droite
- [x] Détection de hauteur testée sur sons de synthèse

### Refonte — phases 1 à 5 de `PLAN_REFONTE.md` (toutes terminées et validées)
- [x] Phase 1 — Refonte de l'expérience : navigation, page **Apprendre**, carte d'accueil avec choix 15 / 20 / 30 min, bandeau, journal
- [x] Phase 2 — Activités musicales (**Jouer**) : `SequenceExercise`, `SequenceView.cs` (écoute micro, puces note + bouton + P/T, barre de progression, enregistrement dans `Journal.cs`)
- [x] Phase 3 — Répertoire musical : `Melody.cs` (`Hanter dro de Languidic`, `La Valse à Ollu`), filtre par mesure, bouton « Écouter / Stop » avec tempo et durées relatives
- [x] Phase 4 — Progression et professeur personnel : `SkillsAnalyzer`, `RecommendationEngine`, `AdaptiveSessionBuilder`, blocs « Points à travailler » / « Recommandations » / « Programme adapté » dans `HomeView.cs`
- [x] Phase 5 — Finitions UX : sélecteur de vitesse 50 % / 75 % / 100 %, surbrillance et défilement de la puce en cours (`SetChipHighlight`), bandeau de résumé des séances

### Validations et qualité
- [x] Prototype compilé sous Windows 11 ; test guidé : 60/60 ; fenêtre WinUI du clavier validée
- [x] Main gauche : `LeftView`, identification des basses/accords et reconnaissance auditive en place
- [x] Todo intégré : `TodoView` / `TodoList` avec persistance asynchrone (`WriteQueue`, chantier #13)
- [x] Clavier configurable : clavier droit désormais piloté par `Keyboard/default.json` via `KeyboardProfile`
- [x] Build 0 erreur / 0 avertissement ; 125/125 tests xUnit verts (chantiers #8, #9, #10, #12, #13, #15 clôturés)

## À faire
- [x] Validation réelle du micro et du défi rangée extérieure sur l'instrument physique (compilation et tests faits)
- [x] Installateur : script Inno Setup (`installer/Accordeon-Setup.iss`) + `publish.ps1` prêts, `dotnet publish` validé (0 erreur), installateur compilé et testé
