using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Salinlahi.Core;
using Salinlahi.Hands;
using Salinlahi.Interaction;
using Salinlahi.Audio;
using Salinlahi.Player;

namespace Salinlahi.Rooms
{
    /// INT. DEATH CELL, FORT SANTIAGO — 29 December 1896 (screenplay §4 and §7).
    public class FortSantiagoDirector : RoomDirector
    {
        [Header("Materials swapped by state")]
        public Material pageOpenFront, pageCompleteFront, lastLineInk;
        public Material proofFront, proofFrontMarked;
        public Texture[] recordPagesEn = new Texture[8], recordPagesFil = new Texture[8];
        public Material recordPageMat;

        Transform pen, penRest, page, proof, envelope, stove, lid, lamp, flame, notebook, nbCover, nbTape, nbLeaf;
        Transform plateCover, door, paleRing, pageFolded, inkwell;
        Light sun, lampLight, fill, doorLight, hollowGlow;
        Transform shaft;
        Transform[] figures;
        HandRig relR, relL;
        Transform relRoot;
        LastLineReveal _reveal;
        PaperFolder _folder;
        Vector3 _fwd, _right;
        float _top;
        PoseTR _lidHome, _stoveHome, _proofHome, _envHome, _pageHome, _penRestPose;
        int _lightState = -1;
        bool _openingDone, _arrivalPlaying, _handedSilenceDone;
        Coroutine _lightRoutine;

        public static FortSantiagoDirector I { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            I = this;
            id = RoomId.FortSantiago;
            hintKey = "T04"; cardKey = "T01";
        }

        void Start()
        {
            pen = T("FS_Pen"); penRest = T("FS_PenRest"); page = T("FS_Page"); proof = T("FS_Proof"); envelope = T("FS_Envelope");
            stove = T("FS_Stove"); lid = T("FS_StoveLid"); lamp = T("FS_Lamp"); flame = T("FS_LampFlame"); inkwell = T("FS_Inkwell");
            notebook = T("FS_Notebook"); nbCover = T("FS_NotebookCover"); nbTape = T("FS_NotebookTape"); nbLeaf = T("FS_NotebookLeaf");
            plateCover = T("FS_PlateCover"); door = T("FS_Door"); paleRing = T("FS_PaleRing"); pageFolded = T("FS_PageFolded");
            sun = T("FS_Sun")?.GetComponent<Light>(); lampLight = T("FS_LampLight")?.GetComponent<Light>();
            fill = T("FS_Fill")?.GetComponent<Light>(); doorLight = T("FS_DoorLight")?.GetComponent<Light>();
            hollowGlow = T("FS_HollowGlow")?.GetComponent<Light>();
            shaft = T("FS_SunShaft");
            figures = new[] { T("FS_FamilyFigure0"), T("FS_FamilyFigure1"), T("FS_FamilyFigure2") };
            relRoot = T("RelativeArms");
            if (relRoot)
            {
                foreach (var r in relRoot.GetComponentsInChildren<HandRig>(true)) { if (r.isRight) relR = r; else relL = r; }
                relRoot.gameObject.SetActive(false);
            }
            _fwd = Vector3.ProjectOnPlane(seatEye.forward, Vector3.up).normalized;
            _right = Vector3.Cross(Vector3.up, _fwd);
            _top = page.position.y;
            _lidHome = PoseTR.Of(lid);
            _stoveHome = PoseTR.Of(stove);
            _proofHome = PoseTR.Of(proof);
            _envHome = PoseTR.Of(envelope);
            _pageHome = PoseTR.Of(page);
            _penRestPose = PenRestPose();
            if (pageFolded) pageFolded.gameObject.SetActive(false);
            if (paleRing) paleRing.gameObject.SetActive(false);
            if (lastLineInk) _reveal = LastLineReveal.Create(page, lastLineInk, new Vector2(0.050f, 0.120f), new Vector2(0.8947f, 0.1658f));
            BindProps();
        }

        // ------------------------------------------------------------------ bindings
        void BindProps()
        {
            var st = S;
            Bind("FS_Pen", "Pen", null, true,
                () => S.cell.pen == PenState.Hand && S.cell.phase == CellPhase.Arrival || S.cell.phase == CellPhase.Handed,
                () => { if (S.cell.phase == CellPhase.Arrival) Run(PenDown(), "Pen", "PenDown"); else Run(RestartPen(), "Pen", "Restart"); },
                () => { Snd?.Play("SFX/nib_tick", pen.position, 0.5f); },
                () => Grip(pen.position + Vector3.up * 0.03f, _fwd, 30f), Poses.PenTripod);
            props["Pen"].Label = () => S.cell.phase == CellPhase.Handed ? Loc.Get("T23") : "";

            Bind("FS_Page", "Page", null, true,
                () => S.cell.phase == CellPhase.Hub || (S.cell.phase == CellPhase.Final && (S.cell.page == PageState.Open || S.cell.page == PageState.Complete)),
                () =>
                {
                    if (S.cell.phase == CellPhase.Hub) Run(PageRefusal(), "Page", "Refuse");
                    else if (S.cell.page == PageState.Open) Run(WriteLastLine(), "Page", "Write");
                    else Run(FoldPage(), "Page", "Fold");
                },
                () => StartCoroutine(Nudge(page, _fwd, 6f, 0.4f, page.position + _right * 0.0475f)),
                () => Grip(page.position + Vector3.up * 0.04f - _fwd * 0.03f, _fwd, 25f), Poses.Flat);

            Bind("FS_Proof", "Proof", null, false, () => S.cell.phase != CellPhase.Arrival && (S.cell.phase != CellPhase.Final || S.cell.page != PageState.Hidden || S.cell.stove.lid != LidState.On),
                () => Run(TakeProof(), "Proof", "Travel"),
                () => StartCoroutine(Nudge(proof, _right, 7f, 0.4f, proof.position)),
                () => Grip(proof.position + Vector3.up * 0.04f - _fwd * 0.05f, _fwd + _right * 0.3f, 30f), Poses.PinchPaper);
            props["Proof"].Label = () => Loc.Get(S.cell.proof == ProofState.P2 ? "T12" : "T09");

            Bind("FS_Envelope", "Envelope", null, true, () => S.cell.phase != CellPhase.Arrival && (S.cell.phase != CellPhase.Final || S.cell.page != PageState.Hidden || S.cell.stove.lid != LidState.On),
                () => Run(TakeEnvelope(), "Envelope", "Travel"),
                () => { Snd?.Play("SFX/paper_touch_1", envelope.position, 0.4f); },
                () => Grip(envelope.position + Vector3.up * 0.04f - _fwd * 0.04f, _fwd - _right * 0.3f, 30f), Poses.Open);
            props["Envelope"].Label = () => Loc.Get(S.cell.envelope == EnvelopeState.E2 ? "T13" : "T10");

            Bind("FS_StoveLid", "Lid", null, true, LidLive, () => Run(S.cell.stove.lid == LidState.On ? LidOff() : LidOn(), "Lid", "Lid"),
                () => { Snd?.Play("SFX/brass_tick", lid.position, 0.5f); StartCoroutine(Rattle(lid, 0.0008f, 0.15f)); },
                () => Grip(lid.position + Vector3.up * 0.06f - _fwd * 0.04f, _fwd, 45f), Poses.LidPinch);

            Bind("FS_Stove", "Stove", null, true, StoveLive, StoveHold,
                () => { Snd?.Play("SFX/prong_ring", stove.position, 0.35f); },
                () => Grip(stove.position + Vector3.up * 0.06f - _fwd * 0.08f, _fwd, 20f), Poses.Cylinder);

            Bind("FS_Lamp", "Lamp", null, false, () => S.cell.phase == CellPhase.Hub || S.cell.phase == CellPhase.Final,
                () => Run(WarmAtLamp(), "Lamp", "Warm"),
                () => StartCoroutine(FlameLean()),
                () => Grip(lamp.position + Vector3.up * 0.25f - _fwd * 0.12f, _fwd + _right * 0.4f, -10f), Poses.Warm);

            Bind("FS_Plate", "Plate", null, true, () => false, () => { },
                () => { Snd?.Play("SFX/tin_rattle", plateCover.position, 0.5f); StartCoroutine(Rattle(plateCover, 0.0015f, 0.25f)); });

            Bind("FS_Notebook", "Notebook", "T14", true, () => S.cell.phase == CellPhase.Handed && _handedSilenceDone,
                () => Run(S.cell.notebookOpen ? CloseNotebook() : OpenNotebook(), "Notebook", "Record"),
                () => { Snd?.Play("SFX/cloth_tick", notebook.position, 0.3f); },
                () => Grip(notebook.position + Vector3.up * 0.05f - _fwd * 0.06f, _fwd, 25f), Poses.Flat);
            props["Notebook"].Label = () => _handedSilenceDone ? Loc.Get("T14") : "";
        }

