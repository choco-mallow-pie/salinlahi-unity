// Template for `unity command --pid <PID> script eval_file --file <copy of this> --timeout 300 --result-only`.
// Copy it to the scratchpad and edit the CONFIG block. Statement-style code: fully qualified names, ends in `return`.
// Run once, after a single AssetDatabase.Refresh() has imported the new PNG/TTF files and the art class compiled.

// ---- CONFIG ---------------------------------------------------------------------------------------------------
var spriteDir = "Assets/Art/ui/<Screen Name>/";                 // generated 2x PNGs
var sliceBorders = new System.Collections.Generic.Dictionary<string, float> {
    { "modal", 136 }, { "card", 44 } };                           // texture px per side (= (margin + radius + 2) * 2)
var fonts = new[] {                                               // (ttf, output asset); existing assets are reused
    ("Assets/Art/fonts/baloo extrabold.ttf", "Assets/Art/fonts/Baloo2 ExtraBold Dynamic SDF.asset", 0.12f),
    ("Assets/Art/fonts/Nunito/Nunito-SemiBold.ttf", "Assets/Art/fonts/Nunito/Nunito SemiBold SDF.asset", 0.08f) };
// ---------------------------------------------------------------------------------------------------------------

var log = new System.Text.StringBuilder();
foreach (var path in System.IO.Directory.GetFiles(spriteDir, "*.png"))
{
    var p = path.Replace('\\', '/');
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(p);
    ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.spriteImportMode = UnityEditor.SpriteImportMode.Single;
    ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.sRGBTexture = true;
    ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
    ti.filterMode = UnityEngine.FilterMode.Bilinear; ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    ti.spriteBorder = sliceBorders.TryGetValue(System.IO.Path.GetFileNameWithoutExtension(p), out var b) ? new UnityEngine.Vector4(b, b, b, b) : UnityEngine.Vector4.zero;
    ti.SaveAndReimport();
}
foreach (var (ttf, outPath, dilate) in fonts)
{
    var fa = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(outPath);
    if (fa == null)
    {
        var font = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Font>(ttf);
        fa = TMPro.TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, TMPro.AtlasPopulationMode.Dynamic, true);
        fa.name = System.IO.Path.GetFileNameWithoutExtension(outPath);
        UnityEditor.AssetDatabase.CreateAsset(fa, outPath);
        fa.atlasTextures[0].name = fa.name + " Atlas"; UnityEditor.AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = fa.name + " Material"; UnityEditor.AssetDatabase.AddObjectToAsset(fa.material, fa);
        log.Append("created " + outPath + "\n");
    }
    fa.material.SetFloat("_FaceDilate", dilate); // Linear-space AA reads thin; tune with ui_compare ink widths
    UnityEditor.EditorUtility.SetDirty(fa.material);
}
// Art asset: create/assign your ScriptableObject here (see ApplianceInfoArt + Resources/UI/ApplianceInfoArt.asset),
// then list every null ObjectReference so missing wiring is caught now, not in Play Mode:
//   var so = new UnityEditor.SerializedObject(art); var it = so.GetIterator(); it.NextVisible(true);
//   while (it.NextVisible(false)) if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference && it.objectReferenceValue == null) log.Append("missing " + it.name + "\n");
UnityEditor.AssetDatabase.SaveAssets();
return log.Length == 0 ? "ok" : log.ToString();
