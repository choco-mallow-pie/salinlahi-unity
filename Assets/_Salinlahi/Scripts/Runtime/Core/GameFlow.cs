using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Salinlahi.Hands;
using Salinlahi.Interaction;
using Salinlahi.Player;
using Salinlahi.Rooms;
using Salinlahi.Transitions;
using Salinlahi.Audio;
using Salinlahi.UI;

namespace Salinlahi.Core
{
    public enum FlowState { Boot, Title, Playing, Paused, Transition }

    /// Boot → title (over the live cell) → play. Loads the three rooms additively, owns travel
    /// between them, pause, and restarting the afternoon. One place for narrative hooks to listen.
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow I { get; private set; }
        public static readonly string[] RoomScenes = { "FortSantiago", "Berlin", "HongKong" };

        public Transform titleCameraPose;     // optional; otherwise derived from the cell
        public FlowState State { get; private set; } = FlowState.Boot;
        public RoomId CurrentRoom => GameStore.State.room;
        public bool RoomsReady { get; private set; }

        readonly Dictionary<RoomId, RoomDirector> _rooms = new Dictionary<RoomId, RoomDirector>();
        public RoomDirector Room(RoomId id) => _rooms.TryGetValue(id, out var r) ? r : null;
        readonly HashSet<RoomId> _visited = new HashSet<RoomId>();

        void Awake()
        {
            I = this;
            GameSettings.Load();
            GameSettings.ApplyDisplay();
            GameInput.Ensure();
#if UNITY_EDITOR
            Application.runInBackground = true;   // keep play mode ticking while the editor is unfocused (QA, MCP)
#else
            Application.runInBackground = false;
#endif
        }

