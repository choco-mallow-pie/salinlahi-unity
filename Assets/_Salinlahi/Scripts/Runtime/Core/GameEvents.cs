using System;

namespace Salinlahi.Core
{
    /// Integration hooks for the narrative / education team. Everything the foundation does is
    /// announced here, so story beats, clue collection, the notebook and the final passage can be
    /// layered on without editing the foundation.
    public static class GameEvents
    {
        /// A prop received a completed hold. (roomId, propId, operation) e.g. (Berlin, "TopSheet", "Lift").
        public static event Action<RoomId, string, string> HoldCompleted;
        /// A prop's physical action finished and its state was written. Same signature.
        public static event Action<RoomId, string, string> ActionCompleted;
        /// A short tap (no state change).
        public static event Action<RoomId, string> Tapped;
        /// A hold was cancelled before completing.
        public static event Action<RoomId, string> HoldCancelled;
        /// Room fully entered (camera released, input returned).
        public static event Action<RoomId> RoomEntered;
        /// Match transition started (from, to, propId).
        public static event Action<RoomId, RoomId, string> TransitionStarted;
        /// Voice cue started / finished (cueId).
        public static event Action<string> CueStarted, CueFinished;
        /// Gaze settled on a prop for half a second (label shown).
        public static event Action<RoomId, string> Gazed;
        /// Idle hint fired.
        public static event Action<RoomId> IdleHint;
        /// The game asked for the record (notebook) to be shown.
        public static event Action RecordOffered;

        public static void RaiseHold(RoomId r, string p, string op) => HoldCompleted?.Invoke(r, p, op);
        public static void RaiseAction(RoomId r, string p, string op) => ActionCompleted?.Invoke(r, p, op);
        public static void RaiseTap(RoomId r, string p) => Tapped?.Invoke(r, p);
        public static void RaiseCancel(RoomId r, string p) => HoldCancelled?.Invoke(r, p);
        public static void RaiseRoomEntered(RoomId r) => RoomEntered?.Invoke(r);
        public static void RaiseTransition(RoomId a, RoomId b, string p) => TransitionStarted?.Invoke(a, b, p);
        public static void RaiseCueStarted(string c) => CueStarted?.Invoke(c);
        public static void RaiseCueFinished(string c) => CueFinished?.Invoke(c);
        public static void RaiseGazed(RoomId r, string p) => Gazed?.Invoke(r, p);
        public static void RaiseIdleHint(RoomId r) => IdleHint?.Invoke(r);
        public static void RaiseRecordOffered() => RecordOffered?.Invoke();
    }
}
