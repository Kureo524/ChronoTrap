# ChronoTrap

Workshop « Projet Chronos » - document de rendu

## 1. Le jeu

ChronoTrap est un jeu de réflexion au tour par tour, en vue isométrique. Chaque niveau donne une
petite équipe de personnages, une carte et un nombre de tours limité. On ne joue pas tout le monde
en même temps : on programme les personnages l'un après l'autre, dans la même tranche de temps.

Concrètement, on joue le premier personnage jusqu'à la fin de sa boucle. Le temps revient alors au
tour 1 et on prend le suivant, pendant que le premier refait exactement ce qu'on lui a fait faire.
Et ainsi de suite jusqu'à ce que toute l'équipe ait joué.

Les énigmes reposent sur la coordination : tenir une plaque pendant qu'un autre passe la porte,
pousser une caisse qui ne servira que plusieurs tours plus tard, traverser la ronde d'une sentinelle
au moment où elle regarde ailleurs.

Il y a quatre personnages :

| Personnage | Particularité |
|---|---|
| Voyageur | pousse les caisses légères |
| Éclaireur | peut bondir de deux cases, par-dessus un trou, mais ne pousse rien |
| Colosse | pousse aussi les blocs lourds |
| Horloger | peut figer une porte pendant 3 tours |

Sur les cartes on trouve des plaques, des portes (ouvertes tant que leurs plaques sont pressées),
des caisses et des blocs qui peuvent combler les trous, des sentinelles et des sorties.

### Les mécaniques de temps

- **Les boucles** : les personnages déjà joués sont rejoués et interagissent avec celui qu'on
  contrôle, dans une seule et même simulation.
- **Annuler / rétablir** sans limite, y compris en revenant dans une boucle précédente. On peut
  aussi recommencer la boucle ou le niveau.
- **La prévisualisation** : on voit le trajet à venir des personnages déjà joués, la ronde des
  sentinelles et une frise des actions de chaque personnage.

### Et les paradoxes ?

Les boucles enregistrent des intentions (« aller vers le nord au tour 3 ») et pas des positions.
À chaque modification, toute la partie est rejouée depuis le tour 1. Si une intention n'est plus
possible, par exemple parce qu'un personnage joué ensuite bloque le passage, elle ne fait rien : le
personnage reste sur place et continue avec ses actions suivantes. Le jeu signale ces divergences
en orange sur la frise et sur la carte.

J'ai préféré ça à un « paradoxe = défaite » : il ne peut jamais y avoir de situation
contradictoire, et ça permet des énigmes où l'on dévie volontairement un personnage déjà joué.

La contrepartie, c'est qu'un personnage ne peut enregistrer que des actions possibles avec ceux qui
ont joué avant lui. Un personnage qui aide les autres doit donc jouer en premier et anticiper le bon
moment sans les voir. Le niveau *Le gel* est construit autour de cette idée.

## 2. Pourquoi Unity

- La logique du jeu est écrite en C# sans aucune dépendance à Unity. Je peux donc la compiler et
  la tester en dehors du moteur, ce qui m'a servi à vérifier le déterminisme.
- C'est un jeu 2D avec des sprites : Unreal n'aurait rien apporté de plus pour le rendu.
- L'UI Toolkit permet de faire l'interface (frise, menus, panneaux) proprement, un peu comme du HTML/CSS.
- Je peux faire le build Windows depuis mon poste, et itérer vite.

## 3. Architecture

Le projet est coupé en deux parties qui ne se mélangent pas :

```mermaid
flowchart LR
    subgraph Simulation["Simulation (C# pur, sans Unity)"]
        LP[Lecture des niveaux] --> GS[État du jeu]
        PZ[Puzzle<br/>boucles, annuler,<br/>rejeu] --> TR[Résolution<br/>d'un tour] --> GS
    end
    subgraph Presentation["Présentation (Unity)"]
        GC[Contrôleur<br/>entrées, menus]
        BV[Plateau<br/>affichage, animations]
        HV[Interface]
    end
    GC -- "action du joueur" --> PZ
    PZ -- "état (lecture seule)" --> BV
    PZ -- "frise, résultats" --> HV
```

La présentation ne modifie jamais l'état du jeu : elle envoie une action (« bouger vers l'est »)
et affiche ce qui en résulte. La simulation, elle, ne sait pas qu'elle est affichée.

Dans le projet, ça se traduit par un dossier `Simulation` et un dossier `Presentation`, plus les
tests, les outils d'éditeur et les ressources (niveaux, sprites, interface).

### Un tour de jeu

Un tour se résout toujours dans le même ordre :

1. les personnages agissent, du plus ancien au plus récent ;
2. les portes s'ouvrent ou se ferment selon les plaques ;
3. les sentinelles avancent ;
4. on regarde si une sentinelle voit quelqu'un, puis si le niveau est gagné.

Cet ordre fixe rend la partie reproductible, et il reste facile à comprendre pour le joueur.

## 4. L'historique

J'ai choisi de **rejouer les actions depuis le début**. Chaque personnage garde simplement la liste
de ses actions. Annuler, c'est retirer la dernière action et rejouer la partie ; rétablir, c'est
la remettre.

J'ai comparé avec les autres approches possibles :