        bool LidLive()
        {
            var c = S.cell;
            if (c.phase == CellPhase.Hub) return true;
            if (c.phase != CellPhase.Final) return false;
            if (c.page == PageState.Hidden) return c.stove.lid == LidState.Off;          // close over the page
            return true;
        }

        bool StoveLive()
        {
            var c = S.cell;
            if (c.phase == CellPhase.Hub) return c.stove.lid == LidState.Off && !c.stove.hollowSeen;
            if (c.phase != CellPhase.Final) return false;
            if (c.stove.lid == LidState.Off && !c.stove.hollowSeen) return true;
            if (c.stove.lid == LidState.Off && c.page == PageState.Folded) return true;
            if (c.stove.lid == LidState.On && c.stove.holds && _arrivalReady) return true;
            return false;
        }

        void StoveHold()
        {
            var c = S.cell;
            if (c.stove.lid == LidState.Off && !c.stove.hollowSeen) Run(ExamineHollow(), "Stove", "Examine");
            else if (c.page == PageState.Folded) Run(Conceal(), "Stove", "Conceal");
            else if (_arrivalReady) Run(GiveStove(), "Stove", "Give");
        }

        protected override IEnumerable<Interactable> NextUsable()
        {
            var c = S.cell;
            if (c.phase == CellPhase.Arrival) { yield return props["Pen"]; yield break; }
            if (c.phase == CellPhase.Handed) { yield return props["Notebook"]; yield break; }
            if (c.phase == CellPhase.Final)
            {
                if (c.page == PageState.Open || c.page == PageState.Complete) yield return props["Page"];
                else if (c.page == PageState.Folded) yield return c.stove.lid == LidState.On ? props["Lid"] : props["Stove"];
                else yield return c.stove.lid == LidState.Off ? props["Lid"] : props["Stove"];
                yield break;
            }
            if (!S.berlin.done) yield return props["Proof"];
            if (!S.hongKong.done) yield return props["Envelope"];
        }

        protected override bool HintAllowed() => _openingDone && !_arrivalPlaying && !(S.cell.phase == CellPhase.Final && _finalQuiet);

        // ------------------------------------------------------------------ state → world
        public override void ApplyState()
        {
            var c = S.cell;
            // pen
            if (c.pen == PenState.Rest || c.phase != CellPhase.Arrival) { pen.SetParent(transform, true); pen.SetPositionAndRotation(_penRestPose.pos, _penRestPose.rot); }
            // proof / envelope
            proof.SetPositionAndRotation(_proofHome.pos, _proofHome.rot);
            if (c.proof != ProofState.P0) { var sq = Squared(proof, _proofHome, true); proof.SetPositionAndRotation(sq.pos, sq.rot); }
            SetProofMarked(c.proof == ProofState.P2);
            envelope.SetPositionAndRotation(_envHome.pos, _envHome.rot);
            if (c.envelope != EnvelopeState.E0) { var sq = Squared(envelope, _envHome, false); envelope.SetPositionAndRotation(sq.pos, sq.rot); }
            // lid / stove
            stove.gameObject.SetActive(c.stove.here);
            stove.SetPositionAndRotation(_stoveHome.pos, _stoveHome.rot);
            if (c.stove.lid == LidState.Off) { var p = LidAsidePose(); lid.SetParent(transform, true); lid.SetPositionAndRotation(p.pos, p.rot); }
            else { lid.SetParent(stove, true); var p = c.stove.holds ? LidSeatedPose() : _lidHome; lid.SetPositionAndRotation(p.pos, p.rot); }
            if (paleRing) paleRing.gameObject.SetActive(!c.stove.here);
            // page
            page.gameObject.SetActive(c.page == PageState.Open || c.page == PageState.Complete);
            SetPageComplete(c.page != PageState.Open);
            if (pageFolded)
            {
                pageFolded.gameObject.SetActive(c.page == PageState.Folded || (c.page == PageState.Hidden && !c.stove.holds));
                if (c.page == PageState.Folded) { var p = FoldedBesideStove(); pageFolded.SetParent(transform, true); pageFolded.SetPositionAndRotation(p.pos, p.rot); }
            }
            // door & family
            if (door) door.localRotation = _doorClosed;
            foreach (var f in figures) if (f) f.gameObject.SetActive(false);
            if (relRoot) relRoot.gameObject.SetActive(false);
            if (doorLight) doorLight.intensity = 0;
            _handedSilenceDone = c.phase == CellPhase.Handed;
            SetNotebookOpen(c.notebookOpen, true);
            ApplyLight(S.CellLight, true);
        }

        Quaternion _doorClosed = Quaternion.identity;
        bool _doorInit;
        bool _arrivalReady;
        bool _finalQuiet;

        public override void OnEnter(bool firstVisit)
        {
            if (!_doorInit && door) { _doorClosed = door.localRotation; _doorInit = true; }
            base.OnEnter(firstVisit);
            if (S.cell.phase == CellPhase.Final && S.cell.page == PageState.Hidden && S.cell.stove.lid == LidState.On && S.cell.stove.here && !_arrivalReady)
                StartCoroutine(Arrival());
        }

        /// Called by GameFlow when the camera has been released back into the cell.
        public void OnReturned(RoomId from)
        {
            var c = S.cell;
            if (from == RoomId.Berlin && S.berlin.done && c.proof != ProofState.P2) GameStore.Write("cell.proof", s => s.cell.proof = ProofState.P2);
            if (from == RoomId.HongKong && S.hongKong.done && c.envelope != EnvelopeState.E2) GameStore.Write("cell.envelope", s => s.cell.envelope = EnvelopeState.E2);
            SetProofMarked(S.cell.proof == ProofState.P2);
            ApplyLight(S.CellLight, false);
            if (S.berlin.done && S.hongKong.done && c.phase == CellPhase.Hub)
            {
                GameStore.Write("cell.phase", s => s.cell.phase = CellPhase.Final);
                StartCoroutine(FinalQuiet());
            }
        }

        IEnumerator FinalQuiet()
        {
            _finalQuiet = true;              // "for seven seconds the room asks for nothing"
            yield return new WaitForSeconds(7f);
            _finalQuiet = false;
        }

        public override void PlaceIdleHands(bool snap)
        {
            if (!Arms) return;
            Vector3 pc = _pageHome.pos;
            Arms.SeatForward = _fwd;
            var restL = Grip(pc - _right * 0.19f - _fwd * 0.10f + Vector3.up * 0.028f, _fwd + _right * 0.35f, 8f, 8f);
            var restR = Grip(pc + _right * 0.20f - _fwd * 0.11f + Vector3.up * 0.028f, _fwd - _right * 0.30f, 8f, -8f);
            Arms.SetRest(false, restL, Poses.Relaxed, HandRig.Socket.Grip, snap);
            if (S.cell.pen == PenState.Hand && S.cell.phase == CellPhase.Arrival)
            {
                var penPose = WritingPenPose(0.35f);
                Arms.SetRest(true, penPose, Poses.PenTripod, HandRig.Socket.Pen, snap);
                if (snap) StartCoroutine(AttachPenNextFrame());
            }
            else Arms.SetRest(true, restR, Poses.Relaxed, HandRig.Socket.Grip, snap);
        }

        IEnumerator AttachPenNextFrame()
        {
            yield return null; yield return null;
            var s = Arms.R.rig.PenSocket;
            // pen sits in the tripod: nib down toward the page, shaft over the knuckle
            pen.SetPositionAndRotation(s.position, PenInHandRotation(s));
            Arms.Attach(pen, true, HandRig.Socket.Pen);
        }

