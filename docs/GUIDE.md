# Accordéon Project — Guide d’utilisation

## Démarrer
- Depuis le projet : `.\lancer-application.cmd`. Installé : raccourci « Accordéon Project ».
- Dans **Paramètres**, choisissez le micro, la référence d’accord (441 Hz pour votre instrument) et l’objectif quotidien.
- Restez silencieux pendant le calibrage qui précède une série au micro.

## Pages
- **Accueil** : conseil du jour, reprise, entraînement libre, parcours, pratique récente.
- **S’entraîner** : format au choix (libre sans évaluation, 3, 10 ou 20 questions). « Terminer » arrête à tout moment ; « Réessayer » ne change ni le score ni la progression.
- **Mon clavier** : un clic fait entendre le bouton et colore les autres positions de la même note.
- **Ma progression** : maîtrisés, en cours, à revoir, jamais vus.
- **Paramètres** : test du micro, objectif, réglages avancés, export et import.

En entraînement libre, les réponses comptent dans l’objectif du jour, pas dans la maîtrise.

## Enregistrer mes propres sons
- Dans **Paramètres**, choisissez le dossier d’enregistrement (il est mémorisé immédiatement), puis cliquez sur « Enregistrer mes sons ».
- Choisissez la séance : **main droite** (60 sons), **main gauche** (24 sons) ou **accords**.
- Commencez par « Calibrer le micro » : restez silencieux 3 secondes pour mesurer le bruit de fond.
- Suivez la consigne affichée, puis « Enregistrer » : jouez le son et tenez-le (2 à 4 secondes selon la consigne). « Arrêter » annule la capture en cours.
- « Réécouter » rejoue le dernier son enregistré ; « Refaire » réenregistre le son affiché, sans repartir de la séance.
- Les sons enregistrés sont ensuite utilisés dans les exercices à la place des sons de synthèse.

## Exercices
| Catégorie | Niveau 1 | Niveau 2 | Niveau 3 |
|---|---|---|---|
| Main droite | choisir la note du bouton | jouer la note nommée | jouer la note entendue |
| Main gauche | nommer la basse ou l’accord du bouton | jouer le son nommé | jouer le son entendu |
| Accords (main droite) | nommer l’accord montré | jouer l’accord nommé | reproduire l’accord entendu |

**Notes et soufflet** : « sur quels boutons trouve-t-on cette note ? » et « poussé ou tiré ? ».

- Main droite et main gauche : chronomètre de 4 à 60 s et sélection personnalisée de boutons.
- Main droite : l’option « Confirmer aussi le bouton » s’ajoute aux niveaux 2 et 3.
- Accords : tenez environ 2 secondes. Toute position et les deux sens sont acceptés.
- La tolérance de justesse (Paramètres) s’applique aux notes seules de la main droite.
- Bleu : poussé. Rouge : tiré. Le bouton 7 extérieur, à picots, sert de repère.

## Progression
Chaque élément a une maîtrise de 0 à 5. Une bonne réponse la fait monter lorsqu’une révision est due
(après 1, 2, 4, 8 puis 16 jours) ; une erreur la remet à 0. « Instinctif » : réponses justes en 3 s ou moins
sur 3 jours différents. Dans la carte : rouge à revoir, orange en cours, vert maîtrisé (3 ou plus).

## Sauvegarde
Paramètres > Exporter crée une archive `.zip`. Les enregistrements audio n’en font pas partie :
copiez aussi les dossiers `resultats`, `resultats-gauche` et `resultats-accords`.

## En cas de problème
- Rien n’est entendu : vérifiez le micro choisi et l’autorisation Windows ; baissez le seuil.
- Des bruits déclenchent l’écoute : montez le seuil.
- Pas de son au clic : le dossier d’enregistrements correspondant manque.
- Erreurs : fichier `erreurs.log`, à côté du programme.
