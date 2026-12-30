# Accordéon Project — prototype de reconnaissance (étape 1)

Ce n'est pas encore l'application : c'est un programme en console qui vérifie que votre
micro et la détection reconnaissent bien votre accordéon.

## Installation (une seule fois)

1. Installez le SDK .NET 10. Dans le Terminal Windows :
   `winget install Microsoft.DotNet.SDK.10`
2. Fermez puis rouvrez le Terminal.
3. Vérifiez : Paramètres > Confidentialité et sécurité > Microphone, avec l'accès activé
   pour les applications de bureau.
4. Décompressez l'archive dans un dossier, par exemple `Documents\Accordeon_Project`.

La première compilation a besoin d'Internet pour télécharger NAudio. Ensuite, tout est local.

## Lancement

Double-cliquez sur `lancer.cmd`.

1. Choisissez d'abord **4 (auto-test)** : il doit afficher 242/242.
2. Puis **2 (écoute libre)** : jouez quelques notes pour vérifier que le micro réagit.
3. Puis **1 (test guidé)**, dans une pièce calme, micro à 30-50 cm, main droite seule.

## À me renvoyer

- Le fichier `resultats\<date>\rapport.csv` (ou son contenu copié-collé).
- En cas d'erreur de compilation : tout le texte affiché.
- En cas d'erreur à l'exécution : `erreurs.log`.

Les enregistrements `.wav` restent sur votre PC.

## Ce qui a été vérifié, et ce qui ne l'a pas été

- Vérifié : la détection sur sons de synthèse (38 notes, deux voix désaccordées, bruit).
- Vérifié : la compilation du code avec les sources de NAudio 3.3.0, sous Linux.
- **Non vérifié** : l'exécution sous Windows, la capture du micro et votre accordéon.

Critère pour passer à l'étape suivante : au moins 95 % de notes justes, bonne octave comprise.

## Étape 2 : la fenêtre du clavier

Décompressez la nouvelle archive **par-dessus** votre dossier, pour garder `resultats`.
Double-cliquez ensuite sur `lancer-application.cmd` (Internet nécessaire la première fois,
la compilation peut prendre quelques minutes).

La « vue joueur » est un miroir gauche-droite de la vue de face, tête en haut.

## Étape 3 : défi « rangée extérieure »

Dix questions, trois niveaux, chronomètre de 4 à 60 s, écoute au micro. Niveau 1 : choisir à l’écran la note du bouton montré (sans octave). Niveau 2 : jouer la
note nommée. Niveau 3 : jouer la note entendue. La progression est enregistrée dans %LOCALAPPDATA%\\Accordeon_Project (à copier pour la sauvegarder).

**Non vérifié** : la fenêtre WinUI n'a été ni compilée ni exécutée (impossible sous Linux).
En cas d'erreur, renvoyez tout le texte affiché.

## Main gauche

Page « Main gauche » : clavier et niveau 1. Pour l’enregistrer : `lancer.cmd`, choix 5,
puis compresser le dossier `resultats-gauche` et le joindre à la conversation.
