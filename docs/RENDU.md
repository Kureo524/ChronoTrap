# ChronoTrap — Document de rendu

Workshop « Projet Chronos » — Unity 6000.3.23f1

## 1. Concept

ChronoTrap est un jeu de réflexion au tour par tour en vue isométrique. Chaque niveau donne
une équipe de personnages, une carte et une limite de tours. Le joueur programme les
personnages **l'un après l'autre dans la même tranche de temps** :

1. il joue le premier personnage tour par tour, ses actions sont enregistrées ;
2. à la fin de sa boucle, le temps revient au tour 1 ;
3. il prend le personnage suivant pendant que les précédents rejouent leurs actions.

Les énigmes reposent sur la coordination : maintenir une plaque pendant qu'un autre franchit
la porte, préparer un passage qui ne servira que plusieurs tours plus tard, figer une porte au
bon tour, traverser la ronde d'une sentinelle au moment où elle regarde ailleurs.

Les personnages ont des capacités différentes :

| Personnage | Particularité |
|---|---|
| Voyageur | pousse les caisses légères |
| Éclaireur | bond de deux cases, franchit un trou, ne pousse rien |
| Colosse | pousse aussi les blocs lourds |
| Horloger | fige une porte adjacente dans son état pendant 3 tours |

Éléments : plaques, portes (ouvertes quand toutes les plaques de leur couleur sont pressées),
caisses et blocs (qui comblent les trous), trous, sentinelles, sorties.

### Mécaniques temporelles

- **Boucles temporelles / fantômes** : les boucles précédentes sont rejouées et interagissent
  avec la boucle en cours dans une seule simulation.
- **Annuler / rétablir illimité**, y compris à travers les boucles, plus « refaire la boucle » et
  « refaire le niveau ».
- **Prévisualisation** : trajets futurs des boucles précédentes, fantôme de leur prochaine position,
  ronde à venir des sentinelles, timeline de chaque personnage.

### Paradoxes

Les boucles enregistrent des **intentions** (« aller vers le nord au tour 3 »), pas des positions.
Toute modification re-simule la timeline depuis le tour 1. Si une intention passée devient
impossible (un personnage ultérieur bloque le passage), elle ne produit rien : le personnage reste
sur place et poursuit ses intentions suivantes depuis là. C'est une **divergence**, signalée en
orange dans la timeline et par un marqueur sur la carte.

Ce choix a été préféré à « paradoxe = échec » parce qu'il est cohérent par construction (il n'existe
aucun état contradictoire) et qu'il ouvre des énigmes où l'on dévie volontairement son propre passé.

Conséquence assumée : une boucle ne peut enregistrer que des actions possibles **compte tenu des
boucles précédentes**. Un personnage qui aide les autres (en tenant une plaque par exemple) doit donc
jouer avant eux, et doit anticiper le bon tour « à l'aveugle ». Le niveau *Le gel* repose entièrement
là-dessus.

## 2. Choix du moteur : Unity

- **C# pur pour la simulation.** La logique tient dans une assembly qui n'a aucune référence à
  `UnityEngine` (`noEngineReferences: true`). Le même code compile hors Unity, ce qui permet de
  le tester en ligne de commande et de vérifier le déterminisme sur un autre runtime.
- **Jeu 2D isométrique** : sprites et tri d'affichage suffisent, la puissance de rendu d'Unreal
  n'apporte rien ici.
- **UI Toolkit** (UXML/USS) pour une interface riche (timeline, panneaux) sans prefab.
- Itération rapide (compilation C#, Test Runner) et build Windows possible depuis Linux (backend Mono).

## 3. Architecture

```mermaid
flowchart LR
    subgraph Simulation["Simulation (C# pur, sans UnityEngine)"]
        LP[LevelParser] --> LD[LevelDef<br/>immuable]
        LD --> GS[GameState<br/>état complet, sérialisable]
        TR[TurnResolver<br/>Step : état + actions → état]
        PZ[Puzzle<br/>intentions, undo/redo,<br/>re-simulation]
        PZ --> TR --> GS
        SV[Solver<br/>BFS]
    end
    subgraph Presentation["Presentation (Unity)"]
        GC[GameController<br/>entrées, écrans]
        BV[BoardView<br/>rendu iso, animations]
        HV[HudView<br/>UI Toolkit]
    end
    GC -- "CharAction (intention)" --> PZ
    PZ -- "GameState (lecture seule)" --> BV
    PZ -- "timeline, résultats" --> HV
```

- La présentation ne modifie jamais l'état : elle envoie une `CharAction` et lit le résultat.
- La simulation ne connaît pas la présentation. Elle renvoie au besoin une liste d'événements
  (déplacement, capture, divergence) qui ne fait pas partie de l'état.
- Dossiers : `Assets/ChronoTrap/Simulation`, `Presentation`, `Editor`, `Tests`, `Resources`
  (niveaux en texte, sprites, UI).

### Un tour en quatre phases

1. Les personnages agissent **dans l'ordre des boucles** (le plus ancien d'abord). L'occupation est
   mise à jour après chacun : un « train » de personnages fonctionne.