        IEnumerator Start()
        {
            // rooms may already be open in the editor; otherwise load them additively
            foreach (var n in RoomScenes)
            {
                var sc = SceneManager.GetSceneByName(n);
                if (!sc.isLoaded)
                {
                    var op = SceneManager.LoadSceneAsync(n, LoadSceneMode.Additive);
                    if (op != null) while (!op.isDone) yield return null;
                }
            }
            yield return null;
            foreach (var d in FindObjectsByType<RoomDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None)) _rooms[d.id] = d;
            yield return null; // let directors bind in Start
            RoomsReady = true;
            RegisterBeds();
            bool resumed = GameStore.Load();
            if (!resumed) GameStore.NewGame();
            foreach (var r in _rooms.Values) r.ApplyState();
            EnterTitle();
        }

        void RegisterBeds()
        {
            var a = AudioDirector.I;
            if (!a) return;
            foreach (var bed in FindObjectsByType<AmbienceBed>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                a.RegisterBed(bed.room, bed.Source, bed.baseVolume);
        }

        // ------------------------------------------------------------------ title
        public void EnterTitle()
        {
            State = FlowState.Title;
            Time.timeScale = 1;
            InputGate.Clear();
            InputGate.Block("menu");
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var fort = Room(RoomId.FortSantiago);
            foreach (var r in _rooms.Values) r.OnExit();
            if (fort)
            {
                PlayerRig.I.SetAnchors(fort.seatEye, fort.standEye, true);
                PlayerRig.I.ForceOverride(TitlePose(fort), 1f);
            }
            ArmsController.I?.SetVisible(false);
            AudioDirector.I?.SetBedImmediate(RoomId.FortSantiago, 0.55f);
            AudioDirector.I?.SetBedImmediate(RoomId.Berlin, 0);
            AudioDirector.I?.SetBedImmediate(RoomId.HongKong, 0);
            AudioDirector.I?.PlayMusic("Music/title", 4f, 0.75f);
            UIRoot.I?.ShowTitle(GameStore.HasSave && GameStore.State.cell.phase != CellPhase.Arrival);
        }

        PoseTR TitlePose(RoomDirector fort)
        {
            if (titleCameraPose) return PoseTR.Of(titleCameraPose);
            var lamp = fort.T("FS_Lamp");
            var page = fort.T("FS_Page");
            Vector3 focus = Vector3.Lerp(lamp ? lamp.position + Vector3.up * 0.18f : fort.transform.position, page ? page.position : fort.transform.position, 0.35f);
            Vector3 fwd = Vector3.ProjectOnPlane(fort.seatEye.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 pos = focus - fwd * 0.95f - right * 0.55f + Vector3.up * 0.32f;
            return new PoseTR(pos, Quaternion.LookRotation(focus - pos, Vector3.up));
        }

        void Update()
        {
            if (State == FlowState.Title)
            {
                // a slow, breathing drift across the cell for the title backdrop
                var fort = Room(RoomId.FortSantiago);
                if (fort && PlayerRig.I)
                {
                    var p = TitlePose(fort);
                    float t = Time.unscaledTime;
                    bool rm = GameSettings.Data.reducedMotion;
                    p.pos += (rm ? 0 : 1) * (fort.transform.right * Mathf.Sin(t * 0.07f) * 0.06f + Vector3.up * Mathf.Sin(t * 0.11f) * 0.015f);
                    PlayerRig.I.ForceOverride(p, 1f);
                }
            }
            if (State == FlowState.Playing && GameInput.Pause.WasPressedThisFrame() && !InputGate.Has("transition")) Pause();
            else if (State == FlowState.Paused && GameInput.Pause.WasPressedThisFrame() && UIRoot.I && UIRoot.I.CanBackOutOfPause()) Resume();
            if (State == FlowState.Playing && GameInput.ToggleStance.WasPressedThisFrame() && !InputGate.Has("transition")) PlayerRig.I.ToggleStance();
            if (State == FlowState.Playing && Cursor.lockState != CursorLockMode.Locked && Application.isFocused && UnityEngine.InputSystem.Mouse.current != null
                && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                LockCursor();
        }

        static void LockCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

        /// Begin (new) or continue. Language is chosen before the first hold.
        public void Begin(bool continueSave)
        {
            if (!continueSave) { GameStore.NewGame(); foreach (var r in _rooms.Values) r.ApplyState(); }
            StartCoroutine(BeginRoutine());
        }

        IEnumerator BeginRoutine()
        {
            if (!GameSettings.Data.languageChosen)
            {
                bool chosen = false;
                UIRoot.I.ShowLanguageChoice(() => chosen = true);
                while (!chosen) yield return null;
            }
            UIRoot.I.HideMenus();
            AudioDirector.I?.StopMusic(3f);
            State = FlowState.Transition;
            var room = Room(GameStore.State.room) ?? Room(RoomId.FortSantiago);
            // glide from the title view into the seat
            PlayerRig.I.SetAnchors(room.seatEye, room.standEye, true);
            if (room is FortSantiagoDirector fd && GameStore.State.cell.phase == CellPhase.Arrival)
                PlayerRig.I.FocusOn(room.T("FS_Page").position, true);
            else PlayerRig.I.SetLook(0, 18, true);
            ArmsController.I?.SetVisible(true);
            room.PlaceIdleHands(true);
            PlayerRig.I.ReleaseOverride(GameSettings.Data.reducedMotion ? 6f : 1.4f);
            AudioDirector.I?.FadeBed(room.id, GameStore.State.cell.phase == CellPhase.Arrival && room.id == RoomId.FortSantiago ? 0.0f : 1f, 2f);
            InputGate.Unblock("menu");
            LockCursor();
            yield return new WaitForSeconds(1.6f);
            State = FlowState.Playing;
            EnterRoom(room.id, true);
            if (room is FortSantiagoDirector f && GameStore.State.cell.phase == CellPhase.Arrival) StartCoroutine(f.Opening());
        }

        void EnterRoom(RoomId id, bool first)
        {
            GameStore.State.room = id;
            GameStore.Save();
            bool firstVisit = !_visited.Contains(id);
            _visited.Add(id);
            var r = Room(id);
            if (GazeInteractor.I) GazeInteractor.I.ActiveRoom = id;
            r?.OnEnter(firstVisit);
            RoomGrade.SetActive(id);
        }

        // ------------------------------------------------------------------ travel
        public void Travel(RoomId from, RoomId to)
        {
            if (State == FlowState.Transition) return;
            StartCoroutine(TravelRoutine(from, to));
        }

        IEnumerator TravelRoutine(RoomId from, RoomId to)
        {
            State = FlowState.Transition;
            var a = Room(from); var b = Room(to);
            Transform propOut, propIn; MatchProp kind; string cue; bool entering = from == RoomId.FortSantiago;
            if (from == RoomId.Berlin || to == RoomId.Berlin)
            {
                kind = MatchProp.Proof;
                propOut = from == RoomId.Berlin ? BerlinDirector.I.Proof : a.T("FS_Proof");
                propIn = to == RoomId.Berlin ? BerlinDirector.I.Proof : b.T("FS_Proof");
                cue = to == RoomId.Berlin ? "SFX/AUD_BER_TRAM" : "SFX/AUD_FS_SENTRY";
            }
            else
            {
                kind = MatchProp.Envelope;
                propOut = from == RoomId.HongKong ? a.T("HK_Envelope") : a.T("FS_Envelope");
                propIn = to == RoomId.HongKong ? b.T("HK_Envelope") : b.T("FS_Envelope");
                cue = to == RoomId.HongKong ? "SFX/AUD_HK_WHISTLE" : "SFX/AUD_FS_SENTRY";
            }
            var arms = ArmsController.I;
            // hands settle to rest during the dolly
            if (arms) { if (!arms.R.scripted) arms.R.anticipation = 0; if (!arms.L.scripted) arms.L.anticipation = 0; }
            UIRoot.I?.ClearTransient();
            AudioDirector.I?.FadeOutCue(0.8f);
            yield return MatchShotDirector.I.Run(propOut, propIn, kind, entering, cue,
                () => b.seatEye,
                () =>
                {
                    a.OnExit();
                    if (arms) arms.SetVisible(false);
                    b.PlaceIdleHands(true);
                    GameStore.Write("room", s => s.room = to);
                },
                () =>
                {
                    StartCoroutine(HandsSettleIn(b));
                    EnterRoom(to, false);
                    if (to == RoomId.FortSantiago && b is FortSantiagoDirector fd) fd.OnReturned(from);
                },
                from, to);
            State = FlowState.Playing;
        }

        IEnumerator HandsSettleIn(RoomDirector room)
        {
            var arms = ArmsController.I;
            if (!arms) yield break;
            // the hands come to the desk from below the frame rather than appearing
            var restR = arms.R.rest; var restL = arms.L.rest;
            var lowR = restR; lowR.pos += Vector3.down * 0.22f - room.seatEye.forward * 0.18f;
            var lowL = restL; lowL.pos += Vector3.down * 0.22f - room.seatEye.forward * 0.18f;
            arms.R.smooth = lowR; arms.L.smooth = lowL;
            arms.R.rig.SetTarget(lowR, arms.R.idleSocket); arms.L.rig.SetTarget(lowL, arms.L.idleSocket);
            yield return null;
            arms.SetVisible(true);
        }

        // ------------------------------------------------------------------ pause / restart / quit
        public void Pause()
        {
            if (State != FlowState.Playing) return;
            State = FlowState.Paused;
            Time.timeScale = 0;
            AudioListener.pause = true;
            InputGate.Block("menu");
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            UIRoot.I?.ShowPause();
        }

        public void Resume()
        {
            if (State != FlowState.Paused) return;
            UIRoot.I?.HideMenus();
            Time.timeScale = 1;
            AudioListener.pause = false;
            InputGate.Unblock("menu");
            State = FlowState.Playing;
            LockCursor();
        }

        public void QuitToTitle()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            AudioDirector.I?.StopCue();
            GameStore.Save();
            EnterTitle();
        }

        public IEnumerator RestartAfternoon()
        {
            AudioDirector.I?.StopCue();
            yield return UIRoot.I.FadeBlack(1f, 0.6f);
            GameStore.NewGame();
            _visited.Clear();
            foreach (var r in _rooms.Values) { r.OnExit(); r.ApplyState(); }
            foreach (var bedRoom in new[] { RoomId.Berlin, RoomId.HongKong }) AudioDirector.I?.SetBedImmediate(bedRoom, 0);
            AudioDirector.I?.SetBedImmediate(RoomId.FortSantiago, 0);
            var fort = Room(RoomId.FortSantiago) as FortSantiagoDirector;
            PlayerRig.I.SetAnchors(fort.seatEye, fort.standEye, true);
            fort.PlaceIdleHands(true);
            EnterRoom(RoomId.FortSantiago, true);
            yield return fort.Opening();
            yield return UIRoot.I.FadeBlack(0f, 0.8f);
        }

        public void RestartFromMenu()
        {
            Time.timeScale = 1; AudioListener.pause = false;
            UIRoot.I?.HideMenus();
            InputGate.Unblock("menu");
            State = FlowState.Playing;
            LockCursor();
            StartCoroutine(RestartAfternoon());
        }

        public void Exit()
        {
            GameStore.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnApplicationFocus(bool focus)
        {
#if !UNITY_EDITOR
            if (!focus && State == FlowState.Playing) Pause();   // the editor loses focus constantly; only the player pauses
#endif
        }
    }
}
