# ChronoTrap

Puzzle isométrique au tour par tour : une équipe de personnages, programmés l'un après
l'autre dans la même tranche de temps. Chaque boucle rejoue les personnages déjà enregistrés
pendant qu'on contrôle le suivant.

- Règles du jeu : [docs/PLAN.md](docs/PLAN.md)
- Document de rendu (architecture, historique, déterminisme) : [docs/RENDU.md](docs/RENDU.md)

## Jouer

Build Windows : décompresser `ChronoTrap-Windows.zip` et lancer `ChronoTrap.exe`.

| Action | Souris | Clavier |
|---|---|---|
| Se déplacer | clic gauche sur une case verte | flèches / ZQSD / WASD |
| Capacité | clic droit sur une case bleue | Maj + direction |
| Attendre | — | Espace |
| Fin de boucle | — | Entrée |
| Annuler / rétablir | — | Ctrl+Z / Ctrl+Y |
| Refaire la boucle | — | R |
| Menu | — | Échap |

Au clavier, les directions suivent les diagonales de l'écran : Haut = vers le haut-droite.

### Personnages

| Personnage | Particularité |
|---|---|
| Voyageur | pousse les caisses légères |
| Éclaireur | capacité : bond de deux cases, par-dessus un trou ; ne pousse rien |
| Colosse | pousse aussi les blocs lourds |
| Horloger | capacité : fige une porte adjacente pendant 3 tours ; ne pousse rien |

### Niveaux

| # | Niveau | Idée |
|---|---|---|
| 1 | Le relais | tenir une plaque pendant que l'autre passe |
| 2 | Le bond | l'Éclaireur franchit un trou |
| 3 | Contrepoids | une caisse tient une plaque pour toujours |
| 4 | Le pont | le Colosse comble un trou avec un bloc lourd |
| 5 | Le gel | l'Horloger fige une porte au bon tour, avant même que la plaque soit pressée |
| 6 | La ronde | passer quand la sentinelle regarde ailleurs |
| 7 | Rendez-vous | trois personnages, deux sorties à occuper en même temps |
| 8 | L'imprévisible | sentinelle erratique (RNG seedé) |

## Ouvrir le projet

- Unity **6000.3.23f1**, avec le module Windows Build Support pour le build.
- Ouvrir le dossier dans Unity Hub, puis la scène `Assets/Scenes/Main.unity`.
- Si la scène manque : menu **ChronoTrap > Préparer le projet**.

## Structure

```
Assets/ChronoTrap/
  Simulation/    logique du jeu, C# pur sans référence à Unity
  Presentation/  rendu isométrique, entrées, interface (UI Toolkit)
  Editor/        préparation de la scène, import des sprites, builds
  Tests/         tests NUnit (Unity et dotnet)
  Resources/     niveaux (.txt), sprites, UI (UXML/USS)
Tools/
  SimTests/      exécute les tests hors Unity
  LevelCheck/    vérifie les niveaux avec le solveur
  SimBench/      mesure les stratégies d'historique
  Art/           génération des sprites
docs/            plan et document de rendu
```

## Tests

84 tests NUnit : règles, annuler/rétablir, solutions des niveaux, empreintes de référence.
Les mêmes fichiers tournent dans Unity (Mono) et hors Unity (.NET).

- Dans Unity : Window > General > Test Runner > EditMode.
- Sans Unity : `dotnet test Tools/SimTests`

## Outils

```
dotnet run -c Release --project Tools/LevelCheck     # tous les niveaux
dotnet run -c Release --project Tools/LevelCheck -- 05  # un niveau
dotnet run -c Release --project Tools/SimBench       # mesures du document
```

`LevelCheck` indique pour chaque niveau si la solution de référence gagne, si le premier
personnage peut gagner seul (il ne doit pas), si une boucle est superflue, et la plus courte
dernière boucle trouvée par le solveur.

## Build

Menu **ChronoTrap > Build Windows**, ou en ligne de commande :

```
Unity -batchmode -projectPath . -executeMethod ChronoTrap.EditorTools.ProjectTools.BuildWindows -quit
```

Le build est produit dans `Builds/Windows/`.

## Créer un niveau

Fichier texte dans `Assets/ChronoTrap/Resources/Levels/`, chargé dans l'ordre alphabétique.

```
title: Le relais
hint: Texte d'aide affiché en jeu.
turns: 8
roster: walker walker
exit: 1
map:
1..a...
.######
2.A...X
solution:
1: e e e
2: e . . e e e e e
```

| Carte | | Carte | |
|---|---|---|---|
| ` ` | vide | `a`-`e` | plaque |
| `#` | mur | `A`-`E` | porte (ouverte par les plaques de sa lettre) |
| `.` | sol | `*` | caisse |
| `O` | trou | `%` | bloc lourd |
| `X` | sortie | `^ v < >` | sentinelle (regard) |
| `1`-`4` | départ du personnage n | `@` | sentinelle erratique |

Solution : `.` attendre, `n e s w` déplacement, `N E S W` capacité. Personnages : `walker`,
`scout`, `colossus`, `clockmaker`. `seed:` fixe le RNG des sentinelles erratiques.

## Sprites

Générés par `python3 Tools/Art/generate_sprites.py Assets/ChronoTrap/Resources/Sprites` (Pillow).
