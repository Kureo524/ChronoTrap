# ChronoTrap

Puzzle isométrique au tour par tour : une équipe de personnages, programmés l'un après
l'autre dans la même tranche de temps. Règles détaillées : [docs/PLAN.md](docs/PLAN.md).

## Ouvrir le projet

- Unity **6000.3.23f1** (module Windows Build Support pour le build).
- Ouvrir le dossier dans Unity Hub, puis la scène `Assets/Scenes/Main.unity`.
- Si la scène manque : menu **ChronoTrap > Préparer le projet**.

## Contrôles

| Action | Souris | Clavier |
|---|---|---|
| Se déplacer | clic gauche sur une case verte | flèches / ZQSD / WASD |
| Capacité | clic droit sur une case bleue | Maj + direction |
| Attendre | — | Espace |
| Fin de boucle | — | Entrée |
| Annuler / rétablir | — | Ctrl+Z / Ctrl+Y |
| Refaire la boucle | — | R |

## Structure

```
Assets/ChronoTrap/
  Simulation/    logique du jeu, C# pur sans référence à Unity
  Presentation/  rendu isométrique, entrées, interface (UI Toolkit)
  Editor/        préparation de la scène, import des sprites, builds
  Tests/         tests NUnit
  Resources/     niveaux (.txt), sprites, UI (UXML/USS)
Tools/
  SimTests/      exécute les tests hors Unity
  Art/           script de génération des sprites
```

## Tests

Dans Unity : Window > General > Test Runner > EditMode.

Sans Unity :

```
dotnet test Tools/SimTests
```

## Build

Menu **ChronoTrap > Build Windows**, ou en ligne de commande :

```
Unity -batchmode -projectPath . -executeMethod ChronoTrap.EditorTools.ProjectTools.BuildWindows -quit
```

Le build est produit dans `Builds/Windows/`.

## Niveaux

Fichiers texte dans `Assets/ChronoTrap/Resources/Levels/`. Le format est décrit en tête de
`Simulation/Level/LevelParser.cs`. Chaque niveau contient une solution de référence que les
tests rejouent.

## Sprites

Générés par `python3 Tools/Art/generate_sprites.py Assets/ChronoTrap/Resources/Sprites` (Pillow).
