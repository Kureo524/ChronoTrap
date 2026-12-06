using ChronoTrap.Sim;
using UnityEngine;

namespace ChronoTrap.Presentation
{
    // Projection isométrique 2:1. Une case = losange de 1 x 0,5 unité.
    // Nord (y-1) part vers le haut-droite de l'écran, Est (x+1) vers le bas-droite.
    public static class IsoGrid
    {
        public static Vector3 ToWorld(float x, float y) => new Vector3((x - y) * 0.5f, -(x + y) * 0.25f, 0f);
        public static Vector3 ToWorld(Cell c) => ToWorld(c.X, c.Y);

        public static Cell ToCell(Vector2 world)
        {
            float x = world.x - 2f * world.y;
            float y = -world.x - 2f * world.y;
            return new Cell(Mathf.RoundToInt(x), Mathf.RoundToInt(y));
        }

        // Ordre d'affichage : ce qui est plus bas à l'écran (x + y plus grand) passe devant.
        public static int Order(float x, float y, int sub) => Mathf.RoundToInt((x + y) * 10f) + sub;
    }

    public static class Palette
    {
        public static readonly Color Background = new Color32(20, 18, 31, 255);
        public static readonly Color Move = new Color32(120, 230, 160, 255);
        public static readonly Color Ability = new Color32(110, 200, 255, 255);
        public static readonly Color Blocked = new Color32(255, 159, 67, 255);
        public static readonly Color Sight = new Color32(255, 77, 94, 255);

        public static Color Character(CharacterType t)
        {
            switch (t)
            {
                case CharacterType.Scout: return new Color32(242, 193, 78, 255);
                case CharacterType.Colossus: return new Color32(224, 96, 79, 255);
                case CharacterType.Clockmaker: return new Color32(167, 124, 242, 255);
                default: return new Color32(79, 216, 200, 255);
            }
        }

        public static Color Group(char group)
        {
            switch (group)
            {
                case 'b': return new Color32(110, 198, 255, 255);
                case 'c': return new Color32(185, 242, 107, 255);
                case 'd': return new Color32(255, 111, 181, 255);
                case 'e': return new Color32(255, 240, 107, 255);
                default: return new Color32(255, 179, 71, 255);
            }
        }
    }

    public static class CharacterInfo
    {
        public static string Name(CharacterType t)
        {
            switch (t)
            {
                case CharacterType.Scout: return "Éclaireur";
                case CharacterType.Colossus: return "Colosse";
                case CharacterType.Clockmaker: return "Horloger";
                default: return "Voyageur";
            }
        }

        public static string Description(CharacterType t)
        {
            switch (t)
            {
                case CharacterType.Scout: return "Capacité : bond de deux cases en ligne droite, par-dessus un trou. Ne pousse rien.";
                case CharacterType.Colossus: return "Pousse les caisses et les blocs lourds.";
                case CharacterType.Clockmaker: return "Capacité : fige une porte adjacente dans son état actuel pendant 3 tours. Ne pousse rien.";
                default: return "Pousse les caisses légères.";
            }
        }

        public static string SpriteName(CharacterType t)
        {
            switch (t)
            {
                case CharacterType.Scout: return "scout";
                case CharacterType.Colossus: return "colossus";
                case CharacterType.Clockmaker: return "clockmaker";
                default: return "walker";
            }
        }

        public static bool HasAbility(CharacterType t) => t == CharacterType.Scout || t == CharacterType.Clockmaker;
    }

    public static class Sprites
    {
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> Cache =
            new System.Collections.Generic.Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (!Cache.TryGetValue(name, out Sprite s))
            {
                s = Resources.Load<Sprite>("Sprites/" + name);
                if (s == null) Debug.LogError("Sprite manquant : " + name);
                Cache[name] = s;
            }
            return s;
        }

        public static Sprite Action(CharAction a)
        {
            if (a.Kind == ActionKind.Wait) return Get("icon_wait");
            string dir = "nesw".Substring((int)a.Dir, 1);
            return Get((a.Kind == ActionKind.Move ? "icon_move_" : "icon_ability_") + dir);
        }
    }
}
