#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace JungleQuest.EditorTools
{
    public class AndroidTextureOptimizer : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            TextureImporter importer = (TextureImporter)assetImporter;
            if (importer == null) return;

            bool isNormal = path.IndexOf("_Normal.", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isUiIcon = path.StartsWith("Assets/UI/Icons/", System.StringComparison.OrdinalIgnoreCase);
            bool isSky = path.StartsWith("Assets/Textures/Sky/", System.StringComparison.OrdinalIgnoreCase);
            bool isChar = path.StartsWith("Assets/Textures/Character/", System.StringComparison.OrdinalIgnoreCase);
            bool isEnv = path.StartsWith("Assets/Textures/Environment/", System.StringComparison.OrdinalIgnoreCase);

            if (!isNormal && !isUiIcon && !isSky && !isChar && !isEnv) return;

            importer.isReadable = false;

            if (isUiIcon)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 256;
                ApplyAndroidOverride(importer, 256, TextureImporterFormat.ASTC_4x4);
                return;
            }

            if (isSky)
            {
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                ApplyAndroidOverride(importer, 1024, TextureImporterFormat.ASTC_6x6);
                return;
            }

            if (isNormal)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = isChar ? 256 : 512;
                ApplyAndroidOverride(importer, isChar ? 256 : 512, TextureImporterFormat.ASTC_6x6);
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = path.IndexOf("Leaf", System.StringComparison.OrdinalIgnoreCase) >= 0
                                           || path.IndexOf("GrassBlade", System.StringComparison.OrdinalIgnoreCase) >= 0
                                           || path.IndexOf("SoftParticle", System.StringComparison.OrdinalIgnoreCase) >= 0;
            int maxSz = isChar ? 256 : 512;
            importer.maxTextureSize = maxSz;
            ApplyAndroidOverride(importer, maxSz, TextureImporterFormat.ASTC_6x6);
        }

        private void ApplyAndroidOverride(TextureImporter importer, int maxSize, TextureImporterFormat format)
        {
            TextureImporterPlatformSettings android = new TextureImporterPlatformSettings();
            android.name = "Android";
            android.overridden = true;
            android.maxTextureSize = maxSize;
            android.format = format;
            android.compressionQuality = 50;
            importer.SetPlatformTextureSettings(android);
        }

        private void OnPreprocessModel()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase)) return;

            ModelImporter mi = (ModelImporter)assetImporter;
            if (mi == null) return;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
        }

        private void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            AudioImporter ai = (AudioImporter)assetImporter;
            if (ai == null) return;

            AudioImporterSampleSettings settings = ai.defaultSampleSettings;
            if (path.StartsWith("Assets/Audio/Ambience/", System.StringComparison.OrdinalIgnoreCase))
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
                ai.defaultSampleSettings = settings;
            }
            else if (path.StartsWith("Assets/Audio/SFX/", System.StringComparison.OrdinalIgnoreCase))
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                ai.defaultSampleSettings = settings;
            }
        }
    }
}
#endif
