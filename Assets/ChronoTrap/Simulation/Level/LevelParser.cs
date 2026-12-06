using System;
using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    // Format texte des niveaux :
    //
    //   title: Nom du niveau
    //   hint: Indice affiché au joueur
    //   turns: 8
    //   roster: walker scout
    //   exit: 1              (personnages requis sur une sortie)
    //   seed: 3              (optionnel, RNG des sentinelles erratiques)
    //   map:
    //   #######
    //   #1.a.A.X#
    //   solution:
    //   1: e e .
    //   2: n N
    //
    // Légende : ' ' vide, '#' mur, '.' sol, 'O' trou, 'X' sortie, '1'-'4' départs,
    // 'a'-'e' plaques, 'A'-'E' portes, '*' caisse, '%' bloc lourd,
    // '^' 'v' '<' '>' sentinelle (regard), '@' sentinelle erratique.
    public static class LevelParser
    {
        public static LevelDef Parse(string id, string text)
        {
            var level = new LevelDef { Id = id };
            var mapLines = new List<string>();
            var solutionLines = new List<string>();
            string section = "";

            foreach (string raw in text.Replace("\r", "").Split('\n'))
            {
                string line = raw.TrimEnd();
                if (section == "map" && line.Length > 0 && !line.Contains(":"))
                {
                    mapLines.Add(line);
                    continue;
                }
                if (line.Trim().Length == 0 || line.TrimStart().StartsWith(";")) continue;

                int colon = line.IndexOf(':');
                if (colon < 0)
                {
                    if (section == "solution") throw new FormatException(id + " : ligne de solution invalide : " + line);
                    throw new FormatException(id + " : ligne inattendue : " + line);
                }

                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();

                if (section == "solution" && key.Length > 0 && char.IsDigit(key[0]))
                {
                    solutionLines.Add(value);
                    continue;
                }

                switch (key)
                {
                    case "title": level.Title = value; break;
                    case "hint": level.Hint = value; break;
                    case "turns": level.MaxTurns = int.Parse(value); break;
                    case "exit": level.ExitGoal = int.Parse(value); break;
                    case "seed": level.Seed = ulong.Parse(value); break;
                    case "roster":
                        foreach (string name in Split(value)) level.Roster.Add(ParseCharacter(name));
                        break;
                    case "map": section = "map"; break;
                    case "solution": section = "solution"; break;
                    default: throw new FormatException(id + " : clé inconnue : " + key);
                }
            }

            ReadMap(level, mapLines);

            foreach (string line in solutionLines)
            {
                var loop = new List<CharAction>();
                foreach (string token in Split(line)) loop.Add(CharAction.Parse(token));
                level.Solution.Add(loop);
            }

            Validate(level);
            return level;
        }

        private static string[] Split(string s) => s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        private static CharacterType ParseCharacter(string name)
        {
            switch (name.ToLowerInvariant())
            {
                case "walker": return CharacterType.Walker;
                case "scout": return CharacterType.Scout;
                case "colossus": return CharacterType.Colossus;
                case "clockmaker": return CharacterType.Clockmaker;
                default: throw new FormatException("Personnage inconnu : " + name);
            }
        }

        private static void ReadMap(LevelDef level, List<string> lines)
        {
            level.Height = lines.Count;
            level.Width = 0;
            foreach (string l in lines) level.Width = Math.Max(level.Width, l.Length);
            level.Tiles = new TileType[level.Width * level.Height];

            var spawns = new Cell?[4];
            for (int y = 0; y < lines.Count; y++)
            {
                for (int x = 0; x < lines[y].Length; x++)
                {
                    char c = lines[y][x];
                    var cell = new Cell(x, y);
                    TileType tile = TileType.Floor;
                    switch (c)
                    {
                        case ' ': tile = TileType.Void; break;
                        case '#': tile = TileType.Wall; break;
                        case '.': break;
                        case 'O': tile = TileType.Pit; level.Pits.Add(cell); break;
                        case 'X': tile = TileType.Exit; break;
                        case '*': level.Crates.Add(new CrateDef { Cell = cell, Heavy = false }); break;
                        case '%': level.Crates.Add(new CrateDef { Cell = cell, Heavy = true }); break;
                        case '^': level.Sentinels.Add(new SentinelDef { Cell = cell, Facing = Dir.North }); break;
                        case '>': level.Sentinels.Add(new SentinelDef { Cell = cell, Facing = Dir.East }); break;
                        case 'v': level.Sentinels.Add(new SentinelDef { Cell = cell, Facing = Dir.South }); break;
                        case '<': level.Sentinels.Add(new SentinelDef { Cell = cell, Facing = Dir.West }); break;
                        case '@': level.Sentinels.Add(new SentinelDef { Cell = cell, Facing = Dir.South, Erratic = true }); break;
                        default:
                            if (c >= '1' && c <= '4') spawns[c - '1'] = cell;
                            else if (c >= 'a' && c <= 'e') level.Plates.Add(new PlateDef { Cell = cell, Group = c });
                            else if (c >= 'A' && c <= 'E') level.Doors.Add(new DoorDef { Cell = cell, Group = char.ToLowerInvariant(c) });
                            else throw new FormatException(level.Id + " : caractère de carte inconnu '" + c + "'");
                            break;
                    }
                    level.Tiles[y * level.Width + x] = tile;
                }
            }

            for (int i = 0; i < level.Roster.Count; i++)
            {
                if (spawns[i] == null) throw new FormatException(level.Id + " : départ " + (i + 1) + " manquant");
                level.Spawns.Add(spawns[i].Value);
            }
        }

        private static void Validate(LevelDef level)
        {
            if (level.MaxTurns <= 0) throw new FormatException(level.Id + " : turns manquant");
            if (level.Roster.Count == 0) throw new FormatException(level.Id + " : roster vide");
            foreach (DoorDef door in level.Doors)
            {
                bool hasPlate = false;
                foreach (PlateDef p in level.Plates) hasPlate |= p.Group == door.Group;
                if (!hasPlate) throw new FormatException(level.Id + " : porte " + door.Group + " sans plaque");
            }
        }
    }
}