2. Plaques puis portes. Une porte s'ouvre donc à la fin du tour où sa plaque est pressée, et reste
   ouverte tant que quelqu'un se tient dans son embrasure.
3. Les sentinelles avancent ou font demi-tour.
4. Vision des sentinelles (capture), puis objectif.

Cet ordre fixe est ce qui rend la simulation reproductible et explicable au joueur.

## 4. Stratégie d'historique

Retenue : **rejeu des intentions depuis l'état initial**. Chaque personnage a la liste de ses
actions (1 octet chacune). Annuler retire une action et re-simule ; rétablir la remet. En plus,
`Puzzle` garde l'état de chaque tour de la boucle en cours pour afficher la timeline (cache, pas
source de vérité).

### Mesures

Produites par `dotnet run -c Release --project Tools/SimBench` (.NET 10, Linux x64). Pour chaque
niveau, l'historique complet de la solution ; la ligne « stress » est une carte 20x20 avec
4 personnages, 30 tours et des actions aléatoires (seed fixe).

| Scénario | Actions | État (o) | Rejeu : mémoire | Rejeu : annuler | Snapshots : mémoire | Snapshots : annuler | Deltas : mémoire | Deltas : annuler |
|---|---|---|---|---|---|---|---|---|
| 01_relais | 11 | 48 | 11 o | 7.8 µs | 624 o | 0.4 µs | 138 o | 0.6 µs |
| 02_bond | 9 | 49 | 9 o | 6.2 µs | 539 o | 0.9 µs | 130 o | 0.6 µs |
| 03_contrepoids | 12 | 63 | 12 o | 9.3 µs | 882 o | 0.8 µs | 192 o | 0.7 µs |
| 04_pont | 13 | 59 | 13 o | 7.9 µs | 885 o | 0.5 µs | 206 o | 0.6 µs |
| 05_gel | 12 | 48 | 12 o | 6.2 µs | 672 o | 0.4 µs | 138 o | 0.8 µs |
| 06_ronde | 9 | 58 | 9 o | 9.9 µs | 638 o | 0.5 µs | 163 o | 0.7 µs |
| 07_rendez_vous | 23 | 75 | 23 o | 14.4 µs | 1875 o | 0.6 µs | 303 o | 0.8 µs |
| 08_imprevisible | 13 | 58 | 13 o | 16.0 µs | 870 o | 0.5 µs | 241 o | 0.7 µs |
| stress 20x20, 4 pers., 30 tours | 120 | 365 | 120 o | 59.8 µs | 43.1 Ko | 1.0 µs | 2231 o | 0.7 µs |

Mémoire = taille sérialisée des données d'historique (hors surcoût des objets .NET).
« Annuler » = temps moyen pour revenir à l'état précédent, sur 2000 itérations.

### Comparaison

| Stratégie | Mémoire | CPU pour annuler | Complexité | Verdict |
|---|---|---|---|---|
| Rejeu des intentions | minimale (1 o/action) | re-simulation : proportionnelle aux tours x personnages | très faible : une seule logique, `Step` | **retenue** |
| Snapshots complets | état entier par action (55 à 360 fois plus) | restauration directe | faible | possible, inutile ici |
| Deltas | 5 à 30 % des snapshots | patch + désérialisation | moyenne (calcul et stockage des diffs) | gain inutile à cette échelle |
| Commandes réversibles | proche des deltas | inversion directe | **élevée** : chaque règle doit savoir s'annuler | écartée |

Pourquoi le rejeu :

- **Le coût est négligeable à notre échelle** : 6 à 16 µs par annulation sur les vrais niveaux,
  60 µs sur un scénario bien plus gros que ce que le jeu propose. Une frame à 60 FPS dure 16 600 µs.
- **Il est indispensable pour les boucles.** Quand on modifie une boucle, les boucles précédentes
  doivent être rejouées dans le nouveau contexte (divergences). Un snapshot pris avant la modification
  serait faux ; seul le rejeu donne le bon résultat.
- **Il ne demande aucune logique d'inversion.** Avec le Command pattern, il faudrait annuler un gel de
  porte, une caisse tombée dans un trou, une capture, un tirage du RNG… Chaque nouvelle règle doublerait
  le travail et les risques de bug.
- **Il exige le déterminisme**, et en fait une propriété vérifiée en permanence : si la simulation
  n'était pas déterministe, annuler puis rétablir ne redonnerait pas le même état (testé).

Limite : le coût croît avec la longueur de la timeline. Au-delà de quelques centaines de tours, il
faudrait des snapshots périodiques (un tous les N tours) et ne rejouer que depuis le plus proche.

