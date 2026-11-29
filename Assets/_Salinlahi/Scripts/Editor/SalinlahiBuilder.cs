using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Salinlahi.Core;
using Salinlahi.Hands;
using Salinlahi.Interaction;
using Salinlahi.Player;
using Salinlahi.Rooms;
using Salinlahi.Transitions;
using Salinlahi.Audio;
using Salinlahi.UI;

namespace Salinlahi.EditorTools
{
    /// One-click production setup. Menu: Salinlahi/…  Each step is idempotent and can be re-run.
    public static class SalinlahiBuilder
    {
        public const string R = "Assets/_Salinlahi/";
        const string Models = R + "Art/Models/";
        const string MatDir = R + "Art/Materials/";
        const string TexMat = R + "Art/Textures/Materials/";
        const string TexProps = R + "Art/Textures/Props/";
        const string SceneDir = R + "Scenes/";
        const string SettingsDir = R + "Settings/";
        public static readonly Vector3 BerlinOffset = new Vector3(100, 0, 0), HongKongOffset = new Vector3(200, 0, 0);

        [MenuItem("Salinlahi/Build Everything", priority = 0)]
        public static void BuildEverything()
        {
            SetupProject();
            SetupRendering();
            CreateMaterials();
            RemapModelMaterials();
            BuildAllScenes();
            Debug.Log("[Salinlahi] Build Everything complete.");
        }

