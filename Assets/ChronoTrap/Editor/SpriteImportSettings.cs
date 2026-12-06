using System.IO;
using UnityEditor;
using UnityEngine;

namespace ChronoTrap.EditorTools
{
    // Réglages d'import des sprites générés par Tools/Art/generate_sprites.py.
    // Sprites du plateau : 128 px = 1 unité, pivot au centre de la case (44 px du bas).
    // Icônes : pivot centré.
    public class SpriteImportSettings : AssetPostprocessor
    {
        private const string Folder = "Assets/ChronoTrap/Resources/Sprites/";
        private const float PivotFromBottom = 44f;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 128;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = assetPath.Contains("/icon_")
                ? new Vector2(0.5f, 0.5f)
                : new Vector2(0.5f, PivotFromBottom / PngHeight(assetPath));
            importer.SetTextureSettings(settings);
        }

        // Hauteur lue dans l'en-tête IHDR du PNG (octets 20 à 23, big-endian).
        private static int PngHeight(string path)
        {
            byte[] header = new byte[24];
            using (FileStream f = File.OpenRead(path)) f.Read(header, 0, 24);
            return (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
        }
    }
}
