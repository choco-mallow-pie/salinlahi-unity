using UnityEditor;
using UnityEngine;

namespace Salinlahi.EditorTools
{
    /// Import rules so assets arrive production-ready without hand-tuning each file.
    public class SalinlahiImport : AssetPostprocessor
    {
        const string Root = "Assets/_Salinlahi/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.importBlendShapes = false;
            mi.isReadable = assetPath.Contains("Arms") || assetPath.Contains("FortSantiago") || assetPath.Contains("Berlin") || assetPath.Contains("HongKong");
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.addCollider = false;
            mi.generateSecondaryUV = false;
            bool rig = assetPath.Contains("Arms");
            mi.animationType = rig ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            mi.importAnimation = false;
            mi.optimizeGameObjects = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ti = (TextureImporter)assetImporter;
            string p = assetPath.ToLowerInvariant();
            ti.mipmapEnabled = !p.Contains("/ui/");
            ti.anisoLevel = 8;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.maxTextureSize = 2048;
            if (p.Contains("_normal") || p.Contains("_nor_gl") || p.EndsWith("_n.png"))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
            }
            else if (p.Contains("_ms.") || p.Contains("_rough") || p.Contains("_ao.") || p.Contains("_mask") || p.Contains("_height"))
            {
                ti.sRGBTexture = false;
            }
            if (p.Contains("/ui/") || p.Contains("/fonts/"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
            }
            if (p.Contains("/props/") || p.Contains("/generated/"))
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = p.Contains("tile") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            }
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            string p = assetPath.ToLowerInvariant();
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            if (p.Contains("/voice/")) { s.loadType = AudioClipLoadType.CompressedInMemory; s.quality = 0.75f; ai.forceToMono = true; }
            else if (p.Contains("/ambience/") || p.Contains("/music/")) { s.loadType = AudioClipLoadType.Streaming; s.quality = 0.6f; ai.forceToMono = false; }
            else { s.loadType = AudioClipLoadType.DecompressOnLoad; s.quality = 0.7f; ai.forceToMono = true; }
            s.preloadAudioData = !p.Contains("/music/");
            ai.loadInBackground = p.Contains("/music/") || p.Contains("/ambience/");
            ai.defaultSampleSettings = s;
        }
    }
}