        Quaternion PenInHandRotation(Transform socket)
        {
            Vector3 penAxis = LongAxisLocal(pen);
            Vector3 nibDir = (-socket.up * 0.85f + socket.forward * 0.55f).normalized;     // toward the page, ahead of the fingers
            // pen's +long axis points from nib to the tail: tail goes back over the hand
            Quaternion q = Quaternion.FromToRotation(pen.rotation * penAxis, -nibDir) * pen.rotation;
            return q;
        }

        /// Socket pose of the pen grip while writing at progress u along the last line.
        PoseTR WritingPenPose(float u)
        {
            Vector3 p = _reveal ? _reveal.PenPointWorld(u) : _pageHome.pos;
            return Grip(p + Vector3.up * 0.030f - _fwd * 0.015f + _right * 0.01f, _fwd - _right * 0.35f, 35f, -12f);
        }

        // ------------------------------------------------------------------ opening (row 1–5)
        public IEnumerator Opening()
        {
            InputGate.Block("cinematic");
            if (Arms) Arms.SetVisible(true);
            PlayerRig.I?.FocusOn(_pageHome.pos + _right * 0.05f, true);
            Card("T00", -1f);   // persistent until the first input
            _openingDone = false;
            yield return null;
            InputGate.Unblock("cinematic");  // looking is free; the only live thing is the pen
        }

        IEnumerator PenDown()
        {
            Card(null, 0f);
            InputGate.Block("cinematic");
            Arms.Claim(true);
            var rest = _penRestPose;
            // above the rest, then down onto the cradles
            var above = new PoseTR(rest.pos + Vector3.up * 0.035f, rest.rot);
            yield return Arms.Move(true, () => Arms.SocketForProp(pen, true, HandRig.Socket.Pen, above), HandRig.Socket.Pen, Poses.PenTripod, 0.55f, 0.03f);
            yield return Arms.Move(true, () => Arms.SocketForProp(pen, true, HandRig.Socket.Pen, rest), HandRig.Socket.Pen, Poses.PenTripod, 0.28f, 0f);
            Arms.Detach(pen, transform);
            Snd?.Play("SFX/pen_down", pen.position, 0.8f);
            GameStore.Write("cell.pen", s => s.cell.pen = PenState.Rest);
            PlaceIdleHands(false);
            StartCoroutine(Arms.Retract(true, 0.7f));
            // sound opens under it over 1.5 s
            Snd?.FadeBed(RoomId.FortSantiago, 1f, 1.5f);
            // his eyes lift from the page to the room in 2 s
            yield return new WaitForSeconds(0.25f);
            PlayerRig.I?.FocusOn(_pageHome.pos + _fwd * 1.6f + Vector3.up * 0.75f);
            yield return new WaitForSeconds(1.8f);
            InputGate.Unblock("cinematic");
            Card("T01", 4f);
            StartCoroutine(OpeningBeats());
        }

        IEnumerator OpeningBeats()
        {
            // 0:03 F01 · 0:10 sentry · 0:14 F02 · 0:22 hub
            yield return new WaitForSeconds(1.0f);
            bool f01 = false; Snd?.Cue("F01", false, () => f01 = true);
            yield return new WaitForSeconds(7f);
            Snd?.Play("SFX/AUD_FS_SENTRY", door ? door.position : transform.position, 0.9f, Bus.Sfx, 1f, 1f, 18f);
            while (!f01) yield return null;
            yield return new WaitForSeconds(1.2f);
            bool f02 = false; Snd?.Cue("F02", false, () => f02 = true);
            // on "eaten" his right hand travels an inch toward the stove, and stops
            yield return new WaitForSeconds(3.6f);
            if (Arms && Arms.Claim(true))
            {
                var inch = Arms.R.rest; inch.pos += (_stoveHome.pos - inch.pos).normalized * 0.03f;
                yield return Arms.Move(true, () => inch, HandRig.Socket.Grip, Poses.Relaxed, 0.6f, 0.005f);
                yield return Arms.Hold(true, () => inch, HandRig.Socket.Grip, Poses.Relaxed, 0.8f);
                yield return Arms.Retract(true, 0.9f);
            }
            while (!f02) yield return null;
            GameStore.Write("cell.phase", s => s.cell.phase = CellPhase.Hub);
            _openingDone = true;
        }

        public void SkipToHub()
        {
            _openingDone = true;
            if (S.cell.phase == CellPhase.Arrival) GameStore.Write("cell.phase", s => { s.cell.phase = CellPhase.Hub; s.cell.pen = PenState.Rest; });
        }

        // ------------------------------------------------------------------ hub actions
        IEnumerator PageRefusal()
        {
            Arms.Claim(true);
            var toPen = Grip(_penRestPose.pos + Vector3.up * 0.05f - _fwd * 0.03f, _fwd, 30f);
            yield return Arms.Move(true, () => toPen, HandRig.Socket.Pinch, Poses.Hover, 0.6f, 0.02f);
            yield return new WaitForSeconds(0.35f);
            var flat = Grip(_pageHome.pos + Vector3.up * 0.012f - _fwd * 0.02f, _fwd - _right * 0.2f, 4f);
            yield return Arms.Move(true, () => flat, HandRig.Socket.Palm, Poses.Flat, 0.7f, 0.015f);
            Snd?.Play("SFX/paper_touch_1", _pageHome.pos, 0.35f);
            yield return Arms.Hold(true, () => flat, HandRig.Socket.Palm, Poses.Flat, 1.4f);
            yield return Arms.Retract(true, 0.7f);
        }

        IEnumerator WarmAtLamp()
        {
            if (_holdingFolded) yield break;   // left hand is holding the folded page
            Arms.Claim(false);
            Vector3 glass = lamp.position + Vector3.up * 0.25f;
            Vector3 toGlass = (glass - (Eye + Vector3.down * 0.3f));
            var palm = new PoseTR(glass - Vector3.ProjectOnPlane(toGlass, Vector3.up).normalized * 0.07f,
                                  Quaternion.LookRotation(Vector3.up * 0.9f + _right * 0.1f, -Vector3.ProjectOnPlane(toGlass, Vector3.up).normalized));
            yield return Arms.Move(false, () => palm, HandRig.Socket.Palm, Poses.Warm, 0.9f, 0.03f);
            yield return Arms.Hold(false, () => palm, HandRig.Socket.Palm, Poses.Warm, 1.6f);
            yield return Arms.Retract(false, 0.8f);
        }

