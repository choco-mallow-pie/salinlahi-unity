using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Salinlahi.Core
{
    // Mirrors the screenplay's state object (§2) one-to-one. State is written only when a hand
    // finishes moving (an action's completion callback), never by a timer.
    public enum CellPhase { Arrival, Hub, Final, Handed }
    public enum PenState { Hand, Rest }
    public enum PageState { Open, Complete, Folded, Hidden }
    public enum LidState { On, Off }
    public enum ProofState { P0, P1, P2 }
    public enum EnvelopeState { E0, E1, E2 }
    public enum RoomId { FortSantiago, Berlin, HongKong }

    [Serializable]
    public class StoveState
    {
        public LidState lid = LidState.On;
        public bool hollowSeen;
        public bool holds;
        public bool here = true;
    }

    [Serializable]
    public class CellState
    {
        public CellPhase phase = CellPhase.Arrival;
        public PenState pen = PenState.Hand;
        public PageState page = PageState.Open;
        public StoveState stove = new StoveState();
        public ProofState proof = ProofState.P0;
        public EnvelopeState envelope = EnvelopeState.E0;
        public bool notebookOpen;
        public int notebookPage;
        public bool restartArmed;     // first of the two pen holds after the ending
    }

    [Serializable]
    public class MemoryState
    {
        public bool lifted;
        public bool examined;
        public bool whatIf;
        public bool done;
        public bool hesitationHeard; // B04 / H04 heard (cue gating)
    }

    [Serializable]
    public class GameState
    {
        public CellState cell = new CellState();
        public MemoryState berlin = new MemoryState();
        public MemoryState hongKong = new MemoryState();
        public List<string> heard = new List<string>();
        public RoomId room = RoomId.FortSantiago;
        public int version = 1;

        public bool Heard(string cue) => heard.Contains(cue);
        public void MarkHeard(string cue) { if (!heard.Contains(cue)) heard.Add(cue); }
        public MemoryState Memory(RoomId id) => id == RoomId.Berlin ? berlin : hongKong;

        /// Light state L0..L5 from the screenplay, derived only from state (never a clock).
        public int CellLight
        {
            get
            {
                if (!cell.stove.here) return 5;
                if (cell.page == PageState.Hidden && cell.stove.lid == LidState.On) return 4;
                if (cell.page == PageState.Folded || cell.page == PageState.Hidden) return 3;
                int done = (berlin.done ? 1 : 0) + (hongKong.done ? 1 : 0);
                return done == 2 ? 2 : done;
            }
        }
    }

    /// Single source of truth + change notifications + persistence.
    /// The narrative team subscribes to Changed / StateWritten rather than polling.
    public static class GameStore
    {
        public static GameState State { get; private set; } = new GameState();
        public static event Action<string> Changed;          // key describing what changed, e.g. "cell.stove.lid"
        public static event Action Reset;

        static string SavePath => Path.Combine(Application.persistentDataPath, "salinlahi_save.json");

        public static void Write(string key, Action<GameState> mutate)
        {
            mutate(State);
            Save();
            Changed?.Invoke(key);
        }

        public static void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(State, true)); }
            catch (Exception e) { Debug.LogWarning($"[Salinlahi] Save failed: {e.Message}"); }
        }

        public static bool HasSave => File.Exists(SavePath);

        public static bool Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return false;
                var s = JsonUtility.FromJson<GameState>(File.ReadAllText(SavePath));
                if (s == null) return false;
                State = s;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Salinlahi] Load failed: {e.Message}");
                return false;
            }
        }

        public static void NewGame()
        {
            State = new GameState();
            Save();
            Reset?.Invoke();
            Changed?.Invoke("*");
        }

        public static void DeleteSave()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); } catch { }
        }
    }
}
