#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Salinlahi.Core;
using Salinlahi.Interaction;

namespace Salinlahi.EditorTools
{
    /// Editor-only QA driver. In play mode it plays the afternoon by completing holds directly
    /// (no input device), captures the Game view during and after each action, and logs frame
    /// timings and any step that never became live. It lives in the Editor assembly, so it never
    /// ships, and it is reached only from the Salinlahi/QA menu (or MCP).
    public class SalinlahiQA
    {
        public static string Report = "";
        public static bool Running;
        static readonly StringBuilder Log = new StringBuilder();
        readonly List<float> _frames = new List<float>();
        bool _sampling, _done;
        string _dir;
        int _shot;

        /// Critical path only (title → four match shots).
        [MenuItem("Salinlahi/QA/Run Critical Path (play mode)")]
        public static void Run() => Start(false);

        /// Every beat of the afternoon, including both what-ifs, the arrival and the record.
        [MenuItem("Salinlahi/QA/Run Full Afternoon (play mode)")]
        public static void RunFull() => Start(true);

        /// Title, settings tabs (English and Filipino), pause menu.
        [MenuItem("Salinlahi/QA/Run Menus (play mode)")]
        public static void RunMenus()
        {
            if (!Application.isPlaying || !GameFlow.I) { Debug.LogWarning("[QA] enter play mode first"); return; }
            var qa = new SalinlahiQA { _dir = "QA/menus" };
            Directory.CreateDirectory(qa._dir);
            Running = true;
            GameFlow.I.StartCoroutine(qa.WalkMenus());
        }