        IEnumerator FlameLean()
        {
            if (!flame) yield break;
            var r0 = flame.localRotation;
            for (float k = 0; k < 1; k += Time.deltaTime / 0.8f)
            {
                flame.localRotation = r0 * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 14f * (1 - k), 0, 0);
                if (lampLight) lampLight.intensity = _lampBase * (1 - 0.15f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            flame.localRotation = r0;
        }

        IEnumerator TakeProof()
        {
            if (S.cell.page == PageState.Folded) yield return SetFoldedDownBeforeJourney();
            if (S.cell.proof == ProofState.P0)
            {
                // he turns it face-up before the dolly
                Arms.Claim(false);
                var edge = proof.position - _fwd * 0.10f + Vector3.up * 0.006f;
                yield return Arms.Move(false, () => Grip(edge, _fwd + _right * 0.2f, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.7f, 0.03f);
                Arms.Attach(proof, false, HandRig.Socket.Pinch);
                Snd?.Play("SFX/paper_lift_1", proof.position, 0.7f);
                var target = Squared(proof, _proofHome, true);
                // lift, turn over along its long edge, lay it down squared
                var lifted = new PoseTR(proof.position + Vector3.up * 0.09f + _fwd * 0.02f, proof.rotation * Quaternion.AngleAxis(90f, LongAxisLocal(proof)));
                yield return Arms.Move(false, () => Arms.SocketForProp(proof, false, HandRig.Socket.Pinch, lifted), HandRig.Socket.Pinch, Poses.PinchPaper, 0.55f, 0.02f);
                yield return Arms.Move(false, () => Arms.SocketForProp(proof, false, HandRig.Socket.Pinch, target), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.0f);
                Arms.Detach(proof, transform);
                proof.SetPositionAndRotation(target.pos, target.rot);
                Snd?.Play("SFX/paper_down_1", proof.position, 0.6f);
                GameStore.Write("cell.proof", s => s.cell.proof = ProofState.P1);
                yield return Arms.Retract(false, 0.5f);
            }
            GameFlow.I.Travel(RoomId.FortSantiago, RoomId.Berlin);
        }

        IEnumerator TakeEnvelope()
        {
            if (S.cell.page == PageState.Folded) yield return SetFoldedDownBeforeJourney();
            if (S.cell.envelope == EnvelopeState.E0)
            {
                Arms.Claim(true);
                var seal = envelope.position + Vector3.up * 0.004f;
                yield return Arms.Move(true, () => Grip(seal, _fwd - _right * 0.2f, 35f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.7f, 0.025f);
                Arms.Attach(envelope, true, HandRig.Socket.Pinch);
                var target = Squared(envelope, _envHome, false);
                yield return Arms.Move(true, () => Arms.SocketForProp(envelope, true, HandRig.Socket.Pinch, target), HandRig.Socket.Pinch, Poses.PinchPaper, 0.45f, 0.004f);
                Arms.Detach(envelope, transform);
                envelope.SetPositionAndRotation(target.pos, target.rot);
                Snd?.Play("SFX/paper_slide_1", envelope.position, 0.5f);
                GameStore.Write("cell.envelope", s => s.cell.envelope = EnvelopeState.E1);
                yield return Arms.Retract(true, 0.5f);
            }
            GameFlow.I.Travel(RoomId.FortSantiago, RoomId.HongKong);
        }

        // ------------------------------------------------------------------ stove and lid
        PoseTR LidAsidePose()
        {
            Vector3 p = _stoveHome.pos - _right * 0.11f - _fwd * 0.07f;
            p.y = _top + 0.0325f;   // dome-down: knob on the plank, rim up
            return new PoseTR(p, Quaternion.AngleAxis(180f, _right) * Quaternion.LookRotation(_fwd, Vector3.up));
        }
        PoseTR LidSeatedPose() => new PoseTR(_stoveHome.pos + Vector3.up * 0.1005f, _stoveHome.rot);

        IEnumerator LidOff()
        {
            Arms.Claim(true);
            Vector3 knob = lid.position + Vector3.up * 0.028f;
            yield return Arms.Move(true, () => Grip(knob, _fwd, 55f), HandRig.Socket.Pinch, Poses.LidPinch, 0.7f, 0.03f);
            Arms.Attach(lid, true, HandRig.Socket.Pinch);
            Snd?.Play("SFX/brass_lift", lid.position, 0.6f);
            var up = new PoseTR(lid.position + Vector3.up * 0.07f, lid.rotation);
            yield return Arms.Move(true, () => Arms.SocketForProp(lid, true, HandRig.Socket.Pinch, up), HandRig.Socket.Pinch, Poses.LidPinch, 0.4f, 0f);
            var aside = LidAsidePose();
            var over = new PoseTR(aside.pos + Vector3.up * 0.05f, aside.rot);
            yield return Arms.Move(true, () => Arms.SocketForProp(lid, true, HandRig.Socket.Pinch, over), HandRig.Socket.Pinch, Poses.LidPinch, 0.6f, 0.02f);
            yield return Arms.Move(true, () => Arms.SocketForProp(lid, true, HandRig.Socket.Pinch, aside), HandRig.Socket.Pinch, Poses.LidPinch, 0.3f, 0f);
            Arms.Detach(lid, transform);
            lid.SetPositionAndRotation(aside.pos, aside.rot);
            Snd?.Play("SFX/brass_set", lid.position, 0.7f);
            GameStore.Write("cell.stove.lid", s => s.cell.stove.lid = LidState.Off);
            yield return Arms.Retract(true, 0.6f);
        }

        IEnumerator LidOn()
        {
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(lid.position + Vector3.up * 0.01f, _fwd, 40f), HandRig.Socket.Pinch, Poses.LidPinch, 0.7f, 0.03f);
            Arms.Attach(lid, true, HandRig.Socket.Pinch);
            Snd?.Play("SFX/brass_lift", lid.position, 0.5f);
            var seat = LidSeatedPose();
            var over = new PoseTR(seat.pos + Vector3.up * 0.05f, seat.rot);
            yield return Arms.Move(true, () => Arms.SocketForProp(lid, true, HandRig.Socket.Pinch, over), HandRig.Socket.Pinch, Poses.LidPinch, 0.7f, 0.04f);
            yield return Arms.Move(true, () => Arms.SocketForProp(lid, true, HandRig.Socket.Pinch, seat), HandRig.Socket.Pinch, Poses.LidPinch, 0.3f, 0f);
            Arms.Detach(lid, stove);
            lid.SetPositionAndRotation(seat.pos, seat.rot);
            Snd?.Play("SFX/brass_click", lid.position, 0.9f);   // one brass click, seated square
            GameStore.Write("cell.stove.lid", s => s.cell.stove.lid = LidState.On);
            yield return Arms.Retract(true, 0.6f);
            if (S.cell.phase == CellPhase.Final && S.cell.stove.holds)
            {
                ApplyLight(4, false);
                StartCoroutine(Arrival());
            }
        }

        IEnumerator ExamineHollow()
        {
            Arms.Claim(true);
            Vector3 side = _stoveHome.pos - _fwd * 0.064f + Vector3.up * 0.05f;
            yield return Arms.Move(true, () => Grip(side, _fwd, 5f, -20f), HandRig.Socket.Grip, Poses.Cylinder, 0.8f, 0.03f);
            Arms.Attach(stove, true, HandRig.Socket.Grip);
            // tilt toward the lamp: the lamp's light slides into the cup
            Vector3 toLamp = Vector3.ProjectOnPlane(lamp.position - stove.position, Vector3.up).normalized;
            Vector3 axis = Vector3.Cross(Vector3.up, toLamp);
            var tilted = new PoseTR(stove.position + Vector3.up * 0.025f, Quaternion.AngleAxis(-28f, axis) * Quaternion.AngleAxis(-14f, _right) * stove.rotation);
            yield return Arms.Move(true, () => Arms.SocketForProp(stove, true, HandRig.Socket.Grip, tilted), HandRig.Socket.Grip, Poses.Cylinder, 0.9f, 0.01f);
            StartCoroutine(HollowLight(1f, 0.8f));
            yield return Say(S.Heard("F03") ? "F03" : "F03", S.Heard("F03"));
            GameStore.Write("cell.stove.hollowSeen", s => s.cell.stove.hollowSeen = true);
            StartCoroutine(HollowLight(0f, 0.6f));
            yield return Arms.Move(true, () => Arms.SocketForProp(stove, true, HandRig.Socket.Grip, _stoveHome), HandRig.Socket.Grip, Poses.Cylinder, 0.8f, 0.0f);
            Arms.Detach(stove, transform);
            stove.SetPositionAndRotation(_stoveHome.pos, _stoveHome.rot);
            Snd?.Play("SFX/brass_set", stove.position, 0.6f);
            yield return Arms.Retract(true, 0.6f);
        }

        IEnumerator HollowLight(float to, float dur)
        {
            if (!hollowGlow) yield break;
            float from = hollowGlow.intensity, target = to * 0.25f;
            for (float k = 0; k < 1; k += Time.deltaTime / dur) { hollowGlow.intensity = Mathf.Lerp(from, target, Ease.Smooth(k)); yield return null; }
            hollowGlow.intensity = target;
        }

        // ------------------------------------------------------------------ final passage
        IEnumerator WriteLastLine()
        {
            Arms.Claim(true);
            // take the pen from its rest
            yield return Arms.Move(true, () => Grip(pen.position + Vector3.up * 0.02f, _fwd, 35f), HandRig.Socket.Pen, Poses.Open, 0.7f, 0.03f);
            pen.SetPositionAndRotation(pen.position, pen.rotation);
            var s = Arms.R.rig.PenSocket;
            Arms.Attach(pen, true, HandRig.Socket.Pen);
            yield return Tween(pen, new PoseTR(s.position, PenInHandRotation(s)), 0.25f);
            Snd?.Play("SFX/pen_lift", pen.position, 0.5f);
            // dip
            Vector3 well = inkwell ? inkwell.position + Vector3.up * 0.10f : _pageHome.pos;
            yield return Arms.Move(true, () => Grip(well, _fwd - _right * 0.3f, 40f), HandRig.Socket.Pen, Poses.PenTripod, 0.6f, 0.03f);
            yield return Arms.Move(true, () => Grip(well - Vector3.up * 0.025f, _fwd - _right * 0.3f, 40f), HandRig.Socket.Pen, Poses.PenTripod, 0.25f, 0f);
            Snd?.Play("SFX/ink_dip", well, 0.4f);
            yield return Arms.Move(true, () => Grip(well, _fwd - _right * 0.3f, 40f), HandRig.Socket.Pen, Poses.PenTripod, 0.25f, 0f);
            // to the start of the blank line
            yield return Arms.Move(true, () => WritingPenPose(0f), HandRig.Socket.Pen, Poses.PenTripod, 0.6f, 0.02f);
            // F04: first card to himself, then the Spanish at the speed of the pen
            bool done = false;
            Snd?.Cue("F04", false, () => done = true);
            float startSpanish = 5.0f;
            float t0 = Time.time;
            while (Time.time - t0 < startSpanish && !done)
            {
                Arms.R.rig.SetTarget(WritingPenPose(0f), HandRig.Socket.Pen);
                yield return null;
            }
            float writeDur = 4.2f;
            var nib = Snd != null ? Snd.Play("SFX/nib_write", _pageHome.pos, 0.55f) : null;
            for (float k = 0; k < 1; k += Time.deltaTime / writeDur)
            {
                float u = Ease.Smooth(k);
                var pp = WritingPenPose(u);
                // cursive micro-motion: small loops as letters form
                pp.pos += Vector3.up * (Mathf.Abs(Mathf.Sin(k * 46f)) * 0.0025f) + _fwd * (Mathf.Sin(k * 23f) * 0.0018f);
                Arms.R.rig.SetTarget(pp, HandRig.Socket.Pen);
                Arms.R.rig.TargetPose = Poses.PenTripod;
                _reveal?.SetProgress(u);
                yield return null;
            }
            _reveal?.SetProgress(1f);
            if (nib) nib.Stop();
            while (!done) yield return null;
            // pen back to its rest
            var above = new PoseTR(_penRestPose.pos + Vector3.up * 0.035f, _penRestPose.rot);
            yield return Arms.Move(true, () => Arms.SocketForProp(pen, true, HandRig.Socket.Pen, above), HandRig.Socket.Pen, Poses.PenTripod, 0.6f, 0.02f);
            yield return Arms.Move(true, () => Arms.SocketForProp(pen, true, HandRig.Socket.Pen, _penRestPose), HandRig.Socket.Pen, Poses.PenTripod, 0.25f, 0f);
            Arms.Detach(pen, transform);
            Snd?.Play("SFX/pen_down", pen.position, 0.6f);
            GameStore.Write("cell.page", st => st.cell.page = PageState.Complete);
            SetPageComplete(true);
            yield return Arms.Retract(true, 0.6f);
        }

        IEnumerator FoldPage()
        {
            Arms.Claim(true); Arms.Claim(false);
            _folder = PaperFolder.Create(page);
            page.gameObject.SetActive(false);
            Snd?.Play("SFX/paper_fold_1", _pageHome.pos, 0.7f);
            // hands come to the sheet: left steadies the near half, right takes the far edge
            var leftHold = Grip(_pageHome.pos - _fwd * 0.03f + Vector3.up * 0.012f, _fwd + _right * 0.3f, 6f);
            var rightEdge = Grip(_pageHome.pos + _fwd * 0.07f + _right * 0.02f + Vector3.up * 0.006f, _fwd - _right * 0.2f, 35f);
            StartCoroutine(Arms.Move(false, () => leftHold, HandRig.Socket.Palm, Poses.Flat, 0.6f, 0.02f));
            yield return Arms.Move(true, () => rightEdge, HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.02f);
            // once across
            var foldTo = Grip(_pageHome.pos - _fwd * 0.005f + _right * 0.02f + Vector3.up * 0.010f, _fwd - _right * 0.2f, 35f);
            StartCoroutine(Arms.Move(true, () => foldTo, HandRig.Socket.Pinch, Poses.PinchPaper, 0.75f, 0.075f));
            yield return _folder.FoldOnce(0.75f);
            Snd?.Play("SFX/paper_crease_1", _pageHome.pos, 0.6f);
            // crease, then again: four
            var rightSide = Grip(_pageHome.pos + _right * 0.045f - _fwd * 0.02f + Vector3.up * 0.008f, _fwd - _right * 0.1f, 35f);
            yield return Arms.Move(true, () => rightSide, HandRig.Socket.Pinch, Poses.PinchPaper, 0.4f, 0.015f);
            var foldTo2 = Grip(_pageHome.pos - _right * 0.005f - _fwd * 0.02f + Vector3.up * 0.010f, _fwd - _right * 0.1f, 35f);
            StartCoroutine(Arms.Move(true, () => foldTo2, HandRig.Socket.Pinch, Poses.PinchPaper, 0.7f, 0.045f));
            yield return _folder.FoldTwice(0.7f);
            Snd?.Play("SFX/paper_crease_2", _pageHome.pos, 0.6f);
            // swap the rig for the folded mesh and lift it into the left hand, low left of frame
            if (pageFolded)
            {
                pageFolded.gameObject.SetActive(true);
                pageFolded.SetParent(transform, true);
                var c = _folder.transform.TransformPoint(Vector3.zero);
                pageFolded.SetPositionAndRotation(_pageHome.pos - _right * 0.0237f - _fwd * 0.0375f + Vector3.up * 0.001f, Quaternion.LookRotation(_fwd, Vector3.up));
            }
            Destroy(_folder.gameObject);
            StartCoroutine(Arms.Retract(true, 0.6f));
            yield return Arms.Move(false, () => Grip(pageFolded.position + Vector3.up * 0.006f, _fwd + _right * 0.3f, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.5f, 0.02f);
            Arms.Attach(pageFolded, false, HandRig.Socket.Pinch);
            yield return Arms.Move(false, LowerLeftHold, HandRig.Socket.Pinch, Poses.HoldFolded, 0.8f, 0.03f);
            GameStore.Write("cell.page", st => st.cell.page = PageState.Folded);
            ApplyLight(3, false);
            _holdingFolded = true;
            StartCoroutine(KeepFoldedInHand());
        }

        bool _holdingFolded;
        IEnumerator KeepFoldedInHand()
        {
            // the folded page stays in his left hand at the lower left of the frame
            while (_holdingFolded && S.cell.page == PageState.Folded)
            {
                if (Arms.L.scripted) Arms.L.rig.SetTarget(LowerLeftHold(), HandRig.Socket.Pinch);
                yield return null;
            }
        }

        PoseTR FoldedBesideStove()
        {
            Vector3 p = _stoveHome.pos - _fwd * 0.10f - _right * 0.02f; p.y = _top + 0.0012f;
            return new PoseTR(p, Quaternion.LookRotation(_fwd, Vector3.up));
        }

        IEnumerator SetFoldedDownBeforeJourney()
        {
            if (!_holdingFolded) yield break;
            _holdingFolded = false;
            var by = FoldedBesideStove();
            yield return Arms.Move(false, () => Arms.SocketForProp(pageFolded, false, HandRig.Socket.Pinch, by), HandRig.Socket.Pinch, Poses.HoldFolded, 0.8f, 0.03f);
            Arms.Detach(pageFolded, transform);
            pageFolded.SetPositionAndRotation(by.pos, by.rot);
            yield return Arms.Retract(false, 0.5f);
        }

        IEnumerator Conceal()
        {
            bool inHand = _holdingFolded;
            _holdingFolded = false;
            if (!inHand)
            {
                Arms.Claim(false);
                yield return Arms.Move(false, () => Grip(pageFolded.position + Vector3.up * 0.006f, _fwd + _right * 0.3f, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.02f);
                Arms.Attach(pageFolded, false, HandRig.Socket.Pinch);
            }
            var hollow = T("FS_StoveHollow");
            Vector3 hp = hollow ? hollow.position : _stoveHome.pos + Vector3.up * 0.078f;
            var into = new PoseTR(hp + Vector3.up * 0.002f, Quaternion.LookRotation(_fwd, Vector3.up) * Quaternion.Euler(0, 0, 0));
            var over = new PoseTR(into.pos + Vector3.up * 0.06f, into.rot);
            yield return Arms.Move(false, () => Arms.SocketForProp(pageFolded, false, HandRig.Socket.Pinch, over), HandRig.Socket.Pinch, Poses.HoldFolded, 0.8f, 0.03f);
            yield return Arms.Move(false, () => Arms.SocketForProp(pageFolded, false, HandRig.Socket.Pinch, into), HandRig.Socket.Pinch, Poses.PressTwoFingers, 0.5f, 0f);
            Arms.Detach(pageFolded, stove);
            pageFolded.SetPositionAndRotation(into.pos, into.rot);
            // it fits with nothing to spare: two fingers press it home
            var press = Grip(hp + Vector3.up * 0.012f, _fwd + _right * 0.2f, 70f);
            yield return Arms.Move(false, () => press, HandRig.Socket.Pinch, Poses.PressTwoFingers, 0.35f, 0f);
            Snd?.Play("SFX/paper_press", hp, 0.5f);
            GameStore.Write("cell.page", st => { st.cell.page = PageState.Hidden; st.cell.stove.holds = true; });
            yield return Arms.Retract(false, 0.7f);
        }

        // ------------------------------------------------------------------ the visit
        IEnumerator Arrival()
        {
            _arrivalPlaying = true;
            _arrivalReady = false;
            InputGate.Block("arrival");
            Snd?.Play("SFX/AUD_FS_ARRIVAL", door ? door.position : transform.position, 1f, Bus.Sfx, 1f, 1f, 20f);
            yield return new WaitForSeconds(7.2f);    // steps that do not stop, keys, the bolt
            // the door opens a body's width; corridor light comes in low across the floor
            if (door)
            {
                var r0 = door.localRotation;
                var r1 = r0 * Quaternion.Euler(0, -62f, 0);
                for (float k = 0; k < 1; k += Time.deltaTime / 2.2f)
                {
                    door.localRotation = Quaternion.Slerp(r0, r1, Ease.InOutCubic(k));
                    if (doorLight) doorLight.intensity = Mathf.Lerp(0, _doorLightBase, Ease.Smooth(k));
                    yield return null;
                }
            }
            foreach (var f in figures) if (f) { f.gameObject.SetActive(true); StartCoroutine(FadeFigure(f, 0f, 1f, 1.4f)); }
            yield return new WaitForSeconds(1.2f);
            // one comes to the corner of the table: two hands and the edge of a sleeve, waiting, open
            if (relRoot)
            {
                relRoot.gameObject.SetActive(true);
                relR?.Init(); relL?.Init();
                StartCoroutine(RelativeHands());
            }
            yield return new WaitForSeconds(1.8f);
            _arrivalReady = true;
            _arrivalPlaying = false;
            InputGate.Unblock("arrival");
        }

        PoseTR _relRWait, _relLWait;
        bool _relDriving;
        IEnumerator RelativeHands()
        {
            _relDriving = true;
            Vector3 corner = _stoveHome.pos + _right * 0.10f + _fwd * 0.04f + Vector3.up * 0.10f;
            Vector3 toSeat = -(_fwd + _right).normalized;
            Vector3 shoulderC = corner + (_fwd + _right).normalized * 0.48f + Vector3.up * 0.32f;
            Vector3 across = Vector3.Cross(Vector3.up, toSeat).normalized;
            _relRWait = new PoseTR(corner + across * 0.055f, Quaternion.LookRotation(toSeat, -Vector3.up * 0.8f + across * 0.2f));
            _relLWait = new PoseTR(corner - across * 0.055f, Quaternion.LookRotation(toSeat, -Vector3.up * 0.8f - across * 0.2f));
            var fromR = new PoseTR(shoulderC + across * 0.2f - Vector3.up * 0.35f, _relRWait.rot);
            var fromL = new PoseTR(shoulderC - across * 0.2f - Vector3.up * 0.35f, _relLWait.rot);
            for (float k = 0; k < 1; k += Time.deltaTime / 1.6f)
            {
                DriveRelative(shoulderC, across, PoseTR.Lerp(fromR, _relRWait, Ease.MinJerk(k)), PoseTR.Lerp(fromL, _relLWait, Ease.MinJerk(k)), Poses.Receive);
                yield return null;
            }
            while (_relDriving)
            {
                DriveRelative(shoulderC, across, _relRWait, _relLWait, _relPose);
                yield return null;
            }
        }

        HandPose _relPose = Poses.Receive;
        void DriveRelative(Vector3 shoulderC, Vector3 across, PoseTR r, PoseTR l, HandPose pose)
        {
            if (relR) { relR.ShoulderWorld = shoulderC + across * 0.18f; relR.ElbowHintWorld = relR.ShoulderWorld + Vector3.down * 0.4f + across * 0.2f; relR.SetTarget(r, HandRig.Socket.Grip); relR.TargetPose = pose; }
            if (relL) { relL.ShoulderWorld = shoulderC - across * 0.18f; relL.ElbowHintWorld = relL.ShoulderWorld + Vector3.down * 0.4f - across * 0.2f; relL.SetTarget(l, HandRig.Socket.Grip); relL.TargetPose = pose; }
        }

        IEnumerator GiveStove()
        {
            Arms.Claim(true);
            Vector3 side = stove.position - _fwd * 0.064f + Vector3.up * 0.03f;
            yield return Arms.Move(true, () => Grip(side, _fwd, 5f, -20f), HandRig.Socket.Grip, Poses.Cylinder, 0.8f, 0.03f);
            Arms.Attach(stove, true, HandRig.Socket.Grip);
            Snd?.Play("SFX/brass_lift", stove.position, 0.6f);
            // across the corner of the table, into the waiting hands
            Vector3 give = (_relRWait.pos + _relLWait.pos) * 0.5f + Vector3.up * 0.035f;
            var givePose = new PoseTR(give, stove.rotation);
            yield return Arms.Move(true, () => Arms.SocketForProp(stove, true, HandRig.Socket.Grip, givePose), HandRig.Socket.Grip, Poses.Cylinder, 1.3f, 0.05f);
            bool f07 = false;
            Snd?.Cue("F07", false, () => f07 = true);
            yield return new WaitForSeconds(0.8f);
            _relPose = Poses.Cylinder;   // the hands close round the brass
            yield return new WaitForSeconds(0.6f);
            if (relR) stove.SetParent(relR.GripSocket, true);
            Arms.Detach(stove, relR ? relR.GripSocket : transform);
            yield return Arms.Retract(true, 0.9f);
            while (!f07) yield return null;
            bool f08 = false;
            Snd?.Cue("F08", false, () => f08 = true);
            while (!f08) yield return null;
            // the hands withdraw with the stove; the figures turn
            _relDriving = false;
            var outR = new PoseTR(_relRWait.pos + (_fwd + _right).normalized * 0.45f, _relRWait.rot);
            var outL = new PoseTR(_relLWait.pos + (_fwd + _right).normalized * 0.45f, _relLWait.rot);
            Vector3 corner = _stoveHome.pos + _right * 0.10f + _fwd * 0.04f + Vector3.up * 0.10f;
            Vector3 shoulderC = corner + (_fwd + _right).normalized * 0.48f + Vector3.up * 0.32f;
            Vector3 across = Vector3.Cross(Vector3.up, -(_fwd + _right).normalized).normalized;
            for (float k = 0; k < 1; k += Time.deltaTime / 1.4f)
            {
                DriveRelative(shoulderC + (_fwd + _right).normalized * 0.4f * Ease.MinJerk(k), across, PoseTR.Lerp(_relRWait, outR, Ease.MinJerk(k)), PoseTR.Lerp(_relLWait, outL, Ease.MinJerk(k)), Poses.Cylinder);
                yield return null;
            }
            relRoot.gameObject.SetActive(false);
            stove.gameObject.SetActive(false);
            GameStore.Write("cell.stove.here", s => { s.cell.stove.here = false; s.cell.phase = CellPhase.Handed; });
            if (paleRing) paleRing.gameObject.SetActive(true);
            foreach (var f in figures) if (f) StartCoroutine(FadeFigure(f, 1f, 0f, 1.6f));
            Snd?.Play("SFX/AUD_FS_LEAVE", door ? door.position : transform.position, 1f, Bus.Sfx, 1f, 1f, 20f);
            yield return new WaitForSeconds(1.2f);
            if (door)
            {
                var r0 = door.localRotation;
                for (float k = 0; k < 1; k += Time.deltaTime / 2.4f)
                {
                    door.localRotation = Quaternion.Slerp(r0, _doorClosed, Ease.InOutCubic(k));
                    if (doorLight) doorLight.intensity = Mathf.Lerp(_doorLightBase, 0, Ease.Smooth(k));
                    yield return null;
                }
            }
            ApplyLight(5, false);
            StartCoroutine(HandedSilence());
        }

        IEnumerator HandedSilence()
        {
            InputGate.Block("silence");
            yield return new WaitForSeconds(15f);    // the lamp, and the place where the stove stood
            InputGate.Unblock("silence");
            _handedSilenceDone = true;
            props["Notebook"].Swell();
            GameEvents.RaiseRecordOffered();
        }

        IEnumerator FadeFigure(Transform f, float a, float b, float dur)
        {
            var r = f.GetComponent<Renderer>();
            if (!r) yield break;
            var mpb = new MaterialPropertyBlock();
            for (float k = 0; k < 1; k += Time.deltaTime / dur)
            {
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", new Color(0.02f, 0.018f, 0.016f, Mathf.Lerp(a, b, Ease.Smooth(k))));
                r.SetPropertyBlock(mpb);
                yield return null;
            }
            if (b <= 0) f.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ the record
        public int RecordPage => S.cell.notebookPage;

        IEnumerator OpenNotebook()
        {
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(nbTape.position + Vector3.up * 0.01f, _fwd, 40f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.7f, 0.03f);
            Snd?.Play("SFX/tape_pull", notebook.position, 0.6f);
            var tapeAside = new PoseTR(nbTape.position + _right * 0.12f - _fwd * 0.04f, nbTape.rotation);
            Arms.Attach(nbTape, true, HandRig.Socket.Pinch);
            yield return Arms.Move(true, () => Arms.SocketForProp(nbTape, true, HandRig.Socket.Pinch, tapeAside), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.02f);
            Arms.Detach(nbTape, transform);
            nbTape.gameObject.SetActive(false);
            yield return Arms.Move(true, () => Grip(nbCover.position + _right * 0.06f + Vector3.up * 0.01f, _fwd, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.4f, 0.01f);
            Snd?.Play("SFX/book_open", notebook.position, 0.7f);
            yield return Hinge(nbCover, 178f, 0.8f);
            GameStore.Write("cell.notebook", s => { s.cell.notebookOpen = true; s.cell.notebookPage = 0; });
            SetNotebookOpen(true, false);
            yield return Arms.Retract(true, 0.6f);
        }

        IEnumerator CloseNotebook()
        {
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(notebook.position - _right * 0.12f + Vector3.up * 0.02f, _fwd, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.02f);
            Snd?.Play("SFX/book_close", notebook.position, 0.7f);
            yield return Hinge(nbCover, -178f, 0.7f);
            GameStore.Write("cell.notebook", s => s.cell.notebookOpen = false);
            SetNotebookOpen(false, false);
            yield return Arms.Retract(true, 0.6f);
        }

        /// Turn record pages: +1 forward (hold the right-hand page), -1 back (left-hand page).
        public void TurnPage(int dir)
        {
            if (Busy || !S.cell.notebookOpen) return;
            int next = Mathf.Clamp(S.cell.notebookPage + dir, 0, 7);
            if (next == S.cell.notebookPage) { if (dir < 0) Run(CloseNotebook(), "Notebook", "Close"); return; }
            Run(TurnRoutine(next, dir), "Notebook", dir > 0 ? "Next" : "Prev");
        }

        IEnumerator TurnRoutine(int next, int dir)
        {
            Arms.Claim(true);
            Vector3 edge = notebook.position + _right * (dir > 0 ? 0.13f : -0.13f) + Vector3.up * 0.022f;
            yield return Arms.Move(true, () => Grip(edge, _fwd, 35f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.5f, 0.02f);
            Snd?.Play("SFX/page_turn_1", notebook.position, 0.6f);
            if (nbLeaf) yield return Hinge(nbLeaf, dir > 0 ? 178f : -178f, 0.6f);
            GameStore.Write("cell.notebookPage", s => s.cell.notebookPage = next);
            SetRecordTexture(next);
            if (nbLeaf) nbLeaf.localRotation = Quaternion.identity;
            yield return Arms.Retract(true, 0.5f);
        }

        Coroutine _readZoom;
        float _readW;
        const float ReadFov = 34f;

        IEnumerator ReadZoom(bool on, bool instant)
        {
            var rig = PlayerRig.I;
            if (!rig) yield break;
            var rp = T("FS_RecordPage");
            if (on && rp) rig.FocusOn(rp.position + Vector3.up * 0.01f, instant);
            float w0 = _readW, target = on ? 1f : 0f;
            float dur = instant ? 0.01f : (GameSettings.Data.reducedMotion ? 1.6f : 0.9f);
            for (float k = 0; k < 1f; k += Time.deltaTime / dur)
            {
                _readW = Mathf.Lerp(w0, target, Ease.Smooth(k));
                rig.SetFovOverride(ReadFov, _readW);
                yield return null;
            }
            _readW = target;
            rig.SetFovOverride(ReadFov, _readW);
            _readZoom = null;
        }

        void SetNotebookOpen(bool open, bool instant)
        {
            if (nbTape) nbTape.gameObject.SetActive(!open);
            if (instant && nbCover) nbCover.localRotation = open ? Quaternion.AngleAxis(178f, Vector3.forward) : Quaternion.identity;
            var rp = T("FS_RecordPage");
            if (rp) rp.gameObject.SetActive(open);
            if (open) SetRecordTexture(S.cell.notebookPage);
            // reading: the eyes settle on the record and the view narrows, like leaning in to read
            if (_readZoom != null) StopCoroutine(_readZoom);
            if (isActiveAndEnabled) _readZoom = StartCoroutine(ReadZoom(open, instant));
            // page holds become available only while the record is open
            var right = T("FS_RecordRight"); var left = T("FS_RecordLeft");
            if (right && !props.ContainsKey("RecordNext"))
            {
                Bind("FS_RecordRight", "RecordNext", null, true, () => S.cell.notebookOpen && S.cell.notebookPage < 7, () => TurnPage(1));
                Bind("FS_RecordLeft", "RecordPrev", null, false, () => S.cell.notebookOpen, () => TurnPage(-1));
            }
            if (right) right.gameObject.SetActive(open);
            if (left) left.gameObject.SetActive(open);
        }

        void SetRecordTexture(int i)
        {
            if (!recordPageMat) return;
            var set = GameSettings.Data.language == Language.Filipino ? recordPagesFil : recordPagesEn;
            if (set != null && i < set.Length && set[i]) recordPageMat.SetTexture("_BaseMap", set[i]);
        }

        IEnumerator Hinge(Transform t, float deg, float dur)
        {
            if (!t) yield break;
            var r0 = t.localRotation;
            // hinge axis: the cover's local long axis (spine)
            Vector3 axis = LongAxisLocal(t);
            for (float k = 0; k < 1; k += Time.deltaTime / dur)
            {
                t.localRotation = r0 * Quaternion.AngleAxis(deg * Ease.InOutCubic(k), axis);
                yield return null;
            }
            t.localRotation = r0 * Quaternion.AngleAxis(deg, axis);
        }

        // ------------------------------------------------------------------ restart (two pen holds)
        IEnumerator RestartPen()
        {
            if (!S.cell.restartArmed)
            {
                GameStore.Write("cell.restartArmed", s => s.cell.restartArmed = true);
                RoomDirector_ShowLabel("T23");
                yield break;
            }
            yield return GameFlow.I.RestartAfternoon();
        }

        void RoomDirector_ShowLabel(string key) => Card(key, 3f);

        // ------------------------------------------------------------------ lighting (L0–L5)
        float _lampBase = 1f, _doorLightBase = 3f, _sunBase = 1f, _fillBase = 1f;
        bool _lightInit;

        void InitLights()
        {
            if (_lightInit) return;
            _lightInit = true;
            if (lampLight) _lampBase = lampLight.intensity;
            if (doorLight) { _doorLightBase = Mathf.Max(doorLight.intensity, 1f); doorLight.intensity = 0; }
            if (sun) _sunBase = sun.intensity;
            if (fill) _fillBase = fill.intensity;
        }

        Vector3 SunTarget(int L)
        {
            switch (L)
            {
                case 0: return (_proofHome.pos + _envHome.pos) * 0.5f;
                case 1: return S.berlin.done ? _envHome.pos : _proofHome.pos;
                case 2: return Vector3.Lerp(_pageHome.pos, _penRestPose.pos, 0.35f);
                case 3: return _stoveHome.pos + Vector3.up * 0.06f;
                default: return _stoveHome.pos;
            }
        }

        public void ApplyLight(int L, bool instant)
        {
            InitLights();
            if (_lightState == L && !instant) return;
            _lightState = L;
            if (_lightRoutine != null) StopCoroutine(_lightRoutine);
            _lightRoutine = StartCoroutine(LightRoutine(L, instant ? 0f : 3f));
        }

        IEnumerator LightRoutine(int L, float dur)
        {
            var win = T("FS_Window");
            Vector3 winC = win ? win.GetComponentInChildren<Renderer>().bounds.center : transform.position + Vector3.up * 2f;
            Vector3 target = SunTarget(Mathf.Min(L, 3));
            Vector3 dir = (target - winC).normalized;
            Vector3 sunPos = winC - dir * 3.0f;
            Quaternion sunRot = Quaternion.LookRotation(dir, Vector3.up);
            float sunI = L >= 4 ? 0f : _sunBase;
            float lampI = L == 5 ? _lampBase * 1.25f : _lampBase;
            float fillI = L >= 4 ? _fillBase * 0.6f : _fillBase;
            var p0 = sun ? sun.transform.position : Vector3.zero; var q0 = sun ? sun.transform.rotation : Quaternion.identity;
            float s0 = sun ? sun.intensity : 0, l0 = lampLight ? lampLight.intensity : 0, f0 = fill ? fill.intensity : 0;
            for (float k = 0; k < 1 && dur > 0; k += Time.deltaTime / dur)
            {
                float e = Ease.InOutCubic(k);
                if (sun) { sun.transform.SetPositionAndRotation(Vector3.Lerp(p0, sunPos, e), Quaternion.Slerp(q0, sunRot, e)); sun.intensity = Mathf.Lerp(s0, sunI, e); }
                if (lampLight) lampLight.intensity = Mathf.Lerp(l0, lampI, e);
                if (fill) fill.intensity = Mathf.Lerp(f0, fillI, e);
                UpdateShaft(winC, sun ? sun.transform.forward : dir, sun ? sun.intensity / Mathf.Max(0.01f, _sunBase) : 0);
                yield return null;
            }
            if (sun) { sun.transform.SetPositionAndRotation(sunPos, sunRot); sun.intensity = sunI; }
            if (lampLight) lampLight.intensity = lampI;
            if (fill) fill.intensity = fillI;
            UpdateShaft(winC, dir, sunI / Mathf.Max(0.01f, _sunBase));
            _lampFlickerBase = lampI;
        }

        void UpdateShaft(Vector3 winC, Vector3 dir, float strength)
        {
            if (!shaft) return;
            float len = 2.4f;
            shaft.position = winC + dir * (len * 0.5f);
            shaft.rotation = Quaternion.LookRotation(dir, Vector3.up);
            shaft.localScale = new Vector3(0.55f, 0.70f, len);
            var r = shaft.GetComponent<Renderer>();
            if (r)
            {
                var mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                mpb.SetFloat("_Strength", strength);
                r.SetPropertyBlock(mpb);
                r.enabled = strength > 0.01f;
            }
        }

        float _lampFlickerBase = -1;
        protected override void Update()
        {
            base.Update();
            if (lampLight && _lampFlickerBase > 0 && !GameSettings.Data.reducedMotion)
            {
                float n = Mathf.PerlinNoise(Time.time * 3.1f, 0.3f) * 0.6f + Mathf.PerlinNoise(Time.time * 11f, 5f) * 0.4f;
                lampLight.intensity = _lampFlickerBase * (0.93f + 0.1f * n);
            }
            // the tram bell is faint on the cell proof while it is P1; the whistle on the envelope at E1
            var g = GazeInteractor.I;
            if (g && Active && g.Target && g.GazeTime > 0.6f && g.GazeTime < 0.6f + Time.deltaTime * 1.5f)
            {
                if (g.Target.id == "Proof" && S.cell.proof == ProofState.P1) Snd?.Play("SFX/AUD_BER_TRAM", proof.position, 0.12f);
                if (g.Target.id == "Envelope" && S.cell.envelope == EnvelopeState.E1) Snd?.Play("SFX/AUD_HK_WHISTLE", envelope.position, 0.10f);
            }
        }

        // ------------------------------------------------------------------ helpers
        PoseTR PenRestPose()
        {
            Vector3 restLong = penRest.TransformDirection(LongAxisLocal(penRest));
            Vector3 penLongW = pen.TransformDirection(LongAxisLocal(pen));
            // nib to the left, tail to the right (as a right-handed writer sets it down)
            if (Vector3.Dot(restLong, _right) < 0) restLong = -restLong;
            Quaternion q = Quaternion.FromToRotation(penLongW, restLong) * pen.rotation;
            // keep the nib's split facing up
            return new PoseTR(penRest.position + Vector3.up * 0.0135f, q);
        }

        static Vector3 LongAxisLocal(Transform t)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (!mf || !mf.sharedMesh) return Vector3.forward;
            var s = mf.sharedMesh.bounds.size;
            if (s.x >= s.y && s.x >= s.z) return Vector3.right;
            if (s.y >= s.z) return Vector3.up;
            return Vector3.forward;
        }

        /// The prop squared to the table: long edge pointing away from the seat (proof) or level (envelope).
        PoseTR Squared(Transform prop, PoseTR home, bool faceUp)
        {
            Vector3 longW = home.rot * LongAxisLocal(prop);
            Vector3 thinLocal = ThinAxisLocal(prop);
            Vector3 nW = home.rot * thinLocal;
            Quaternion r = home.rot;
            if (faceUp && Vector3.Dot(nW, Vector3.up) < 0) r = Quaternion.AngleAxis(180f, Vector3.ProjectOnPlane(longW, Vector3.up).normalized) * r;
            longW = r * LongAxisLocal(prop);
            Vector3 wantLong = prop == proof ? _fwd : _right;
            Vector3 lf = Vector3.ProjectOnPlane(longW, Vector3.up).normalized;
            if (Vector3.Dot(lf, wantLong) < 0) wantLong = -wantLong;
            r = Quaternion.FromToRotation(lf, wantLong) * r;
            return new PoseTR(home.pos + Vector3.up * 0.0003f, r);
        }

        static Vector3 ThinAxisLocal(Transform t)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (!mf || !mf.sharedMesh) return Vector3.up;
            var s = mf.sharedMesh.bounds.size;
            if (s.x <= s.y && s.x <= s.z) return Vector3.right;
            if (s.y <= s.z) return Vector3.up;
            return Vector3.forward;
        }

        void SetPageComplete(bool complete)
        {
            var r = page.GetComponent<MeshRenderer>();
            if (!r || !pageOpenFront || !pageCompleteFront) return;
            var mats = r.sharedMaterials;
            mats[0] = complete ? pageCompleteFront : pageOpenFront;
            r.sharedMaterials = mats;
            if (_reveal) _reveal.SetProgress(0);
        }

        void SetProofMarked(bool marked)
        {
            foreach (var p in new[] { proof, BerlinProof() })
            {
                if (!p) continue;
                var r = p.GetComponent<MeshRenderer>();
                if (!r || !proofFront || !proofFrontMarked) continue;
                var mats = r.sharedMaterials;
                mats[0] = marked ? proofFrontMarked : proofFront;
                r.sharedMaterials = mats;
            }
        }

        public void SetMarkedPublic(bool m) => SetProofMarked(m);

        static Transform BerlinProof() => BerlinDirector.I ? BerlinDirector.I.Proof : null;
    }
}