## 5. Sources de non-déterminisme et traitement

| Source | Risque | Traitement |
|---|---|---|
| Flottants | résultats différents selon le CPU, le compilateur, l'ordre des opérations | **aucun flottant dans la simulation** : grille entière, positions `int`. Les flottants n'existent que dans la présentation (interpolation, caméra) et ne repartent jamais vers la simulation |
| `Time.deltaTime`, framerate | résultat dépendant de la vitesse d'affichage | simulation au tour par tour : un appel à `Step` par action du joueur, aucune notion de temps réel |
| `UnityEngine.Random`, `System.Random` | graine et algorithme hors de contrôle | **PCG32** implémenté dans le projet, graine fournie par le niveau, état inclus dans `GameState`, sérialisé et hashé. Utilisé par les sentinelles erratiques. Vérifié contre les valeurs de l'implémentation de référence |
| Moteur physique | non déterministe entre machines | non utilisé : déplacements et collisions sur la grille, codés à la main |
| Ordre d'itération (`Dictionary`, `HashSet`) | ordre non garanti | la simulation n'utilise que des tableaux et des listes indexées ; ordre de résolution fixe (boucles, puis portes, puis sentinelles par index). Le `HashSet` du solveur ne sert qu'à tester l'appartenance |
| État global | valeur modifiée hors simulation | aucune variable statique mutable dans la simulation ; `LevelDef` est immuable |
| Horloge système | dépendance cachée | jamais lue par la simulation |
| Entrées | timing de l'appui | l'entrée est une intention discrète par tour (`CharAction`), indépendante du moment de l'appui |
| Runtime (.NET / Mono / IL2CPP) | différences d'implémentation | arithmétique entière uniquement, sérialisation little-endian explicite. Vérifié : mêmes empreintes sous Mono (Unity) et .NET 10 |

## 6. Garanties de déterminisme et méthode

L'état complet (`GameState`) est sérialisé dans un format binaire explicite et hashé (FNV-1a 64 bits).
Ce hash sert de preuve dans 84 tests NUnit, exécutés **dans Unity** (Test Runner, Mono) et **hors
Unity** (`dotnet test Tools/SimTests`, .NET 10), à partir des mêmes fichiers sources :

- **Rejeu** : rejouer deux fois la solution de chaque niveau donne la même suite de hashs.
- **Annuler / rétablir** : tout annuler puis tout rétablir redonne exactement les mêmes états.
- **Empreintes figées** : l'empreinte de la timeline de chaque solution est écrite en dur dans les
  tests. Elle a été calculée sous .NET et le test passe sous Mono : le déterminisme est vérifié entre
  deux runtimes.
- **Sérialisation** : écrire puis relire un état redonne le même hash.
- **RNG** : sorties identiques à l'implémentation de référence de PCG32 ; la sentinelle erratique
  produit la même ronde à chaque exécution.
- **Règles** : un test par règle (latence des portes, poussée, bond, gel, vision, divergence, ordre
  de résolution…).
- **Conception des niveaux** : un solveur (recherche en largeur) vérifie que chaque solution de
  référence gagne, qu'aucun niveau ne se gagne avec un seul personnage et qu'aucune boucle de la
  solution n'est superflue. L'outil `Tools/LevelCheck` affiche ces informations pendant la conception.

## 7. Limites et suite

- **8 niveaux** : le contenu reste court. L'outil de vérification permettrait d'en produire
  rapidement d'autres.
- **Les aides doivent jouer avant les autres** (conséquence de l'enregistrement par boucle). Une
  évolution possible : laisser enregistrer une intention impossible au moment de l'enregistrement,
  qui deviendrait possible grâce à une boucle ultérieure.
- **Réécriture d'une boucle passée** : aujourd'hui on revient en arrière par annulation. Pouvoir
  sélectionner une boucle ancienne et la modifier directement serait plus confortable.
- **Ordre des personnages imposé** par le niveau ; le rendre libre ajouterait une couche de réflexion.
- **Personnages prévus mais non faits** : l'Ingénieur (levier à distance), les ancres temporelles
  (divergence interdite sur certaines cases).
- **Graphismes générés par script** : lisibles mais simples. Pas de son.
- **Historique** : pour des niveaux beaucoup plus longs, passer à des snapshots périodiques.

### Recul sur le projet

Le projet a commencé par un roguelite en temps réel avec une capacité de retour en arrière
(branche `archive/roguelite`). Techniquement il fonctionnait (virgule fixe, rewind, tests de
déterminisme), mais le jeu n'était pas intéressant à jouer. Le passage au puzzle a été décidé à
mi-parcours, en réutilisant les briques déterministes (PCG32, sérialisation, hash, tests hors Unity).
Le tour par tour sur grille entière a rendu le déterminisme beaucoup plus simple à garantir que la
virgule fixe du prototype précédent.