        static void Submit(UnityEngine.UIElements.VisualElement b)
        {
            using (var e = UnityEngine.UIElements.NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
        }

        static List<UnityEngine.UIElements.Button> Buttons(string cls)
        {
            var doc = UnityEngine.Object.FindFirstObjectByType<UnityEngine.UIElements.UIDocument>();
            var list = new List<UnityEngine.UIElements.Button>();
            doc.rootVisualElement.Query<UnityEngine.UIElements.Button>(className: cls).ForEach(b => { if (b.resolvedStyle.display != UnityEngine.UIElements.DisplayStyle.None) list.Add(b); });
            return list;
        }

        IEnumerator WalkMenus()
        {
            Log.Clear();
            while (GameFlow.I.State != FlowState.Title) yield return null;
            yield return new WaitForSeconds(1.5f);
            foreach (var lang in new[] { Language.English, Language.Filipino })
            {
                Loc.SetLanguage(lang);
                yield return new WaitForSeconds(0.5f);
                string tag = lang == Language.English ? "en" : "fil";
                yield return Shot($"{tag}_title");
                typeof(UI.UIRoot).GetMethod("OpenSettings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(UI.UIRoot.I, new object[] { false });
                yield return new WaitForSeconds(0.6f);
                var tabs = Buttons("sal-tab");
                L($"{tag}: {tabs.Count} settings tabs");
                for (int k = 0; k < tabs.Count; k++)
                {
                    Submit(tabs[k]);
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot($"{tag}_settings_{k}");
                }
                typeof(UI.UIRoot).GetMethod("CloseSettings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(UI.UIRoot.I, null);
                yield return new WaitForSeconds(0.5f);
            }
            // a caption and the pause menu in Filipino
            GameSettings.Data.languageChosen = true;
            GameFlow.I.Begin(false);
            yield return new WaitForSeconds(4f);
            yield return WaitLive("Pen", 20f);
            Find("Pen")?.OnHold?.Invoke();
            yield return new WaitForSeconds(9f);
            yield return Shot("fil_caption");
            GameFlow.I.Pause();
            yield return new WaitForSeconds(0.8f);
            yield return Shot("fil_pause");
            GameFlow.I.Resume();
            Loc.SetLanguage(Language.English);
            L("menus done");
            File.WriteAllText($"{_dir}/report.txt", Report);
            Running = false;
        }

        static void Start(bool full)
        {
            if (!Application.isPlaying || !GameFlow.I) { Debug.LogWarning("[QA] enter play mode first"); return; }
            var qa = new SalinlahiQA { _dir = full ? "QA/full" : "QA/run" };
            Directory.CreateDirectory(qa._dir);
            Running = true;
            GameFlow.I.StartCoroutine(full ? qa.WalkFull() : qa.Walk());
            GameFlow.I.StartCoroutine(qa.Sample());
        }

        static void L(string s) { Log.AppendLine($"[{Time.time:F1}] {s}"); Report = Log.ToString(); }

        static Interactable Find(string id)
        {
            foreach (var i in Interactable.All) if (i && i.id == id && i.isActiveAndEnabled) return i;
            foreach (var i in Interactable.All) if (i && i.id == id) return i;
            return null;
        }

        static bool Live(string id)
        {
            foreach (var i in Interactable.All)
                if (i && i.id == id && i.IsLive != null && SafeLive(i)) return true;
            return false;
        }

        static bool SafeLive(Interactable i) { try { return i.IsLive(); } catch { return false; } }

        static string LiveList()
        {
            var sb = new StringBuilder();
            foreach (var i in Interactable.All) if (i && i.IsLive != null && SafeLive(i)) sb.Append(i.id).Append(' ');
            return sb.ToString();
        }

        static bool Ready => !InputGate.HoldBlocked && GameFlow.I.State == FlowState.Playing;

        IEnumerator WaitLive(string id, float max)
        {
            float t = 0; bool gazed = false;
            while (t < max)
            {
                if (GameFlow.I.State == FlowState.Paused) GameFlow.I.Resume();
                if (Ready && Live(id)) yield break;
                // the what-if choices only open after the hesitation, which is triggered by looking at them
                if (!gazed && t > 2f && Ready)
                {
                    var i = Find(id);
                    if (i && i.OnGazeFirst != null) { i.OnGazeFirst(); gazed = true; L("gaze " + id); }
                }
                t += Time.unscaledDeltaTime; yield return null;
            }
            L($"TIMEOUT {id} (gate [{InputGate.Describe()}], live: {LiveList()})");
        }

        public static bool Recording;

        IEnumerator Shot(string name)
        {
            if (Recording) yield break;   // stills hitch the frame; the movie is the record
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot($"{_dir}/{_shot++:000}_{name}.png");
        }

        /// Wait until the step is live, complete the hold, capture mid-action and settled frames.
        IEnumerator Step(string id, params float[] shots)
        {
            yield return WaitLive(id, 45f);
            if (!Live(id)) yield break;
            var i = Find(id);
            // look at it first, as a player must (the reticle has to be on it to hold)
            if (Player.PlayerRig.I && !InputGate.LookBlocked) { Player.PlayerRig.I.FocusOn(i.FocusPosition); yield return new WaitForSeconds(Recording ? 1.1f : 0.8f); }
            if (!Live(id)) { L($"{id} went inert while aiming"); yield break; }
            float t0 = Time.time;
            L($"hold {id}");
            i.OnHold?.Invoke();
            if (shots == null || shots.Length == 0) shots = new[] { 0.7f, 1.6f };
            foreach (var at in shots)
            {
                while (Time.time - t0 < at) yield return null;
                yield return Shot($"{id}_{at:F1}");
            }
            // settle: action finished and input open again
            float w = 0;
            while ((!Ready) && w < 40f) { if (GameFlow.I.State == FlowState.Paused) GameFlow.I.Resume(); w += Time.unscaledDeltaTime; yield return null; }
            L($"  {id} settled after {Time.time - t0:F1}s, room {GameStore.State.room}, live: {LiveList()}");
        }

        IEnumerator Begin()
        {
            Log.Clear();
            GameSettings.Data.languageChosen = true;
            while (GameFlow.I.State != FlowState.Title) yield return null;
            yield return Shot("title");
            GameFlow.I.Begin(false);
            yield return new WaitForSeconds(2.5f);
            yield return Shot("opening");
            _sampling = true;
        }

        IEnumerator Finish()
        {
            _sampling = false;
            _frames.Sort();
            if (_frames.Count > 0)
            {
                float avg = 0; foreach (var f in _frames) avg += f; avg /= _frames.Count;
                L($"frames {_frames.Count}: avg {avg * 1000f:F2} ms, p50 {_frames[_frames.Count / 2] * 1000f:F2}, p95 {_frames[(int)(_frames.Count * 0.95f)] * 1000f:F2}, p99 {_frames[(int)(_frames.Count * 0.99f)] * 1000f:F2}, worst {_frames[_frames.Count - 1] * 1000f:F2}");
            }
            L("QA walk complete");
            File.WriteAllText($"{_dir}/report.txt", Report);
            _done = true; Running = false;
            yield break;
        }

        IEnumerator Walk()
        {
            yield return Begin();
            yield return Step("Pen");
            yield return Step("Proof", 1.5f, 3.6f, 5.4f);
            yield return Step("Proof", 1.5f, 3.6f, 5.4f);
            yield return Step("Envelope", 1.5f, 3.6f, 5.4f);
            yield return Step("Envelope", 1.5f, 3.6f, 5.4f);
            yield return Finish();
        }

        IEnumerator WalkFull()
        {
            yield return Begin();
            // §4 the cell: pen down, the hub
            yield return Step("Pen", 0.4f, 1.0f);
            yield return Step("Page", 0.8f, 2.0f);           // the page refuses
            yield return Step("Lamp", 0.8f, 2.0f);           // warm hands at the lamp
            // §5 Berlin
            yield return Step("Proof", 1.5f, 3.6f, 5.4f);
            yield return Step("TopSheet", 0.8f, 2.0f);
            yield return Step("Slip", 0.8f, 2.0f);
            yield return Step("Drawer", 0.8f, 2.5f);         // what-if (cold)
            yield return Step("Drawer", 0.8f, 2.0f);         // route back
            yield return Step("Tray", 0.8f, 2.5f, 6.0f);     // commit, auto-return
            // §6 Hong Kong
            yield return Step("Envelope", 1.5f, 3.6f, 5.4f);
            yield return Step("Ledger", 0.8f, 2.0f);
            yield return Step("Letters", 0.8f, 2.0f);
            yield return Step("Bell", 0.8f, 2.5f);           // what-if
            yield return Step("Ledger", 0.8f, 2.0f);         // route back
            yield return Step("Bag", 0.8f, 2.5f, 6.0f);      // commit, auto-return
            // §7 the last line and the arrival
            yield return Step("Lid", 0.8f, 2.0f);
            yield return Step("Stove", 0.8f, 2.0f);          // the hollow
            yield return Step("Page", 0.8f, 2.5f, 5.0f);     // the last line
            yield return Step("Page", 0.8f, 2.0f);           // fold
            yield return Step("Stove", 0.8f, 2.0f);          // conceal
            yield return Step("Lid", 0.8f, 2.0f, 6.0f, 12.0f); // lid on → arrival
            yield return Step("Stove", 0.8f, 2.5f, 6.0f);    // hand it over
            yield return Step("Notebook", 0.8f, 2.0f);
            for (int k = 0; k < 7; k++) yield return Step("RecordNext", 0.6f);
            yield return Step("Pen", 0.8f, 2.0f);
            yield return Step("Pen", 0.8f, 2.0f);            // restart the afternoon (two holds)
            yield return new WaitForSeconds(3f);
            yield return Shot("end");
            yield return Finish();
        }

        IEnumerator Sample()
        {
            while (!_done) { if (_sampling) _frames.Add(Time.unscaledDeltaTime); yield return null; }
        }
    }
}
#endif
