using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CyberSiege.EditorTools
{
    /// <summary>
    /// Import settings for the pixel art: Sprite, 16 PPU (UI sprites 50 PPU so one art pixel = 2 canvas units),
    /// point filtering, no compression, no mipmaps, feet/base pivots for characters and racks, 9-slice borders for panels.
    /// </summary>
    public static class TextureRules
    {
        public const string ArtRoot = "Assets/CyberSiege/Art/";

        public static bool IsManaged(string path) =>
            path.StartsWith(ArtRoot, StringComparison.Ordinal) &&
            path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
            Path.GetFileNameWithoutExtension(path) != "app_icon";

        public static void Describe(string path, out float ppu, out Vector2 pivot, out Vector4 border)
            => Describe(path, out ppu, out pivot, out border, out _);

        /// <summary>
        /// Brand/ and Vector/ hold rasterized vector art and UIDesign/ the design 9-slices: smooth (bilinear)
        /// filtering instead of pixel-art point filtering, because they are drawn at non-integer scales in the UI.
        /// </summary>
        public static void Describe(string path, out float ppu, out Vector2 pivot, out Vector4 border, out FilterMode filter)
        {
            string rel = path.Substring(ArtRoot.Length);
            string file = Path.GetFileNameWithoutExtension(path);
            ppu = 16f;
            pivot = new Vector2(0.5f, 0.5f);
            border = Vector4.zero;
            filter = FilterMode.Point;
            if (rel.StartsWith("Brand/", StringComparison.Ordinal) || rel.StartsWith("Vector/", StringComparison.Ordinal))
            {
                // Rasterized vector art (wordmark, stroke icons, brand shield): smooth scaling.
                ppu = 100f;
                filter = FilterMode.Bilinear;
            }
            else if (rel.StartsWith("UIDesign/", StringComparison.Ordinal))
            {
                // Design 9-slices are drawn for a 1920x1080 canvas; the game's canvas reference is 1280x720,
                // so 150 PPU keeps their corners at the intended on-screen size.
                ppu = 150f;
                filter = FilterMode.Bilinear;
                if (file.StartsWith("panel", StringComparison.Ordinal)) border = new Vector4(16, 16, 16, 16);
                else if (file.StartsWith("btn_", StringComparison.Ordinal)) border = new Vector4(12, 12, 12, 12);
                else if (file == "keycap") border = new Vector4(8, 10, 8, 8); // L, B, R, T
            }
            else if (rel.StartsWith("Characters/", StringComparison.Ordinal))
            {
                pivot = new Vector2(0.5f, 2f / 32f);
            }
            else if (rel.StartsWith("Servers/", StringComparison.Ordinal) || rel.StartsWith("Props/", StringComparison.Ordinal))
            {
                pivot = new Vector2(0.5f, 0f);
            }
            else if (rel.StartsWith("UI/", StringComparison.Ordinal))
            {
                ppu = 50f;
                if (file.StartsWith("ui_panel", StringComparison.Ordinal) || file.StartsWith("btn_", StringComparison.Ordinal) ||
                    file == "ui_card" || file == "toggle_box")
                    border = new Vector4(5, 5, 5, 5);
                else if (file == "bar_bg")
                    border = new Vector4(2, 2, 2, 2);
                else if (file == "keycap")
                    border = new Vector4(3, 4, 3, 3);
            }
        }

        /// <summary>Returns true if anything changed (caller re-imports).</summary>
        public static bool Apply(TextureImporter ti, string path)
        {
            Describe(path, out var ppu, out var pivot, out var border, out var filter);
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            bool changed = ti.textureType != TextureImporterType.Sprite
                           || ti.spriteImportMode != SpriteImportMode.Single
                           || !Mathf.Approximately(s.spritePixelsPerUnit, ppu)
                           || s.filterMode != filter
                           || s.mipmapEnabled
                           || s.wrapMode != TextureWrapMode.Clamp
                           || s.npotScale != TextureImporterNPOTScale.None
                           || s.spriteMeshType != SpriteMeshType.FullRect
                           || s.spriteAlignment != (int)SpriteAlignment.Custom
                           || s.spritePivot != pivot
                           || s.spriteBorder != border
                           || ti.textureCompression != TextureImporterCompression.Uncompressed;
            if (!changed) return false;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.ReadTextureSettings(s);
            s.spritePixelsPerUnit = ppu;
            s.filterMode = filter;
            s.mipmapEnabled = false;
            s.wrapMode = TextureWrapMode.Clamp;
            s.alphaIsTransparency = true;
            s.npotScale = TextureImporterNPOTScale.None;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteBorder = border;
            ti.SetTextureSettings(s);
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.filterMode = filter;
            return true;
        }
    }

    /// <summary>Applies the rules automatically the first time a new texture or audio file is imported.</summary>
    public class CyberSiegeAssetPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!TextureRules.IsManaged(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            if (ti.importSettingsMissing) TextureRules.Apply(ti, assetPath);
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/CyberSiege/Audio/", StringComparison.Ordinal)) return;
            var ai = (AudioImporter)assetImporter;
            if (!ai.importSettingsMissing) return;
            AudioRules.Apply(ai, assetPath);
        }
    }

    public static class AudioRules
    {
        public static bool Apply(AudioImporter ai, string path)
        {
            var s = ai.defaultSampleSettings;
            // Long loops (music and ambience) stream as Vorbis; short effects stay PCM in memory.
            bool stream = path.Contains("/Music/") || path.Contains("/Ambience/");
            var load = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            var format = stream ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            if (s.loadType == load && s.compressionFormat == format) return false;
            s.loadType = load;
            s.compressionFormat = format;
            s.quality = 0.75f;
            ai.defaultSampleSettings = s;
            return true;
        }
    }
}