        // ================================================================== project
        [MenuItem("Salinlahi/1 Setup Project")]
        public static void SetupProject()
        {
            PlayerSettings.companyName = "Team Choco Mallow Pie";
            PlayerSettings.productName = "SALINLAHI";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.bundleVersion = "0.9.0";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "ph.edu.usls.salinlahi");
            // Input System + legacy (both) — the game uses only the Input System
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps != null)
            {
                var so = new SerializedObject(ps);
                var p = so.FindProperty("activeInputHandler");
                if (p != null && p.intValue != 2) { p.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); Debug.Log("[Salinlahi] Active input handling set to Both (restart may be requested)."); }
            }
            EditorSettings.enterPlayModeOptionsEnabled = false;
            foreach (var d in new[] { MatDir, SceneDir, SettingsDir, R + "Resources/Audio", R + "Builds" }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
        }

        // ================================================================== rendering
        [MenuItem("Salinlahi/2 Setup Rendering (URP)")]
        public static void SetupRendering()
        {
            Directory.CreateDirectory(SettingsDir);
            var renderer = LoadOrCreate<UniversalRendererData>(SettingsDir + "Salinlahi_Renderer.asset");
            renderer.renderingMode = RenderingMode.Forward;
            renderer.depthPrimingMode = DepthPrimingMode.Disabled;
            AddSSAO(renderer);
            EditorUtility.SetDirty(renderer);

            UniversalRenderPipelineAsset Make(string name, int shadowAtlas, int addRes, float renderScale, bool ssaoHigh, int msaa)
            {
                string path = SettingsDir + name + ".asset";
                var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (!a)
                {
                    a = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(a, path);
                }
                var so = new SerializedObject(a);
                void Set(string prop, Action<SerializedProperty> f) { var p = so.FindProperty(prop); if (p != null) f(p); }
                Set("m_SupportsHDR", p => p.boolValue = true);
                Set("m_RequireDepthTexture", p => p.boolValue = true);
                Set("m_RequireOpaqueTexture", p => p.boolValue = false);
                Set("m_MSAA", p => p.intValue = msaa);
                Set("m_RenderScale", p => p.floatValue = renderScale);
                Set("m_MainLightRenderingMode", p => p.intValue = 1);
                Set("m_MainLightShadowsSupported", p => p.boolValue = true);
                Set("m_AdditionalLightsRenderingMode", p => p.intValue = 1);
                Set("m_AdditionalLightsPerObjectLimit", p => p.intValue = 8);
                Set("m_AdditionalLightShadowsSupported", p => p.boolValue = true);
                Set("m_AdditionalLightsShadowmapResolution", p => p.intValue = shadowAtlas);
                Set("m_AdditionalLightsShadowResolutionTierLow", p => p.intValue = addRes / 4);
                Set("m_AdditionalLightsShadowResolutionTierMedium", p => p.intValue = addRes / 2);
                Set("m_AdditionalLightsShadowResolutionTierHigh", p => p.intValue = addRes);
                Set("m_ShadowDistance", p => p.floatValue = 14f);
                Set("m_ShadowCascadeCount", p => p.intValue = 2);
                Set("m_SoftShadowsSupported", p => p.boolValue = true);
                Set("m_SoftShadowQuality", p => p.intValue = ssaoHigh ? 3 : 2);
                Set("m_UseSRPBatcher", p => p.boolValue = true);
                Set("m_SupportsDynamicBatching", p => p.boolValue = false);
                Set("m_ReflectionProbeBlending", p => p.boolValue = true);
                Set("m_ReflectionProbeBoxProjection", p => p.boolValue = true);
                Set("m_ColorGradingMode", p => p.intValue = 1); // HDR grading
                Set("m_ColorGradingLutSize", p => p.intValue = 32);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
                return a;
            }
            var low = Make("Salinlahi_URP_Performance", 2048, 512, 0.85f, false, 1);
            var mid = Make("Salinlahi_URP_Balanced", 4096, 1024, 1f, false, 2);
            var high = Make("Salinlahi_URP_Cinematic", 8192, 2048, 1f, true, 4);
            GraphicsSettings.defaultRenderPipeline = mid;
            // three quality levels
            var qs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
            if (qs != null)
            {
                var so = new SerializedObject(qs);
                var arr = so.FindProperty("m_QualitySettings");
                while (arr.arraySize > 3) arr.DeleteArrayElementAtIndex(arr.arraySize - 1);
                while (arr.arraySize < 3) arr.InsertArrayElementAtIndex(arr.arraySize - 1);
                string[] names = { "Performance", "Balanced", "Cinematic" };
                var assets = new RenderPipelineAsset[] { low, mid, high };
                for (int i = 0; i < 3; i++)
                {
                    var e = arr.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("name").stringValue = names[i];
                    var rp = e.FindPropertyRelative("customRenderPipeline");
                    if (rp != null) rp.objectReferenceValue = assets[i];
                    var vs = e.FindPropertyRelative("vSyncCount"); if (vs != null) vs.intValue = 1;
                    var af = e.FindPropertyRelative("anisotropicTextures"); if (af != null) af.intValue = 2;
                    var lod = e.FindPropertyRelative("lodBias"); if (lod != null) lod.floatValue = 1.5f + i * 0.5f;
                    var rt = e.FindPropertyRelative("realtimeReflectionProbes"); if (rt != null) rt.boolValue = true;
                }
                var cur = so.FindProperty("m_CurrentQuality"); if (cur != null) cur.intValue = 1;
                var pdef = so.FindProperty("m_PerPlatformDefaultQuality");
                if (pdef != null)
                    for (int i = 0; i < pdef.arraySize; i++) pdef.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
        }

        static void AddSSAO(UniversalRendererData data)
        {
            if (data.rendererFeatures.Any(f => f && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))) return;
            var t = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (t == null) { Debug.LogWarning("[Salinlahi] SSAO feature type not found"); return; }
            var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t);
            f.name = "SSAO";
            AssetDatabase.AddObjectToAsset(f, data);
            var so = new SerializedObject(f);
            var s = so.FindProperty("m_Settings");
            if (s != null)
            {
                void Set(string n, Action<SerializedProperty> a) { var p = s.FindPropertyRelative(n); if (p != null) a(p); }
                Set("Intensity", p => p.floatValue = 0.9f);
                Set("Radius", p => p.floatValue = 0.12f);
                Set("DirectLightingStrength", p => p.floatValue = 0.15f);
                Set("Samples", p => p.intValue = 1);
                Set("AfterOpaque", p => p.boolValue = false);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var dso = new SerializedObject(data);
            var feats = dso.FindProperty("m_RendererFeatures");
            var map = dso.FindProperty("m_RendererFeatureMap");
            feats.InsertArrayElementAtIndex(feats.arraySize);
            feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = f;
            if (map != null)
            {
                map.InsertArrayElementAtIndex(map.arraySize);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long lid);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = lid;
            }
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        // ================================================================== materials
        public class MatSpec
        {
            public string name, tex;          // tex: Materials/<tex>_albedo|_normal|_ms
            public string propTex;            // Props/<propTex>.png (paper, labels)
            public Color tint = Color.white;
            public float metal, smooth = 0.35f, bump = 1f, alpha = 1f;
            public Vector2 tile = Vector2.one;
            public bool transparent, unlit, emissive, doubleSided, additive;
            public Color emission = Color.black;
            public string shader;
            public float alphaClip = -1;
        }

        public static List<MatSpec> Specs()
        {
            var L = new List<MatSpec>();
            MatSpec M(string n, string tex = null, float smooth = 0.35f, float metal = 0, float tile = 1f)
            { var s = new MatSpec { name = n, tex = tex, smooth = smooth, metal = metal, tile = new Vector2(tile, tile) }; L.Add(s); return s; }
            MatSpec P(string n, string prop, float smooth = 0.25f)
            { var s = new MatSpec { name = n, propTex = prop, smooth = smooth, tint = new Color(0.88f, 0.85f, 0.79f) }; L.Add(s); return s; }   // paper is never pure white
            // ---- Fort Santiago
            M("M_FS_Plaster", "lime_plaster", 0.2f, 0, 0.5f).tint = new Color(0.86f, 0.80f, 0.70f);
            { var st = M("M_FS_Stone", "fort_stone", 0.22f, 0, 0.9f); st.tint = new Color(0.62f, 0.57f, 0.50f); st.bump = 1.6f; }
            M("M_FS_Mortar", "mortar", 0.1f, 0, 1f).tint = new Color(0.55f, 0.52f, 0.47f);
            M("M_FS_FloorPlank", "worn_planks", 0.32f, 0, 0.6f);
            M("M_FS_Beam", "dark_wood", 0.28f, 0, 0.8f).tint = new Color(0.55f, 0.45f, 0.38f);
            M("M_FS_Ceiling", "lime_plaster", 0.18f, 0, 0.4f).tint = new Color(0.62f, 0.58f, 0.52f);
            M("M_FS_TableWood", "table_wood", 0.42f, 0, 1.4f);
            M("M_FS_DoorWood", "dark_wood", 0.3f, 0, 0.8f);
            M("M_Iron", "iron", 0.35f, 0.85f, 3f).tint = new Color(0.30f, 0.29f, 0.28f);
            M("M_Brass", "brass", 0.5f, 1f, 4f).tint = new Color(0.66f, 0.50f, 0.29f);
            M("M_StoveVent", null, 0.2f, 0.6f).tint = new Color(0.05f, 0.04f, 0.03f);
            M("M_Tin", "tin", 0.55f, 1f, 4f).tint = new Color(0.78f, 0.78f, 0.76f);
            M("M_Steel", null, 0.7f, 1f).tint = new Color(0.48f, 0.48f, 0.5f);
            M("M_PenWood", "dark_wood", 0.55f, 0, 6f).tint = new Color(0.45f, 0.30f, 0.20f);
            var glass = M("M_Glass", null, 0.95f); glass.transparent = true; glass.alpha = 0.16f; glass.tint = new Color(0.95f, 0.93f, 0.88f);
            var inkg = M("M_InkGlass", null, 0.92f); inkg.transparent = true; inkg.alpha = 0.55f; inkg.tint = new Color(0.10f, 0.13f, 0.11f);
            M("M_Ink", null, 0.9f).tint = new Color(0.01f, 0.012f, 0.02f);
            M("M_Wick", null, 0.1f).tint = new Color(0.12f, 0.10f, 0.08f);
            M("M_Canvas", "canvas", 0.12f, 0, 2f).tint = new Color(0.62f, 0.58f, 0.50f);
            M("M_Blanket", "wool", 0.08f, 0, 2f).tint = new Color(0.30f, 0.20f, 0.16f);
            P("M_FS_PageFront", "page_reverse_open");
            P("M_FS_PageFront_Complete", "page_reverse_complete");
            P("M_FS_PageBack", "page_obverse");
            P("M_FS_PageFolded", "page_folded");
            P("M_PaperEdge", "paper_edge");
            P("M_ProofFront", "proof_front");
            P("M_ProofFront_Marked", "proof_front_marked");
            P("M_ProofBack", "proof_back");
            P("M_EnvelopeBack", "envelope_back");
            P("M_EnvelopeFront", "envelope_front");
            M("M_Wax", "wax", 0.55f, 0, 30f).tint = new Color(0.55f, 0.05f, 0.04f);
            M("M_NotebookCover", "cloth", 0.15f, 0, 6f).tint = new Color(0.32f, 0.12f, 0.10f);
            P("M_NotebookPages", "pages_edge");
            P("M_NotebookLeaf", "record_blank");
            P("M_RecordPage", "record_en_0");
            M("M_Tape", "linen", 0.1f, 0, 10f).tint = new Color(0.80f, 0.74f, 0.62f);
            var sky = new MatSpec { name = "M_FS_Sky", propTex = "fort_sky", unlit = true, emissive = true, emission = new Color(3.2f, 2.8f, 2.3f) }; L.Add(sky);
            for (int i = 0; i < 3; i++) { var f = new MatSpec { name = $"M_FamilySilhouette{i}", propTex = $"family_{i}", unlit = true, transparent = true, tint = new Color(0.02f, 0.018f, 0.016f) }; L.Add(f); }
            var ink = new MatSpec { name = "M_LastLineInk", propTex = "page_lastline", transparent = true, smooth = 0.3f, tint = Color.white }; L.Add(ink);
            var flame = new MatSpec { name = "M_Flame", shader = "Salinlahi/Flame", transparent = true, additive = true }; L.Add(flame);
            // the chimney sits centimetres from the lamp light, so a lit glass would blow out: keep it unlit and faint
            var lampGlass = new MatSpec { name = "M_LampGlass", unlit = true, transparent = true, alpha = 0.10f, tint = new Color(1f, 0.86f, 0.62f) }; L.Add(lampGlass);
            var shaft = new MatSpec { name = "M_LightShaft", shader = "Salinlahi/LightShaft", transparent = true, additive = true }; L.Add(shaft);
            var ring = new MatSpec { name = "M_PaleRing", propTex = "pale_ring", transparent = true, smooth = 0.2f }; L.Add(ring);
            // ---- hands
            M("M_Skin", "skin", 0.38f, 0, 9f).tint = new Color(0.60f, 0.43f, 0.32f);
            M("M_SkinRelative", "skin", 0.36f, 0, 9f).tint = new Color(0.62f, 0.45f, 0.34f);
            M("M_Nail", null, 0.6f).tint = new Color(0.78f, 0.62f, 0.56f);
            M("M_CoatSleeve", "wool", 0.12f, 0, 5f).tint = new Color(0.08f, 0.075f, 0.07f);
            M("M_ShirtCuff", "linen", 0.15f, 0, 8f).tint = new Color(0.90f, 0.88f, 0.82f);
            M("M_RelativeSleeve", "cloth", 0.15f, 0, 6f).tint = new Color(0.16f, 0.11f, 0.12f);
            // ---- Berlin
            M("M_BER_Wallpaper", "wallpaper", 0.15f, 0, 1.6f);
            M("M_BER_Wainscot", "painted_wood", 0.35f, 0, 1f).tint = new Color(0.36f, 0.38f, 0.36f);
            M("M_BER_Floor", "worn_planks", 0.3f, 0, 0.7f).tint = new Color(0.72f, 0.66f, 0.60f);
            M("M_BER_Ceiling", "lime_plaster", 0.15f, 0, 0.5f).tint = new Color(0.78f, 0.78f, 0.76f);
            M("M_BER_Trim", "painted_wood", 0.4f, 0, 1f).tint = new Color(0.82f, 0.80f, 0.74f);
            M("M_WindowPaint", "painted_wood", 0.45f, 0, 2f).tint = new Color(0.86f, 0.85f, 0.80f);
            var frost = new MatSpec { name = "M_BER_Frost", propTex = "frost_glass", transparent = true, smooth = 0.85f, tint = Color.white }; L.Add(frost);
            var bo = new MatSpec { name = "M_BER_Outside", propTex = "berlin_outside", unlit = true, emissive = true, emission = new Color(1.25f, 1.32f, 1.45f) }; L.Add(bo);
            M("M_BER_DeskWood", "table_wood", 0.45f, 0, 1.2f).tint = new Color(0.62f, 0.46f, 0.36f);
            M("M_BER_Leather", "leather", 0.16f, 0, 1.4f).tint = new Color(0.20f, 0.34f, 0.24f);
            M("M_BER_ChairWood", "dark_wood", 0.4f, 0, 2f);
            M("M_BER_DoorPaint", "painted_wood", 0.35f, 0, 1f).tint = new Color(0.40f, 0.36f, 0.30f);
            P("M_BER_ManuscriptTop", "manuscript_top");
            P("M_BER_PaperSide", "paper_edge");
            P("M_BER_TopSheet", "manuscript_page");
            P("M_PaperBack", "paper_back");
            P("M_BER_LoanSlip", "loan_slip");
            M("M_BER_Ribbon", "cloth", 0.3f, 0, 20f).tint = new Color(0.45f, 0.06f, 0.08f);
            M("M_BER_TrayWood", "table_wood", 0.4f, 0, 2.5f).tint = new Color(0.78f, 0.62f, 0.46f);
            P("M_BER_TrayLabel", "tray_label");
            M("M_Ceramic", null, 0.82f).tint = new Color(0.90f, 0.89f, 0.85f);
            M("M_Bread", "bread", 0.2f, 0, 8f).tint = new Color(0.58f, 0.38f, 0.20f);
            M("M_BER_Glove", "leather", 0.3f, 0, 6f).tint = new Color(0.36f, 0.25f, 0.17f);
            M("M_BER_Felt", "wool", 0.1f, 0, 6f).tint = new Color(0.09f, 0.085f, 0.08f);
            M("M_BER_HatBand", "cloth", 0.35f, 0, 10f).tint = new Color(0.05f, 0.05f, 0.05f);
            // ---- Hong Kong
            M("M_HK_Whitewash", "whitewash", 0.12f, 0, 0.6f).tint = new Color(0.92f, 0.93f, 0.89f);
            M("M_HK_Dado", "painted_wood", 0.4f, 0, 1f).tint = new Color(0.30f, 0.38f, 0.34f);
            M("M_HK_Floor", "dark_planks", 0.4f, 0, 0.7f);
            M("M_HK_Ceiling", "whitewash", 0.1f, 0, 0.4f);
            M("M_HK_Trim", "painted_wood", 0.4f, 0, 1f).tint = new Color(0.86f, 0.86f, 0.82f);
            M("M_HK_ShutterPaint", "painted_wood", 0.35f, 0, 2f).tint = new Color(0.30f, 0.42f, 0.36f);
            var ho = new MatSpec { name = "M_HK_Outside", propTex = "hk_outside", unlit = true, emissive = true, emission = new Color(1.35f, 1.45f, 1.40f) }; L.Add(ho);
            M("M_HK_DoorWood", "dark_wood", 0.45f, 0, 1f);
            var fg = new MatSpec { name = "M_HK_FrostedGlass", propTex = "frosted_glass", transparent = true, smooth = 0.6f, tint = new Color(0.92f, 0.94f, 0.92f) }; L.Add(fg);
            var ps = new MatSpec { name = "M_HK_PatientSeated", propTex = "patient_seated", unlit = true, transparent = true, tint = new Color(0.06f, 0.07f, 0.065f, 0.85f) }; L.Add(ps);
            var pst = new MatSpec { name = "M_HK_PatientStanding", propTex = "patient_standing", unlit = true, transparent = true, tint = new Color(0.06f, 0.07f, 0.065f, 0.9f) }; L.Add(pst);
            P("M_HK_EyeChart", "eye_chart", 0.3f);
            P("M_HK_ClockFace", "clock_face", 0.6f);
            M("M_HK_DeskWood", "dark_wood", 0.62f, 0, 1.2f).tint = new Color(0.50f, 0.36f, 0.28f);
            M("M_HK_Blotter", "felt", 0.08f, 0, 2f).tint = new Color(0.20f, 0.26f, 0.22f);
            M("M_HK_BagLeather", "leather", 0.38f, 0, 3f).tint = new Color(0.22f, 0.13f, 0.08f);
            P("M_HK_BagTag", "bag_tag", 0.7f).metal = 1f;
            M("M_HK_LedgerCloth", "cloth", 0.18f, 0, 6f).tint = new Color(0.36f, 0.15f, 0.10f);   // oxblood, reads against the green blotter
            P("M_HK_LedgerPage", "ledger_page");
            M("M_HK_Pencil", null, 0.4f).tint = new Color(0.55f, 0.28f, 0.10f);
            P("M_HK_LetterBack0", "letter_back");
            P("M_HK_LetterBack1", "letter_back");
            P("M_HK_LetterFront0", "letter_front_family");
            P("M_HK_LetterFront1", "letter_front_filipinos");
            M("M_HK_Linen", "linen", 0.15f, 0, 10f).tint = new Color(0.86f, 0.82f, 0.72f);
            M("M_HK_Cloth", "cloth", 0.15f, 0, 5f).tint = new Color(0.52f, 0.30f, 0.22f);
            M("M_HK_CaseLeather", "leather", 0.35f, 0, 4f).tint = new Color(0.18f, 0.10f, 0.07f);
            M("M_HK_Velvet", "felt", 0.05f, 0, 6f).tint = new Color(0.30f, 0.06f, 0.08f);
            return L;
        }

        [MenuItem("Salinlahi/3 Create Materials")]
        public static void CreateMaterials()
        {
            Directory.CreateDirectory(MatDir);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            foreach (var s in Specs())
            {
                string path = MatDir + s.name + ".mat";
                var sh = s.shader != null ? Shader.Find(s.shader) : (s.unlit ? unlit : lit);
                if (!sh) { Debug.LogWarning($"[Salinlahi] shader missing for {s.name}"); sh = lit; }
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
                else m.shader = sh;
                ConfigureMaterial(m, s);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureMaterial(Material m, MatSpec s)
        {
            if (m.shader.name.StartsWith("Salinlahi/")) return;
            Texture2D T(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            Texture2D albedo = null, normal = null, ms = null;
            if (s.tex != null)
            {
                albedo = T(TexMat + s.tex + "_albedo.jpg") ?? T(TexMat + s.tex + "_albedo.png");
                normal = T(TexMat + s.tex + "_normal.jpg") ?? T(TexMat + s.tex + "_normal.png");
                ms = T(TexMat + s.tex + "_ms.png");
            }
            if (s.propTex != null) albedo = T(TexProps + s.propTex + ".png") ?? T(TexProps + s.propTex + ".jpg");
            Color c = s.tint; c.a = s.alpha * s.tint.a;
            m.SetColor("_BaseColor", c);
            if (albedo) { m.SetTexture("_BaseMap", albedo); m.SetTextureScale("_BaseMap", s.tile); }
            else m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", s.smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", s.metal);
            if (normal && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", s.bump); m.EnableKeyword("_NORMALMAP"); }
            else { m.DisableKeyword("_NORMALMAP"); if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", null); }
            if (ms && m.HasProperty("_MetallicGlossMap"))
            {
                // URP Lit: smoothness = map alpha x _Smoothness; AO from the same map's green channel
                m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (m.HasProperty("_SmoothnessTextureChannel")) m.SetFloat("_SmoothnessTextureChannel", 0);
                m.SetFloat("_Smoothness", Mathf.Clamp01(s.smooth * 2f));
                if (m.HasProperty("_OcclusionMap")) { m.SetTexture("_OcclusionMap", ms); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP"); }
            }
            else { m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_OCCLUSIONMAP"); if (m.HasProperty("_OcclusionMap")) m.SetTexture("_OcclusionMap", null); }
            // URP surface
            bool transparent = s.transparent;
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", transparent ? 1 : 0);
                m.SetFloat("_Blend", s.additive ? 2 : 0);
                m.SetFloat("_ZWrite", transparent ? 0 : 1);
                m.SetFloat("_SrcBlend", transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
                m.SetFloat("_DstBlend", transparent ? (s.additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha) : (float)BlendMode.Zero);
                m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
                m.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
                if (transparent) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetShaderPassEnabled("DepthOnly", !transparent);
                m.SetShaderPassEnabled("ShadowCaster", !transparent || s.name.Contains("Silhouette"));
            }
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", s.doubleSided || s.propTex != null && !s.unlit ? 0 : 2);
            // every lit material can carry the focus cue (emission via MaterialPropertyBlock)
            if (!s.unlit && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", s.emission);
            }
            if (s.unlit && s.emissive) m.SetColor("_BaseColor", new Color(s.emission.r, s.emission.g, s.emission.b, 1));
        }

        [MenuItem("Salinlahi/4 Remap Model Materials")]
        public static void RemapModelMaterials()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { R + "Art/Models" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = (ModelImporter)AssetImporter.GetAtPath(path);
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                mi.SaveAndReimport();
            }
        }

        // ================================================================== scenes
        [MenuItem("Salinlahi/5 Build All Scenes")]
        public static void BuildAllScenes()
        {
            BuildRoomScene("FortSantiago", "FortSantiago.fbx", Vector3.zero, RoomId.FortSantiago);
            BuildRoomScene("Berlin", "Berlin.fbx", BerlinOffset, RoomId.Berlin);
            BuildRoomScene("HongKong", "HongKong.fbx", HongKongOffset, RoomId.HongKong);
            BuildMainScene();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SceneDir + "Main.unity", true),
                new EditorBuildSettingsScene(SceneDir + "FortSantiago.unity", true),
                new EditorBuildSettingsScene(SceneDir + "Berlin.unity", true),
                new EditorBuildSettingsScene(SceneDir + "HongKong.unity", true),
            };
            EditorSceneManager.OpenScene(SceneDir + "Main.unity", OpenSceneMode.Single);
            foreach (var n in new[] { "FortSantiago", "Berlin", "HongKong" })
                EditorSceneManager.OpenScene(SceneDir + n + ".unity", OpenSceneMode.Additive);
        }

        static GameObject Child(GameObject parent, string name, Vector3 localPos = default)
        {
            var g = new GameObject(name);
            if (parent) g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = localPos;
            return g;
        }

        static Transform FindDeep(Transform root, string n)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        static Bounds RendererBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void BuildRoomScene(string sceneName, string fbx, Vector3 offset, RoomId id)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(sceneName);
            root.transform.position = offset;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + fbx);
            if (!prefab) { Debug.LogError($"[Salinlahi] missing model {fbx}"); return; }
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            model.name = sceneName + "_Model";
            model.transform.localPosition = Vector3.zero;
            // orientation: the desk must lie ahead (+Z) of the chair at the origin
            OrientRoom(root.transform, model.transform, id);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                bool big = r.name.EndsWith("_Room") || r.name.Contains("Corridor");
                r.shadowCastingMode = r.name.Contains("Outside") || r.name.Contains("Sky") || r.name.Contains("Patient") || r.name.Contains("Family") ? ShadowCastingMode.Off : ShadowCastingMode.On;
                r.receiveShadows = true;
                if (big) r.shadowCastingMode = ShadowCastingMode.TwoSided;
            }
            // anchors
            var seat = Child(root, "SeatEye", new Vector3(0f, 1.17f, -0.02f));
            var stand = Child(root, "StandEye", new Vector3(0.18f, 1.62f, -0.48f));
            RoomDirector dir = id == RoomId.FortSantiago ? root.AddComponent<FortSantiagoDirector>() : id == RoomId.Berlin ? (RoomDirector)root.AddComponent<BerlinDirector>() : root.AddComponent<HongKongDirector>();
            dir.id = id; dir.seatEye = seat.transform; dir.standEye = stand.transform;
            // shared props: proof and envelope copies in the memories
            if (id != RoomId.FortSantiago) AddSharedProp(root, model.transform, id);
            BuildLights(root, model.transform, id);
            BuildVolumes(root, id);
            BuildAmbience(root, id);
            BuildProbe(root, model.transform);
            if (id == RoomId.FortSantiago) BuildFortExtras(root, model.transform, (FortSantiagoDirector)dir);
            if (id == RoomId.HongKong) BuildRain(root, model.transform);
            EditorSceneManager.SaveScene(scene, SceneDir + sceneName + ".unity");
        }

        static void OrientRoom(Transform root, Transform model, RoomId id)
        {
            string deskName = id == RoomId.FortSantiago ? "FS_Table" : id == RoomId.Berlin ? "BER_Desk" : "HK_Desk";
            string leftName = id == RoomId.FortSantiago ? "FS_Window" : id == RoomId.Berlin ? "BER_Plate" : "HK_Door";
            var desk = FindDeep(model, deskName); var left = FindDeep(model, leftName);
            if (!desk) return;
            float best = -1e9f; float bestYaw = 0;
            for (int k = 0; k < 4; k++)
            {
                model.localRotation = Quaternion.Euler(0, k * 90f, 0);
                Vector3 d = root.InverseTransformPoint(RendererBounds(desk).center);
                Vector3 l = left ? root.InverseTransformPoint(RendererBounds(left).center) : Vector3.zero;
                float score = d.z * 10f + (id == RoomId.Berlin ? l.x : -l.x);
                if (score > best) { best = score; bestYaw = k * 90f; }
            }
            model.localRotation = Quaternion.Euler(0, bestYaw, 0);
            var top = RendererBounds(desk);
            Debug.Log($"[Salinlahi] {id}: model yaw {bestYaw}, desk centre {root.InverseTransformPoint(top.center)}, desk top y {top.max.y:0.000}");
        }

        static void AddSharedProp(GameObject root, Transform model, RoomId id)
        {
            var fort = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "FortSantiago.fbx");
            string src = id == RoomId.Berlin ? "FS_Proof" : "FS_Envelope";
            string spot = id == RoomId.Berlin ? "BER_ProofSpot" : "HK_EnvelopeSpot";
            var t = fort ? FindDeep(fort.transform, src) : null;
            var s = FindDeep(model, spot);
            if (!t) return;
            var copy = UnityEngine.Object.Instantiate(t.gameObject, root.transform);
            copy.name = id == RoomId.Berlin ? "BER_Proof" : "HK_Envelope";
            Vector3 pos = s ? s.position : root.transform.position + new Vector3(-0.3f, 0.761f, 0.68f);
            // face up, squared: long edge pointing away from the seat (proof) / level (envelope)
            copy.transform.position = pos + Vector3.up * 0.0016f;   // the spot empties sit on the desk plane; lift clear of z-fighting
            copy.transform.rotation = model.rotation * Quaternion.Inverse(model.rotation) * Quaternion.identity;
            var mf = copy.GetComponent<MeshFilter>();
            if (mf)
            {
                var sz = mf.sharedMesh.bounds.size;
                int longAx = sz.x >= sz.z ? 0 : 2;
                bool wantAlongZ = id == RoomId.Berlin;
                if ((longAx == 2) != wantAlongZ) copy.transform.rotation = Quaternion.Euler(0, 90, 0) * copy.transform.rotation;
                // same yaw as the fort copy (rooms share the seat-forward frame), so the prop-space lock pose lands on the seat side in both rooms
                copy.transform.rotation = Quaternion.Euler(0, 180f + (id == RoomId.Berlin ? -6f : 4f), 0) * copy.transform.rotation;
            }
        }

        // ------------------------------------------------------------------ lights
        static Light MakeLight(GameObject parent, string name, LightType type, Color c, float intensity, float range, Vector3 pos, Vector3? lookAt = null,
                               float spot = 30f, LightShadows shadows = LightShadows.Soft, float inner = 0.5f)
        {
            var g = Child(parent, name);
            g.transform.position = pos;
            if (lookAt.HasValue) g.transform.rotation = Quaternion.LookRotation(lookAt.Value - pos, Vector3.up);
            var l = g.AddComponent<Light>();
            l.type = type; l.color = c; l.intensity = intensity; l.range = range;
            l.shadows = shadows; l.shadowStrength = 1f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.3f; l.shadowNearPlane = 0.1f;
            if (type == LightType.Spot) { l.spotAngle = spot; l.innerSpotAngle = spot * inner; }
            var ad = g.AddComponent<UniversalAdditionalLightData>();
            ad.usePipelineSettings = true;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            return l;
        }

        static Vector3 W(GameObject root, Vector3 local) => root.transform.TransformPoint(local);

        static void BuildLights(GameObject root, Transform model, RoomId id)
        {
            if (id == RoomId.FortSantiago)
            {
                var win = FindDeep(model, "FS_Window");
                Vector3 wc = win ? RendererBounds(win).center : W(root, new Vector3(-1.6f, 2.05f, 0.55f));
                Vector3 target = W(root, new Vector3(0, 0.76f, 0.70f));
                Vector3 dir = (target - wc).normalized;
                MakeLight(root, "FS_Sun", LightType.Spot, new Color(1f, 0.80f, 0.58f), 38f, 12f, wc - dir * 3f, target, 22f, LightShadows.Soft, 0.55f);
                var lamp = FindDeep(model, "FS_LampFlame");
                Vector3 lp = lamp ? lamp.position : W(root, new Vector3(-0.47f, 0.99f, 0.94f));
                var ll = MakeLight(root, "FS_LampLight", LightType.Point, new Color(1f, 0.62f, 0.32f), 1.1f, 4.5f, lp + Vector3.up * 0.01f);
                ll.shadowNearPlane = 0.06f;
                MakeLight(root, "FS_Fill", LightType.Point, new Color(0.62f, 0.70f, 0.82f), 0.55f, 7f, W(root, new Vector3(0.9f, 2.6f, -0.6f)), null, 30, LightShadows.None);
                var door = FindDeep(model, "FS_Door");
                Vector3 dp = door ? RendererBounds(door).center : W(root, new Vector3(2.2f, 1f, 0.2f));
                MakeLight(root, "FS_DoorLight", LightType.Spot, new Color(0.95f, 0.86f, 0.72f), 0f, 10f, dp + root.transform.right * 1.6f + Vector3.up * 0.5f, W(root, new Vector3(0.5f, 0.5f, 0.6f)), 55f, LightShadows.Soft);
                var stove = FindDeep(model, "FS_Stove");
                var hg = MakeLight(root, "FS_HollowGlow", LightType.Point, new Color(1f, 0.6f, 0.3f), 0f, 0.12f, (stove ? stove.position : Vector3.zero) + Vector3.up * 0.09f, null, 30, LightShadows.None);
                RenderSettingsFor(id);
            }
            else if (id == RoomId.Berlin)
            {
                var glass = FindDeep(model, "BER_WindowGlass0");
                Vector3 wc = glass ? RendererBounds(glass).center + Vector3.up * 0.3f : W(root, new Vector3(-0.2f, 1.7f, 1.25f));
                Vector3 target = W(root, new Vector3(0.05f, 0.76f, 0.55f));
                Vector3 dir = (target - wc).normalized;
                MakeLight(root, "BER_Sun", LightType.Spot, new Color(0.78f, 0.86f, 1f), 30f, 12f, wc - dir * 2.6f + root.transform.right * -0.8f, target, 55f, LightShadows.Soft, 0.3f);
                MakeLight(root, "BER_Fill", LightType.Point, new Color(0.70f, 0.78f, 0.92f), 1.3f, 7f, W(root, new Vector3(0.3f, 2.4f, -0.5f)), null, 30, LightShadows.None);
                MakeLight(root, "BER_Bounce", LightType.Point, new Color(0.8f, 0.84f, 0.9f), 0.6f, 3f, W(root, new Vector3(-0.3f, 1.25f, 0.6f)), null, 30, LightShadows.None);
            }
            else
            {
                var rev = FindDeep(model, "HK_WindowReveal");
                Vector3 wc = rev ? RendererBounds(rev).center : W(root, new Vector3(1.75f, 1.6f, 0.55f));
                Vector3 target = W(root, new Vector3(0.0f, 0.76f, 0.62f));
                Vector3 dir = (target - wc).normalized;
                MakeLight(root, "HK_Sun", LightType.Spot, new Color(0.80f, 0.92f, 0.84f), 26f, 12f, wc - dir * 2.2f, target, 50f, LightShadows.Soft, 0.35f);
                MakeLight(root, "HK_Fill", LightType.Point, new Color(0.78f, 0.86f, 0.82f), 0.8f, 7f, W(root, new Vector3(-0.4f, 2.6f, 0.2f)), null, 30, LightShadows.None);
                MakeLight(root, "HK_DoorGlow", LightType.Point, new Color(0.85f, 0.9f, 0.86f), 0.5f, 2.5f, W(root, new Vector3(-2.4f, 1.6f, 0.4f)), null, 30, LightShadows.None);
            }
        }

        static void RenderSettingsFor(RoomId id)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.10f, 0.11f, 0.13f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.065f, 0.06f);
            RenderSettings.ambientGroundColor = new Color(0.035f, 0.03f, 0.025f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        }

        static void BuildProbe(GameObject root, Transform model)
        {
            var g = Child(root, "ReflectionProbe", new Vector3(0.2f, 1.4f, 0.2f));
            var p = g.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Realtime;
            p.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            p.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            p.size = new Vector3(4.2f, 3.2f, 4.2f);
            p.boxProjection = true;
            p.resolution = 128;
            p.intensity = 0.8f;
            p.clearFlags = ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = Color.black;
        }

        // ------------------------------------------------------------------ volumes
        static VolumeProfile Profile(string name)
        {
            string path = SettingsDir + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            return p;
        }

        static T Ov<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet<T>(out var c)) { c = p.Add<T>(true); AssetDatabase.AddObjectToAsset(c, p); }
            c.active = true;
            return c;
        }

        static void BuildVolumes(GameObject root, RoomId id)
        {
            var prof = Profile("Grade_" + id);
            var wb = Ov<WhiteBalance>(prof); var ca = Ov<ColorAdjustments>(prof); var st = Ov<SplitToning>(prof); var smh = Ov<ShadowsMidtonesHighlights>(prof);
            if (id == RoomId.FortSantiago)
            {
                wb.temperature.Override(10f); wb.tint.Override(2f);
                ca.contrast.Override(10f); ca.saturation.Override(-6f); ca.postExposure.Override(0.15f);
                st.shadows.Override(new Color(0.42f, 0.48f, 0.56f)); st.highlights.Override(new Color(0.62f, 0.52f, 0.40f)); st.balance.Override(-15f);
            }
            else if (id == RoomId.Berlin)
            {
                wb.temperature.Override(-16f); wb.tint.Override(-2f);
                ca.contrast.Override(6f); ca.saturation.Override(-28f); ca.postExposure.Override(0.25f);
                st.shadows.Override(new Color(0.40f, 0.47f, 0.58f)); st.highlights.Override(new Color(0.52f, 0.54f, 0.56f)); st.balance.Override(10f);
            }
            else
            {
                wb.temperature.Override(-6f); wb.tint.Override(-10f);
                ca.contrast.Override(2f); ca.saturation.Override(-16f); ca.postExposure.Override(0.3f);
                st.shadows.Override(new Color(0.42f, 0.52f, 0.48f)); st.highlights.Override(new Color(0.55f, 0.56f, 0.52f)); st.balance.Override(0f);
            }
            smh.shadows.Override(new Vector4(1, 1, 1, -0.04f));
            EditorUtility.SetDirty(prof);
            var g = Child(root, "Grade", new Vector3(0.2f, 1.5f, 0.2f));
            var v = g.AddComponent<Volume>(); v.isGlobal = false; v.priority = 10; v.blendDistance = 0; v.sharedProfile = prof;
            var bc = g.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(6f, 4f, 6f);
            g.layer = 0;
            var grade = root.AddComponent<RoomGrade>(); grade.room = id; grade.baseVolume = v;
            if (id != RoomId.FortSantiago)
            {
                var wp = Profile("WhatIf_" + id);
                var wwb = Ov<WhiteBalance>(wp); var wca = Ov<ColorAdjustments>(wp);
                if (id == RoomId.Berlin) { wwb.temperature.Override(-38f); wca.postExposure.Override(-0.7f); wca.saturation.Override(-40f); }
                else { wwb.tint.Override(-28f); wca.contrast.Override(-24f); wca.saturation.Override(-26f); wca.postExposure.Override(-0.2f); }
                EditorUtility.SetDirty(wp);
                var wg = Child(root, "WhatIfGrade", new Vector3(0.2f, 1.5f, 0.2f));
                var wv = wg.AddComponent<Volume>(); wv.isGlobal = false; wv.priority = 11; wv.sharedProfile = wp; wv.weight = 0;
                var wbc = wg.AddComponent<BoxCollider>(); wbc.isTrigger = true; wbc.size = new Vector3(6f, 4f, 6f);
                grade.whatIfVolume = wv;
            }
        }

        // ------------------------------------------------------------------ ambience
        static void BuildAmbience(GameObject root, RoomId id)
        {
            void Bed(string clip, Vector3 local, float vol, bool positional = true)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Resources/Audio/Ambience/" + clip + ".ogg")
                        ?? AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Resources/Audio/Ambience/" + clip + ".wav");
                var g = Child(root, "Bed_" + clip, local);
                var s = g.AddComponent<AudioSource>(); s.clip = c; s.playOnAwake = false; s.loop = true;
                var b = g.AddComponent<AmbienceBed>(); b.room = id; b.baseVolume = vol; b.positional = positional;
            }
            if (id == RoomId.FortSantiago)
            {
                Bed("fs_wind_embrasure", new Vector3(-1.5f, 2.1f, 0.55f), 0.55f);
                Bed("fs_water_far", new Vector3(-1.4f, 2.0f, 1.6f), 0.35f);
                Bed("fs_lamp_hiss", new Vector3(-0.47f, 1.0f, 0.94f), 0.22f);
                Bed("fs_room_tone", new Vector3(0, 1.5f, 0), 0.4f, false);
            }
            else if (id == RoomId.Berlin)
            {
                Bed("ber_sash_wind", new Vector3(-0.2f, 1.7f, 1.3f), 0.5f);
                Bed("ber_street", new Vector3(-0.2f, 0.5f, 3.5f), 0.45f);
                Bed("ber_room_tone", new Vector3(0, 1.5f, 0), 0.35f, false);
            }
            else
            {
                Bed("hk_rain_shutters", new Vector3(1.75f, 1.6f, 0.55f), 0.6f);
                Bed("hk_harbour_far", new Vector3(3.5f, 1.0f, 1.0f), 0.3f);
                Bed("hk_clock", new Vector3(-0.75f, 2.05f, 1.33f), 0.32f);
                Bed("hk_room_tone", new Vector3(0, 1.5f, 0), 0.35f, false);
            }
        }

        // ------------------------------------------------------------------ Fort extras
        static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat");

        static void BuildFortExtras(GameObject root, Transform model, FortSantiagoDirector d)
        {
            d.pageOpenFront = Mat("M_FS_PageFront");
            d.pageCompleteFront = Mat("M_FS_PageFront_Complete");
            d.lastLineInk = Mat("M_LastLineInk");
            d.proofFront = Mat("M_ProofFront");
            d.proofFrontMarked = Mat("M_ProofFront_Marked");
            d.recordPageMat = Mat("M_RecordPage");
            for (int i = 0; i < 8; i++)
            {
                d.recordPagesEn[i] = AssetDatabase.LoadAssetAtPath<Texture>(TexProps + $"record_en_{i}.png");
                d.recordPagesFil[i] = AssetDatabase.LoadAssetAtPath<Texture>(TexProps + $"record_fil_{i}.png");
            }
            // lamp flame
            var flame = FindDeep(model, "FS_LampFlame");
            if (flame)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "FlameQuad";
                q.transform.SetParent(flame, false);
                q.transform.localScale = new Vector3(0.018f, 0.04f, 1f);
                q.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_Flame");
                q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                q.AddComponent<Billboard>();
                flame.gameObject.AddComponent<FlameFlicker>();
            }
            var chimney = FindDeep(model, "FS_LampChimney");
            if (chimney && chimney.GetComponent<Renderer>()) { var cr = chimney.GetComponent<Renderer>(); cr.sharedMaterial = Mat("M_LampGlass"); cr.shadowCastingMode = ShadowCastingMode.Off; }
            // sun shaft
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(shaft.GetComponent<Collider>());
            shaft.name = "FS_SunShaft";
            shaft.transform.SetParent(root.transform, true);
            shaft.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_LightShaft");
            shaft.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // dust in the shaft
            var dust = new GameObject("FS_Dust");
            dust.transform.SetParent(shaft.transform, false);
            var ps = dust.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 14f; main.startSpeed = 0.004f; main.startSize = new ParticleSystem.MinMaxCurve(0.0015f, 0.003f);
            main.maxParticles = 180; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new Color(1f, 0.92f, 0.78f, 0.55f);
            var em = ps.emission; em.rateOverTime = 12f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = Vector3.one;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.01f; noise.frequency = 0.2f;
            var pr = dust.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            var pm = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "M_Dust.mat");
            if (!pm) { pm = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); pm.SetFloat("_Surface", 1); pm.SetFloat("_Blend", 2); AssetDatabase.CreateAsset(pm, MatDir + "M_Dust.mat"); }
            pr.sharedMaterial = pm;
            // pale ring where the stove stood
            var stove = FindDeep(model, "FS_Stove");
            if (stove)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
                ring.name = "FS_PaleRing";
                ring.transform.SetParent(root.transform, true);
                ring.transform.position = stove.position + Vector3.up * 0.0006f;
                ring.transform.rotation = Quaternion.Euler(90, 0, 0);
                ring.transform.localScale = new Vector3(0.15f, 0.15f, 1);
                ring.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_PaleRing");
                ring.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            // the record: a page surface on the open notebook plus two hold targets
            var nb = FindDeep(model, "FS_Notebook");
            if (nb)
            {
                Vector3 c = RendererBounds(nb).center;
                Vector3 fwd = root.transform.forward, right = root.transform.right;
                var page = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.DestroyImmediate(page.GetComponent<Collider>());
                page.name = "FS_RecordPage";
                page.transform.SetParent(root.transform, true);
                page.transform.position = c + Vector3.up * 0.011f + right * 0.075f;
                page.transform.rotation = Quaternion.LookRotation(-Vector3.up, fwd);
                page.transform.localScale = new Vector3(0.140f, 0.200f, 1);
                page.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_RecordPage");
                page.SetActive(false);
                foreach (var (n, side) in new[] { ("FS_RecordRight", 1f), ("FS_RecordLeft", -1f) })
                {
                    var hit = new GameObject(n);
                    hit.transform.SetParent(root.transform, true);
                    hit.transform.position = c + Vector3.up * 0.012f + right * (0.075f * side);
                    hit.transform.rotation = root.transform.rotation;
                    var bc = hit.AddComponent<BoxCollider>(); bc.size = new Vector3(0.13f, 0.02f, 0.19f);
                    hit.SetActive(false);
                }
            }
            // the relative's arms (hidden until the visit)
            var relPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "RelativeArms.fbx");
            if (relPrefab)
            {
                var rel = (GameObject)PrefabUtility.InstantiatePrefab(relPrefab, root.transform);
                rel.name = "RelativeArms";
                AddHandRigs(rel);
                foreach (var smr in rel.GetComponentsInChildren<SkinnedMeshRenderer>()) { smr.updateWhenOffscreen = true; smr.shadowCastingMode = ShadowCastingMode.On; }
                rel.SetActive(false);
            }
            // family silhouettes are lit from behind: no shadows, transparent
        }

        static void BuildRain(GameObject root, Transform model)
        {
            var rev = FindDeep(model, "HK_WindowReveal");
            Vector3 c = rev ? RendererBounds(rev).center : root.transform.position + new Vector3(2.2f, 1.6f, 0.55f);
            var g = new GameObject("HK_Rain");
            g.transform.SetParent(root.transform, true);
            g.transform.position = c + root.transform.right * 0.9f + Vector3.up * 1.2f;
            var ps = g.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 0.9f; main.startSpeed = 6.5f; main.startSize3D = true;
            main.startSizeX = 0.004f; main.startSizeY = 0.14f; main.startSizeZ = 0.004f; main.maxParticles = 900;
            main.startColor = new Color(0.8f, 0.86f, 0.9f, 0.25f); main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 600;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.6f, 0.05f, 2.4f);
            sh.rotation = new Vector3(90, 0, 0);
            var pr = g.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = 0.02f; pr.lengthScale = 2f;
            var pm = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "M_Rain.mat");
            if (!pm) { pm = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); pm.SetFloat("_Surface", 1); pm.SetFloat("_Blend", 2); AssetDatabase.CreateAsset(pm, MatDir + "M_Rain.mat"); }
            pr.sharedMaterial = pm;
            g.transform.rotation = Quaternion.Euler(0, 0, 0);
            var shape = ps.shape; shape.rotation = Vector3.zero;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.y = new ParticleSystem.MinMaxCurve(-6f);
            main.startSpeed = 0.1f;
        }

        public static void AddHandRigs(GameObject arms)
        {
            foreach (var t in arms.GetComponentsInChildren<Transform>(true))
            {
                // the armature objects only ("Arm_R", "RelArm_L"), never the UpperArm_/Forearm_ bones
                bool armature = (t.name.EndsWith("Arm_R") || t.name.EndsWith("Arm_L")) && !t.name.Contains("Upper") && !t.name.Contains("Fore");
                if (armature)
                {
                    if (t.GetComponent<HandRig>()) continue;
                    var hr = t.gameObject.AddComponent<HandRig>();
                    hr.isRight = t.name.EndsWith("_R");
                    hr.root = t;
                }
            }
        }

        // ------------------------------------------------------------------ main scene
        static void BuildMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var systems = new GameObject("Systems");
            systems.AddComponent<GameFlow>();
            systems.AddComponent<AudioDirector>();
            // player
            var player = new GameObject("Player");
            var camGo = Child(player, "PlayerCamera", new Vector3(0, 1.17f, 0));
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f; cam.farClipPlane = 60f; cam.fieldOfView = 60f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            var cd = camGo.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.TemporalAntiAliasing; cd.antialiasingQuality = AntialiasingQuality.High;
            cd.renderShadows = true; cd.volumeLayerMask = ~0;
            var rig = player.AddComponent<PlayerRig>(); rig.cam = cam;
            var gaze = player.AddComponent<GazeInteractor>(); gaze.cam = cam;
            camGo.AddComponent<ExposureFromSettings>();
            // arms
            var armsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "RizalArms.fbx");
            var armsRoot = new GameObject("Arms");
            var ac = armsRoot.AddComponent<ArmsController>();
            ac.eye = camGo.transform;
            if (armsPrefab)
            {
                var arms = (GameObject)PrefabUtility.InstantiatePrefab(armsPrefab, armsRoot.transform);
                arms.name = "RizalArms";
                AddHandRigs(arms);
                foreach (var hr in arms.GetComponentsInChildren<HandRig>()) { if (hr.isRight) ac.right = hr; else ac.left = hr; }
                foreach (var smr in arms.GetComponentsInChildren<SkinnedMeshRenderer>())
                { smr.updateWhenOffscreen = true; smr.shadowCastingMode = ShadowCastingMode.On; smr.skinnedMotionVectors = true; }
            }
            // match shots
            var ms = new GameObject("MatchShots");
            var msd = ms.AddComponent<MatchShotDirector>();
            var inCam = Child(ms, "IncomingCamera").AddComponent<Camera>();
            inCam.nearClipPlane = 0.02f; inCam.farClipPlane = 60f; inCam.fieldOfView = 60f; inCam.enabled = false;
            var icd = inCam.gameObject.AddComponent<UniversalAdditionalCameraData>(); icd.renderPostProcessing = true; icd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            msd.incomingCamera = inCam;
            var canvasGo = Child(ms, "MatchCanvas");
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = -10;
            canvasGo.AddComponent<CanvasScaler>();
            var img = Child(canvasGo, "Incoming").AddComponent<RawImage>();
            var rt = img.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            img.enabled = false; img.raycastTarget = false;
            msd.overlay = img;
            // post-processing
            var gv = new GameObject("GlobalVolume");
            var gvv = gv.AddComponent<Volume>(); gvv.isGlobal = true; gvv.priority = 0;
            var gp = Profile("Global");
            var tm = Ov<Tonemapping>(gp); tm.mode.Override(TonemappingMode.ACES);
            var bl = Ov<Bloom>(gp); bl.threshold.Override(1.05f); bl.intensity.Override(0.32f); bl.scatter.Override(0.62f); bl.highQualityFiltering.Override(true);
            var vg = Ov<Vignette>(gp); vg.intensity.Override(0.24f); vg.smoothness.Override(0.55f); vg.color.Override(new Color(0.05f, 0.03f, 0.02f));
            var fg = Ov<FilmGrain>(gp); fg.type.Override(FilmGrainLookup.Thin2); fg.intensity.Override(0.16f); fg.response.Override(0.85f);
            var cga = Ov<ColorAdjustments>(gp); cga.postExposure.Override(0f);
            var cab = Ov<ChromaticAberration>(gp); cab.intensity.Override(0.04f);
            EditorUtility.SetDirty(gp);
            gvv.sharedProfile = gp;
            var dv = new GameObject("FocusVolume");
            var dvv = dv.AddComponent<Volume>(); dvv.isGlobal = true; dvv.priority = 20; dvv.weight = 0;
            var dp = Profile("MatchFocus");
            var dof = Ov<DepthOfField>(dp); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(0.32f); dof.focalLength.Override(60f); dof.aperture.Override(2.0f); dof.bladeCount.Override(6);
            EditorUtility.SetDirty(dp);
            dvv.sharedProfile = dp;
            msd.focusVolume = dvv;
            // UI
            var uiGo = new GameObject("UI");
            var doc = uiGo.AddComponent<UIDocument>();
            doc.panelSettings = PanelSettingsAsset();
            var ui = uiGo.AddComponent<UIRoot>();
            ui.styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(R + "UI/Salinlahi.uss");
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            // breath
            var br = new GameObject("BreathFX");
            var bfx = br.AddComponent<BreathFX>();
            var bps = br.AddComponent<ParticleSystem>();
            var bm = bps.main; bm.playOnAwake = false; bm.loop = false; bm.duration = 1.2f; bm.startLifetime = 1.6f; bm.startSpeed = 0.12f;
            bm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f); bm.startColor = new Color(0.9f, 0.93f, 1f, 0.07f); bm.maxParticles = 40;
            var bem = bps.emission; bem.rateOverTime = 0; bem.SetBursts(new[] { new ParticleSystem.Burst(0.1f, 18) });
            var bsh = bps.shape; bsh.shapeType = ParticleSystemShapeType.Cone; bsh.angle = 18; bsh.radius = 0.01f;
            var bcol = bps.colorOverLifetime; bcol.enabled = true;
            var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
            bcol.color = grad;
            var bsz = bps.sizeOverLifetime; bsz.enabled = true; bsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
            var bpr = br.GetComponent<ParticleSystemRenderer>();
            var smoke = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "M_Breath.mat");
            if (!smoke) { smoke = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); smoke.SetFloat("_Surface", 1); AssetDatabase.CreateAsset(smoke, MatDir + "M_Breath.mat"); }
            var soft = AssetDatabase.LoadAssetAtPath<Texture2D>(TexProps + "soft_puff.png");
            if (soft) smoke.SetTexture("_BaseMap", soft);
            bpr.sharedMaterial = smoke;
            bfx.puff = bps;
            RenderSettingsFor(RoomId.FortSantiago);   // Main is the active scene, so its lighting settings are the ones used
            EditorSceneManager.SaveScene(scene, SceneDir + "Main.unity");
        }

        static PanelSettings PanelSettingsAsset()
        {
            string path = R + "UI/SalinlahiPanel.asset";
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (!ps) { ps = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(ps, path); }
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            ps.sortingOrder = 10;
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(R + "UI/SalinlahiTheme.tss");
            if (theme) ps.themeStyleSheet = theme;
            EditorUtility.SetDirty(ps);
            return ps;
        }

        // ================================================================== build
        [MenuItem("Salinlahi/Build Windows (64-bit)")]
        public static void BuildWindows()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows"));
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(outDir, "Salinlahi.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[Salinlahi] Windows build: {report.summary.result}, {report.summary.totalSize / (1024f * 1024f):0.0} MB, {report.summary.totalTime}, errors {report.summary.totalErrors}");
        }

        [MenuItem("Salinlahi/Build macOS (local test)")]
        public static void BuildMac()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/macOS"));
            Directory.CreateDirectory(outDir);
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                Path.Combine(outDir, "Salinlahi.app"), BuildTarget.StandaloneOSX, BuildOptions.None);
            Debug.Log($"[Salinlahi] macOS build: {report.summary.result}, {report.summary.totalSize / (1024f * 1024f):0.0} MB");
        }
    }
}
