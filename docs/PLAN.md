# ChronoTrap — Plan

Puzzle au tour par tour, vue isométrique. Le joueur dispose d'une équipe de personnages
qu'il programme l'un après l'autre dans la même tranche de temps : chaque boucle rejoue
les personnages déjà enregistrés pendant qu'on contrôle le suivant.

## Règles validées

### Boucles
- Un niveau = une carte, une limite de tours `T`, une liste ordonnée de personnages (ordre imposé), un objectif.
- On contrôle le personnage `k` tour par tour. Les personnages `0..k-1` rejouent leurs actions enregistrées en même temps.
- Fin de boucle volontaire ou automatique au tour `T`. Un personnage qui a fini sa boucle reste immobile sur sa dernière case (il pèse toujours sur une plaque, il peut toujours être vu).
- Les personnages `> k` ne sont pas encore sur la carte.

### Enregistrement et divergences
- On enregistre des **intentions** (attendre, se déplacer vers N/E/S/O, capacité vers N/E/S/O), pas des positions.
- Toute modification re-simule la timeline depuis le tour 0.
- Une action enregistrée devenue impossible ne fait rien : le personnage reste sur place et continue ses intentions suivantes depuis là. C'est une **divergence**, affichée en orange dans la timeline. Pas d'échec automatique.
- Le personnage contrôlé ne peut pas jouer une action impossible (refusée, aucun tour consommé).

### Résolution d'un tour
1. Personnages, dans l'ordre des boucles (le plus ancien d'abord). L'occupation est mise à jour après chaque personnage : un « train » fonctionne si le premier de la file est le plus ancien.
2. Environnement : plaques -> portes (une porte s'ouvre donc au tour qui suit la pression). Une porte qui devrait se fermer sur une case occupée reste ouverte.
3. Sentinelles : avancent d'une case, font demi-tour si bloquées.
4. Vérifications : vision des sentinelles (capture), objectif.

### Victoire / échec
- Victoire dès qu'à la fin d'un tour l'objectif est rempli (ex : N personnages sur des cases de sortie).
- Plus de personnage disponible et objectif non rempli : échec, le joueur annule ou recommence.

### Personnages (prototype)
| Personnage | Déplacement | Capacité |
|---|---|---|
| Voyageur | 1 case, pousse les caisses légères | — |
| Éclaireur | 1 case, ne pousse pas | Bond : 2 cases en ligne droite, peut franchir un trou |
| Colosse | 1 case, pousse caisses et blocs lourds | — |
| Horloger | 1 case, ne pousse pas | Fige une porte adjacente dans son état actuel pendant 3 tours |

### Éléments
- Mur, sol, vide.
- Plaque (lettre minuscule) : pressée par un personnage, une caisse ou un bloc.
- Porte (lettre majuscule) : ouverte quand **toutes** les plaques de sa lettre sont pressées.
- Caisse légère, bloc lourd : poussés dans un trou, ils le comblent.
- Trou : infranchissable à pied.
- Sortie.
- Sentinelle : patrouille en ligne droite, voit en ligne droite jusqu'au premier obstacle ; un personnage vu est capturé et ses actions suivantes n'ont plus lieu. Variante erratique : choisit sa nouvelle direction avec le RNG seedé de l'état.

### Confort
- Annuler / rétablir illimité, y compris à travers les boucles.
- Recommencer la boucle, recommencer le niveau.
- Timeline par personnage (actions, tour courant, divergences, capture).
- Trajets futurs des boucles précédentes dessinés sur la carte.
- Cases accessibles mises en évidence au survol.

## Architecture
- `Simulation/` : C# pur, aucune référence à UnityEngine (asmdef `noEngineReferences`). Entiers uniquement.
  - `LevelDef` + `LevelParser` : niveaux au format texte.
  - `GameState` : état complet, sérialisable, hashable.
  - `TurnResolver` : `Step(état, actions) -> état suivant`.
  - `Puzzle` : enregistrements par personnage, undo/redo, re-simulation, snapshots par tour.
- `Presentation/` : rendu isométrique (sprites), animations, entrées souris/clavier, UI Toolkit.
- `Tests/` : NUnit, exécutés dans Unity et via `dotnet test Tools/SimTests`.

## Stratégie d'historique
Rejeu des intentions depuis l'état initial (au plus 4 personnages x 12 tours), avec un snapshot
par tour conservé pour consulter la timeline. À comparer et mesurer dans le document :
snapshots complets, deltas, commandes réversibles.

## Contenu du prototype
- Personnages : Voyageur, Éclaireur, Colosse, Horloger.
- 6 niveaux, chacun avec une solution de référence rejouée par les tests.

## Reporté (document, « avec plus de temps »)
Réécriture d'une boucle passée, ordre libre des personnages, Ingénieur (levier à distance),
ancres temporelles (divergence = échec), relief.
