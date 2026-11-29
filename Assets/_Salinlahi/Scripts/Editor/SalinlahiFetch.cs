using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace Salinlahi.EditorTools
{
    /// Downloads CC0 PBR scans from Poly Haven (polyhaven.com, CC0 1.0) for the main surfaces,
    /// replacing the procedural fallbacks. Each surface lists candidates in order of preference;
    /// the first that exists is used. Writes an attribution line per asset to Docs/ASSET_MANIFEST.
    public static class SalinlahiFetch
    {
        const string Dir = "Assets/_Salinlahi/Art/Textures/Materials/";
        public static readonly Dictionary<string, string[]> Slots = new Dictionary<string, string[]>
        {
            { "fort_stone",   new[] { "worn_rock_natural_01", "rock_surface", "castle_wall_slates", "medieval_blocks_02", "defense_wall", "stone_wall", "rough_block_wall", "castle_brick_01" } },
            { "lime_plaster", new[] { "painted_plaster_wall", "plastered_wall", "painted_plaster_wall", "beige_wall_001", "white_plaster_02" } },
            { "whitewash",    new[] { "painted_plaster_wall", "white_plaster_02", "plastered_wall_03", "beige_wall_002", "plastered_wall" } },
            { "worn_planks",  new[] { "wood_floor_worn", "old_wood_floor", "weathered_planks", "wood_floor_deck", "plank_flooring_02", "wood_floor" } },
            { "dark_planks",  new[] { "dark_wooden_planks", "wood_floor", "plank_flooring", "brown_planks_03" } },
            { "table_wood",   new[] { "wood_table_worn", "wood_table_001", "fine_grained_wood", "brown_planks_09", "oak_veneer_01" } },
            { "dark_wood",    new[] { "american_walnut_veneer", "dark_wood", "fine_grained_wood", "wood_table_001" } },
            { "leather",      new[] { "fabric_leather_02", "brown_leather", "leather_white", "leather_red_02" } },
            { "mortar",       new[] { "rough_plaster_brick", "concrete_wall_008", "plastered_wall" } },
        };

        [MenuItem("Salinlahi/Fetch CC0 Textures (Poly Haven)")]
        public static void FetchAll()
        {
            var log = new StringBuilder();
            foreach (var kv in Slots)
            {
                string got = TrySlot(kv.Key, kv.Value);
                log.AppendLine(got == null ? $"{kv.Key}: procedural fallback (no candidate reachable)"
                                           : $"{kv.Key}: Poly Haven '{got}' — https://polyhaven.com/a/{got} — CC0 1.0 — 2K jpg; ARM repacked to URP metal/AO/smoothness");
            }
            Directory.CreateDirectory("Docs");
            File.WriteAllText("Docs/TEXTURE_SOURCES.txt", log.ToString());
            AssetDatabase.Refresh();
            SalinlahiBuilder.CreateMaterials();
            Debug.Log("[Salinlahi] Texture fetch:\n" + log);
        }

        public static string FetchOne(string slot)
        {
            if (!Slots.TryGetValue(slot, out var c)) return null;
            var r = TrySlot(slot, c);
            AssetDatabase.Refresh();
            return r;
        }

        static string Url(string id, string map) => $"https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/{id}/{id}_{map}_2k.jpg";

        static byte[] Get(string url)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 60;
                var op = req.SendWebRequest();
                var t0 = DateTime.Now;
                while (!op.isDone) { System.Threading.Thread.Sleep(15); if ((DateTime.Now - t0).TotalSeconds > 70) break; }
                if (req.result != UnityWebRequest.Result.Success) return null;
                return req.downloadHandler.data;
            }
        }

        static string TrySlot(string slot, string[] candidates)
        {
            foreach (var id in candidates)
            {
                var diff = Get(Url(id, "diff"));
                if (diff == null || diff.Length < 1000) continue;
                var nor = Get(Url(id, "nor_gl"));
                var arm = Get(Url(id, "arm"));
                File.WriteAllBytes(Dir + slot + "_albedo.jpg", diff);
                if (nor != null) File.WriteAllBytes(Dir + slot + "_normal.jpg", nor);
                if (arm != null)
                {
                    var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                    src.LoadImage(arm);   // LoadImage turns a JPG into RGB24, so write into a fresh RGBA32 texture
                    var px = src.GetPixels32();
                    var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true);
                    UnityEngine.Object.DestroyImmediate(src);
                    for (int i = 0; i < px.Length; i++)
                    {
                        byte ao = px[i].r, rough = px[i].g, metal = px[i].b;
                        px[i] = new Color32(metal, ao, 0, (byte)(255 - rough));
                    }
                    tex.SetPixels32(px);
                    File.WriteAllBytes(Dir + slot + "_ms.png", tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(tex);
                }
                // remove procedural pngs so the scan wins
                foreach (var f in new[] { "_albedo.png", "_normal.png" })
                    if (File.Exists(Dir + slot + f)) AssetDatabase.DeleteAsset(Dir + slot + f);
                return id;
            }
            return null;
        }
    }
}
