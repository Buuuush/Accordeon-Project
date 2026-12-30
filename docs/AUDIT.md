# Accordéon Project : audit, refonte et validation

## A. Audit (C = critique, I = important, S = secondaire)
Fichiers : dans `src/Accordeon_Project.App`.

| P | Écran · fichier | Problème et impact | Correction | État |
|---|---|---|---|---|
| C | Premier lancement · MainWindow | Aucune présentation ni test du micro : le débutant ne sait pas par où commencer | Fenêtre de bienvenue, ignorable | Fait |
| C | Accueil · HomeView | Raccourcis et chiffres, sans direction | Conseil du jour, reprise, parcours | Fait |
| C | Défis · 4 vues | Séries de 10 imposées, toujours notées | Libre, 3, 10 ou 20 ; « Terminer » | Fait |
| I | Défis · ChallengeView | Erreur sans explication ni nouvel essai | Note entendue, positions attendues, « Réessayer » (main droite) | Fait en partie |
| I | Défis · ChallengeView | Réglages avant la question | Regroupés dans « Options » | Fait |
| I | Défis · ChallengeView | Aucun retour sur le signal pendant l'écoute | Niveau sonore et état de détection (main droite) | Fait en partie |
| I | Navigation · MainWindow | « Todo » de développement visible | Visible en Debug seulement | Fait |
| I | Paramètres · SettingsView | Seuil, La4 et cents au même niveau que le micro | « Réglages avancés » expliqués | Fait |
| I | Progression · ProgressView | Onze barres ; états distingués par la couleur seule | Activités essayées seulement, symboles ✓ ~ ! | Fait |
| I | Messages · toutes les vues | Exceptions brutes affichées | Messages en français, détail dans erreurs.log | Fait (sauf TodoView) |
| S | Clavier · ExplorerView | Positions multiples en texte seulement | Mises en couleur | Fait |
| S | Micro · Microphone | La file audio grossissait hors écoute | File bornée | Fait |

## B. Organisation et parcours
Accueil, S'entraîner, Mon clavier, Ma progression, Paramètres.
- Débutant : bienvenue, test du micro, 3 questions sans micro.
- Occasionnel : « Reprendre » ou « Entraînement libre », arrêt à tout moment.
- Régulier : conseil (erreurs, puis révisions dues, puis parcours).
- Avancé : sélection de boutons, sens du soufflet (main droite), options.

## D. Fichiers
- Nouveaux : `Core/Coach.cs`, `App/Practice.cs`, `App/MicCheck.cs`.
- Modifiés : HomeView, MainWindow, ChallengeView, LeftView, ChordView, GeneralView, SettingsView, ProgressView, ExplorerView, KeyboardView, Microphone, `Core/Settings.cs`, `Core/Journal.cs`, `Core/SelfTest.cs`, `docs/GUIDE.md`.
- Algorithmes de détection, claviers et format de la progression : inchangés.

## E. Validation
- Cœur métier : compilé avec .NET 10, auto-test 248/248.
- Interface : types vérifiés avec des **faux types WinUI** écrits pour l'occasion. Cela ne valide ni les vraies signatures WinUI, ni le XAML.
- **Non fait** : compilation Windows, exécution, micro, mise à l'échelle, clavier et lecteur d'écran.

À essayer sur Windows : `lancer-application.cmd` ; bienvenue (renommer `%LOCALAPPDATA%\Accordeon_Project`) ; chaque format sur les 4 catégories ; « Terminer » et « Réessayer » ; test du micro puis exercice ; export et import ; fenêtre à 500 px et à 150 %.

## F. Restant
- Le micro reste ouvert après un exercice (indicateur Windows allumé).
- Réessai, niveau sonore et filtre de soufflet : main droite seulement.
- Infos sur les accords dans « Mon clavier » : non faites.
- Temps d'entraînement et « progrès récents » : non mesurés aujourd'hui, donc non affichés.
- Choix du clavier : une seule disposition existe dans le code.
- Parcours guidé : main droite seulement.
- Une seule réussite par échéance fait monter la maîtrise : une étape demande plusieurs jours.
