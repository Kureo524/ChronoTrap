using ChronoTrap.Sim;
using UnityEngine;

namespace ChronoTrap.Presentation
{
    /// <summary>Conversions Sim -> Unity. Sens unique : aucune valeur Unity ne repart vers la simulation.</summary>
    public static class PresentationUtil
    {
        public static Vector2 ToVector2(this FixVec2 v) => new Vector2(v.X.ToFloat(), v.Y.ToFloat());

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }

    /// <summary>Sprites générés par code : le prototype n'a besoin d'aucun asset importé.</summary>
    public static class PrimitiveSprites
    {
        private static Sprite _circle, _square, _ring;

        public static Sprite Circle => _circle != null ? _circle : (_circle = MakeCircle(64, 0f));
        public static Sprite Ring => _ring != null ? _ring : (_ring = MakeCircle(64, 0.82f));
        public static Sprite Square
        {
            get
            {
                if (_square != null) return _square;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var px = new Color32[16];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                tex.Apply();
                _square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
                return _square;
            }
        }

        /// <summary>Disque (ou anneau si innerRatio > 0) de diamètre 1 unité, bords antialiasés.</summary>
        private static Sprite MakeCircle(int size, float innerRatio)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float r = size / 2f, inner = r * innerRatio;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d);
                    if (innerRatio > 0f) a *= Mathf.Clamp01(d - inner);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