- **Sauvegarder l'état complet à chaque action** : annuler est instantané, mais ça prend 50 à
  350 fois plus de mémoire. Et surtout, ça ne marche pas avec les boucles : quand on modifie un
  personnage, ceux d'avant doivent être rejoués dans la nouvelle situation, donc un état sauvegardé
  avant la modification n'est plus juste.
- **Sauvegarder seulement les différences** entre deux états : plus léger que les états complets,
  mais même problème, et plus de code.
- **Des actions qui savent s'annuler** (pattern Command) : il faudrait écrire l'inverse de chaque
  règle (rouvrir une porte figée, ressortir une caisse d'un trou, annuler une capture...). Chaque
  nouvelle règle doublerait le travail et les risques de bug. Je l'ai écartée.

### Ce que ça coûte

J'ai mesuré les trois premières approches sur les solutions des 8 niveaux, et sur une grande carte
de test bien plus chargée que ce que le jeu propose :

| | Rejouer | États complets | Différences |
|---|---|---|---|
| Mémoire pour un niveau | une dizaine d'octets | 0,5 à 2 Ko | 150 à 300 octets |
| Temps pour annuler | 6 à 16 µs | moins de 1 µs | moins de 1 µs |
| Grande carte : mémoire | 120 octets | 43 Ko | 2 Ko |
| Grande carte : annuler | 60 µs | 1 µs | moins de 1 µs |

Rejouer est plus lent, mais on parle de quelques microsecondes, alors qu'une image à 60 FPS dure
environ 16 000 µs. Le joueur ne voit aucune différence. Si un jour les niveaux devenaient beaucoup
plus longs, on pourrait garder un état complet tous les N tours et ne rejouer qu'à partir de là.

Le rejeu a un autre avantage : il oblige la simulation à être déterministe. Si elle ne l'était pas,
annuler puis rétablir ne redonnerait pas la même partie, et les tests le verraient tout de suite.

## 5. Le déterminisme

Voici les sources de non-déterminisme que j'ai identifiées, et ce que j'en ai fait :

- **Les nombres à virgule** : ils peuvent donner des résultats légèrement différents d'une machine
  à l'autre. La simulation n'en utilise aucun : tout se passe sur une grille, avec des entiers. Les
  nombres à virgule n'existent que dans l'affichage (animations, caméra).
- **Le temps réel et le framerate** : le jeu est au tour par tour, la simulation ne connaît pas le
  temps qui passe. Une action du joueur = un tour.
- **L'aléatoire** : le générateur de Unity ou de C# ne garantit rien. J'ai écrit mon propre
  générateur (PCG32), avec une graine fixée par le niveau. Son état fait partie de l'état du jeu,
  donc il est rejoué comme le reste. Il sert à la sentinelle imprévisible du niveau 8.
- **Le moteur physique** : pas utilisé, les déplacements et collisions sont gérés à la main sur la grille.
- **L'ordre de parcours des collections** : la simulation n'utilise que des listes et des tableaux,
  parcourus toujours dans le même ordre.
- **Les variables globales et l'horloge** : il n'y en a pas dans la simulation.
- **Les entrées** : le joueur choisit une action par tour, le moment exact de l'appui ne compte pas.

### Comment je l'ai vérifié

L'état du jeu peut être converti en une suite d'octets, dont je calcule une empreinte. Deux états
identiques ont la même empreinte, ce qui permet de comparer facilement deux parties.

84 tests automatiques s'appuient dessus. Ils vérifient notamment que :

- rejouer deux fois la solution d'un niveau donne exactement la même partie ;
- tout annuler puis tout rétablir redonne les mêmes états ;
- l'empreinte de chaque solution est toujours la même. Je l'ai calculée en dehors de Unity, et le
  test passe aussi dans Unity : le résultat est identique sur les deux environnements ;
- chaque règle (portes, poussée, bond, gel, vision des sentinelles, divergences...) fait ce qu'elle doit.

J'ai aussi écrit un petit solveur qui vérifie chaque niveau : la solution fonctionne, on ne peut
pas gagner avec un seul personnage, et aucun personnage n'est inutile.

## 6. Limites et suite

- Il n'y a que 8 niveaux. Le solveur permettrait d'en créer d'autres assez vite.
- Un personnage qui aide doit jouer avant ceux qu'il aide. On pourrait autoriser une action
  impossible au moment de l'enregistrer, si un personnage joué plus tard la rend possible.
- Pour modifier un personnage déjà joué, il faut annuler jusqu'à lui. Pouvoir le sélectionner
  directement serait plus confortable.
- L'ordre des personnages est imposé par le niveau. Le laisser libre ajouterait de la réflexion.
- J'avais prévu d'autres idées que je n'ai pas eu le temps de faire : un Ingénieur qui actionne
  des leviers à distance, des cases où un personnage ne peut pas dévier.
- Les graphismes sont simples et il n'y a pas de son.

### Avec du recul

J'ai d'abord commencé un roguelite en temps réel, avec un personnage capable de revenir quelques
secondes en arrière. Techniquement ça marchait, mais le jeu n'était pas amusant. J'ai changé pour
le puzzle à mi-parcours, en gardant ce qui fonctionnait déjà (le générateur aléatoire, les
empreintes, les tests). Le tour par tour sur une grille a rendu le déterminisme beaucoup plus
simple à garantir qu'en temps réel.
