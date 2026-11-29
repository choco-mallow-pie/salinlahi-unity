using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Salinlahi.Core;
using Salinlahi.Hands;
using Salinlahi.Interaction;
using Salinlahi.Audio;
using Salinlahi.UI;

namespace Salinlahi.Rooms
{
    /// INT. THE EYE CLINIC, HONG KONG — June 1892 (screenplay §6).
    public class HongKongDirector : RoomDirector
    {
        public static HongKongDirector I { get; private set; }

        Transform envelope, ledger, ledgerCover, letter0, letter1, bell, bag, strap, tape, tin, patientSeated, patientStanding, doorGlass, clockMin, clockHr;
        Light sun, fill;
        Vector3 _fwd, _right;
        float _top;
        PoseTR _ledgerHome, _l0Home, _l1Home, _bellHome, _bagHome;
        Color _sunColor; float _sunI, _fillI;
        bool _lettersInHand;
        Coroutine _lightRoutine;
        AudioSource _clock;

        protected override void Awake()
        {
            base.Awake();
            I = this;
            id = RoomId.HongKong;
            hintKey = "T06"; cardKey = "T03";
        }

        void Start()
        {
            envelope = T("HK_Envelope"); ledger = T("HK_Ledger"); ledgerCover = T("HK_LedgerCover");
            letter0 = T("HK_Letter0"); letter1 = T("HK_Letter1"); bell = T("HK_Handbell"); bag = T("HK_Bag"); strap = T("HK_BagStrap");
            tape = T("HK_LinenTape"); tin = T("HK_LunchTin"); patientSeated = T("HK_PatientSeated"); patientStanding = T("HK_PatientStanding");
            doorGlass = T("HK_DoorGlass"); clockMin = T("HK_ClockHand1"); clockHr = T("HK_ClockHand0");
            sun = T("HK_Sun")?.GetComponent<Light>(); fill = T("HK_Fill")?.GetComponent<Light>();
            _fwd = Vector3.ProjectOnPlane(seatEye.forward, Vector3.up).normalized;
            _right = Vector3.Cross(Vector3.up, _fwd);
            _top = letter0.position.y;
            _ledgerHome = PoseTR.Of(ledger); _l0Home = PoseTR.Of(letter0); _l1Home = PoseTR.Of(letter1);
            _bellHome = PoseTR.Of(bell); _bagHome = PoseTR.Of(bag);
            if (sun) { _sunColor = sun.color; _sunI = sun.intensity; }
            if (fill) _fillI = fill.intensity;
            BindProps();
        }

        void BindProps()
        {
            Bind("HK_Envelope", "Envelope", "T11", true, () => true, () => Run(Leave(), "Envelope", "Travel"),
                () => { Snd?.Play("SFX/paper_touch_1", envelope.position, 0.4f); },
                () => Grip(envelope.position + Vector3.up * 0.04f - _fwd * 0.04f, _fwd, 30f), Poses.Open);
            Bind("HK_Ledger", "Ledger", null, true, () => !S.hongKong.done && (!S.hongKong.lifted || S.hongKong.whatIf),
                () => Run(S.hongKong.whatIf ? LedgerRouteBack() : LiftLedger(), "Ledger", S.hongKong.whatIf ? "RouteBack" : "Lift"),
                () => StartCoroutine(Nudge(ledgerCover ? ledgerCover : ledger, _fwd, -4f, 0.35f)),
                () => Grip(ledger.position + Vector3.up * 0.06f - _fwd * 0.10f, _fwd, 25f), Poses.Open);
            Bind("HK_Letter1", "Letters", null, false, () => S.hongKong.lifted && !S.hongKong.whatIf && !_lettersInHand && !S.hongKong.done,
                () => Run(ExamineLetters(), "Letters", "Examine"),
                () => { Snd?.Play("SFX/wax_touch", letter1.position, 0.4f); },
                () => Grip(letter1.position + Vector3.up * 0.04f - _fwd * 0.05f, _fwd + _right * 0.2f, 30f), Poses.PinchPaper);
            var bl = Bind("HK_Handbell", "Bell", null, true, () => S.hongKong.examined && !S.hongKong.whatIf && !S.hongKong.done && !HesitationPending(),
                () => Run(RingBell(), "Bell", "WhatIf"),
                () => { Snd?.Play("SFX/bell_knock", bell.position, 0.5f); },
                () => Grip(bell.position + Vector3.up * 0.14f - _fwd * 0.05f, _fwd, 10f), Poses.PowerGrip);
            var bg = Bind("HK_Bag", "Bag", null, true, () => S.hongKong.examined && !S.hongKong.whatIf && !S.hongKong.done && !HesitationPending(),
                () => Run(Commit(), "Bag", "Commit"),
                () => { Snd?.Play("SFX/buckle_click", bag.position, 0.5f); },
                () => Grip(bag.position + Vector3.up * 0.26f - _fwd * 0.08f, _fwd, 30f), Poses.Open);
            bl.OnGazeFirst = Hesitate; bg.OnGazeFirst = Hesitate;
            Bind("HK_LunchTin", "LunchTin", null, false, () => false, () => { }, () => StartCoroutine(Rattle(tin, 0.0012f, 0.2f)));
        }

        bool HesitationPending() => S.hongKong.examined && !S.hongKong.hesitationHeard && _lettersInHand;

        void Hesitate()
        {
            if (!Active || !S.hongKong.examined || S.hongKong.hesitationHeard || S.hongKong.done || S.hongKong.whatIf || Busy) return;
            GameStore.Write("hongKong.hesitation", s => s.hongKong.hesitationHeard = true);
            SayAsync("H04");
        }

        protected override IEnumerable<Interactable> NextUsable()
        {
            var h = S.hongKong;
            if (h.done) yield break;
            if (h.whatIf) { yield return props["Ledger"]; yield break; }
            if (!h.lifted) { yield return props["Ledger"]; yield break; }
            if (!h.examined) { yield return props["Letters"]; yield break; }
            yield return props["Bell"]; yield return props["Bag"];
        }

        public override void OnEnter(bool firstVisit)
        {
            base.OnEnter(firstVisit);
            Card("T03", firstVisit ? 3f : 2f);
            StartCoroutine(Entry());
        }

        IEnumerator Entry()
        {
            if (!S.Heard("H01")) { yield return new WaitForSeconds(2f); if (Active) SayAsync("H01"); yield return new WaitForSeconds(2f); }
            else yield return new WaitForSeconds(4f);
            // the cough behind the glass, once per visit
            if (Active && patientSeated) Snd?.Play("SFX/AUD_HK_COUGH", patientSeated.position + Vector3.up * 1.2f, 0.7f, Bus.Sfx, 1f, 1.5f, 15f);
        }

        public override void PlaceIdleHands(bool snap)
        {
            if (!Arms) return;
            Arms.SeatForward = _fwd;
            Vector3 c = _ledgerHome.pos;
            Arms.SetRest(false, Grip(c - _right * 0.25f - _fwd * 0.13f + Vector3.up * 0.03f, _fwd + _right * 0.35f, 8f, 8f), Poses.Relaxed, HandRig.Socket.Grip, snap);
            Arms.SetRest(true, Grip(c + _right * 0.22f - _fwd * 0.14f + Vector3.up * 0.03f, _fwd - _right * 0.3f, 8f, -8f), Poses.Relaxed, HandRig.Socket.Grip, snap);
        }

        // ------------------------------------------------------------------ state → world
        PoseTR LedgerOpenRight() => new PoseTR(_ledgerHome.pos + _right * 0.30f - _fwd * 0.02f, _ledgerHome.rot);
        PoseTR LettersFaceUp(int i)
        {
            var home = i == 0 ? _l0Home : _l1Home;
            Vector3 p = home.pos + _right * 0.12f - _fwd * 0.12f + _fwd * i * 0.02f;
            p.y = _top + 0.0008f + i * 0.0007f;
            return new PoseTR(p, Quaternion.AngleAxis(180f, _fwd) * home.rot);
        }

        public override void ApplyState()
        {
            var h = S.hongKong;
            _lettersInHand = false;
            foreach (var l in new[] { letter0, letter1 }) l.SetParent(transform, true);
            ledger.SetPositionAndRotation(_ledgerHome.pos, _ledgerHome.rot);
            SetLedgerOpen(false);
            letter0.gameObject.SetActive(true); letter1.gameObject.SetActive(true);
            bell.SetParent(transform, true);
            bell.SetPositionAndRotation(_bellHome.pos, _bellHome.rot);
            if (strap) strap.gameObject.SetActive(h.done);
            if (h.done)
            {
                letter0.gameObject.SetActive(false); letter1.gameObject.SetActive(false);
                SetLedgerOpen(false);
            }
            else if (h.whatIf)
            {
                // ledger drawn back over the letters, bell standing on its page
                letter0.SetPositionAndRotation(_l0Home.pos, _l0Home.rot);
                letter1.SetPositionAndRotation(_l1Home.pos, _l1Home.rot);
                ledger.SetPositionAndRotation(_ledgerHome.pos + Vector3.up * 0.002f, _ledgerHome.rot);
                SetLedgerOpen(true);
                bell.SetPositionAndRotation(ledger.position + Vector3.up * 0.031f + _right * 0.06f, _bellHome.rot);
            }
            else if (h.lifted)
            {
                var o = LedgerOpenRight(); ledger.SetPositionAndRotation(o.pos, o.rot); SetLedgerOpen(true);
                if (h.examined)
                {
                    var a = LettersFaceUp(0); var b = LettersFaceUp(1);
                    letter0.SetPositionAndRotation(a.pos, a.rot); letter1.SetPositionAndRotation(b.pos, b.rot);
                }
                else { letter0.SetPositionAndRotation(_l0Home.pos, _l0Home.rot); letter1.SetPositionAndRotation(_l1Home.pos, _l1Home.rot); }
            }
            SetPatient(h.whatIf);
            SetFlat(h.whatIf, true);
        }

        void SetLedgerOpen(bool open)
        {
            if (!ledgerCover) return;
            ledgerCover.localRotation = open ? Quaternion.AngleAxis(178f, LongAxisLocal(ledgerCover)) : Quaternion.identity;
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

        void SetPatient(bool standing)
        {
            if (patientSeated) patientSeated.gameObject.SetActive(!standing);
            if (patientStanding) patientStanding.gameObject.SetActive(standing);
        }

        // ------------------------------------------------------------------ actions
        IEnumerator LiftLedger()
        {
            // he lifts it away with both hands and lays it open at today's page on his right
            Arms.Claim(true); Arms.Claim(false);
            Vector3 c = ledger.position;
            StartCoroutine(Arms.Move(false, () => Grip(c - _right * 0.115f + Vector3.up * 0.016f, _fwd + _right * 0.6f, 5f, 40f), HandRig.Socket.Grip, Poses.Cylinder, 0.8f, 0.03f));
            yield return Arms.Move(true, () => Grip(c + _right * 0.115f + Vector3.up * 0.016f, _fwd - _right * 0.6f, 5f, -40f), HandRig.Socket.Grip, Poses.Cylinder, 0.8f, 0.03f);
            Arms.Attach(ledger, true, HandRig.Socket.Grip);
            Snd?.Play("SFX/book_lift", ledger.position, 0.6f);
            var mid = new PoseTR(Vector3.Lerp(ledger.position, LedgerOpenRight().pos, 0.5f) + Vector3.up * 0.12f, ledger.rotation);
            StartCoroutine(Arms.Retract(false, 0.8f));
            yield return Arms.Move(true, () => Arms.SocketForProp(ledger, true, HandRig.Socket.Grip, mid), HandRig.Socket.Grip, Poses.Cylinder, 0.6f, 0f);
            yield return Arms.Move(true, () => Arms.SocketForProp(ledger, true, HandRig.Socket.Grip, LedgerOpenRight()), HandRig.Socket.Grip, Poses.Cylinder, 0.6f, 0f);
            Arms.Detach(ledger, transform);
            Snd?.Play("SFX/book_down", ledger.position, 0.6f);
            yield return Arms.Move(true, () => Grip(ledgerCover.position + _right * 0.08f + Vector3.up * 0.01f, _fwd, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.4f, 0.01f);
            yield return HingeCover(true);
            GameStore.Write("hongKong.lifted", s => s.hongKong.lifted = true);
            StartCoroutine(Arms.Retract(true, 0.6f));
            yield return Say("H02", S.Heard("H02"));
        }

        IEnumerator HingeCover(bool open)
        {
            if (!ledgerCover) yield break;
            Snd?.Play(open ? "SFX/book_open" : "SFX/book_close", ledger.position, 0.6f);
            var r0 = ledgerCover.localRotation;
            var r1 = open ? Quaternion.AngleAxis(178f, LongAxisLocal(ledgerCover)) : Quaternion.identity;
            for (float k = 0; k < 1; k += Time.deltaTime / 0.7f) { ledgerCover.localRotation = Quaternion.Slerp(r0, r1, Ease.InOutCubic(k)); yield return null; }
            ledgerCover.localRotation = r1;
        }

        IEnumerator ExamineLetters()
        {
            // he turns the upper one over and raises both, fanned, to the slatted light
            Arms.Claim(false);
            yield return Arms.Move(false, () => Grip(letter1.position + Vector3.up * 0.003f - _fwd * 0.05f, _fwd + _right * 0.2f, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.7f, 0.03f);
            letter0.SetParent(letter1, true);
            Arms.Attach(letter1, false, HandRig.Socket.Pinch);
            Snd?.Play("SFX/paper_lift_1", letter1.position, 0.6f);
            // held by the near edge, raised like a page: the pinching hand stays below the letters, never between them and the eye
            PoseTR Reading() => ReadingPose(0.42f, 0.13f, -0.07f, 30f);
            yield return Arms.Move(false, () => Arms.SocketForProp(letter1, false, HandRig.Socket.Pinch, Reading()), HandRig.Socket.Pinch, Poses.HoldSheet, 0.9f, 0.03f);
            // fan them a little
            var fan = new PoseTR(letter0.localPosition + new Vector3(0.03f, 0.0008f, 0.02f), letter0.localRotation * Quaternion.Euler(0, 9f, 0));
            StartCoroutine(TweenLocal(letter0, fan, 0.5f));
            bool done = false;
            Snd?.Cue("H03", S.Heard("H03"), () => done = true);
            while (!done) { Arms.L.rig.SetTarget(Arms.SocketForProp(letter1, false, HandRig.Socket.Pinch, Reading()), HandRig.Socket.Pinch); yield return null; }
            GameStore.Write("hongKong.examined", s => s.hongKong.examined = true);
            _lettersInHand = true;
            StartCoroutine(KeepLetters());
        }

        static IEnumerator TweenLocal(Transform t, PoseTR to, float dur)
        {
            var p0 = t.localPosition; var r0 = t.localRotation;
            for (float k = 0; k < 1; k += Time.deltaTime / dur)
            {
                float e = Ease.MinJerk(k);
                t.localPosition = Vector3.Lerp(p0, to.pos, e); t.localRotation = Quaternion.Slerp(r0, to.rot, e);
                yield return null;
            }
        }

        IEnumerator KeepLetters()
        {
            float k = 0;
            var from = Arms.L.rig.SocketPose(HandRig.Socket.Pinch);
            while (_lettersInHand && Active)
            {
                k = Mathf.Min(1, k + Time.deltaTime / 0.9f);
                Arms.L.rig.SetTarget(PoseTR.Lerp(from, LowerLeftHold(), Ease.MinJerk(k)), HandRig.Socket.Pinch);
                Arms.L.rig.TargetPose = Poses.HoldSheet;
                yield return null;
            }
        }

        IEnumerator SetLettersDown()
        {
            if (!_lettersInHand) yield break;
            _lettersInHand = false;
            var by = LettersFaceUp(1);
            yield return Arms.Move(false, () => Arms.SocketForProp(letter1, false, HandRig.Socket.Pinch, by), HandRig.Socket.Pinch, Poses.PinchPaper, 0.8f, 0.03f);
            Arms.Detach(letter1, transform);
            letter0.SetParent(transform, true);
            var a = LettersFaceUp(0);
            letter0.SetPositionAndRotation(a.pos, a.rot);
            yield return Arms.Retract(false, 0.5f);
        }

        IEnumerator Commit()
        {
            // he ties the two letters crosswise with linen tape, lays them in the bag, buckles the strap
            _lettersInHand = false;
            Arms.Claim(true);
            var tie = LowerLeftHold(); tie.pos += _right * 0.08f + Vector3.up * 0.05f;
            yield return Arms.Move(false, () => Arms.SocketForProp(letter1, false, HandRig.Socket.Pinch, new PoseTR(tie.pos, Quaternion.LookRotation(_fwd, Vector3.up))), HandRig.Socket.Pinch, Poses.HoldSheet, 0.7f, 0.02f);
            Snd?.Play("SFX/tape_tie", tie.pos, 0.6f);
            for (int i = 0; i < 2; i++)
            {
                yield return Arms.Move(true, () => Grip(letter1.position + Vector3.up * 0.03f + _right * 0.04f, _fwd - _right * 0.4f, 40f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.35f, 0.02f);
                yield return Arms.Move(true, () => Grip(letter1.position + Vector3.up * 0.02f - _right * 0.04f, _fwd - _right * 0.4f, 40f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.35f, 0.02f);
            }
            var mouth = T("HK_BagMouth");
            Vector3 mp = mouth ? mouth.position : bag.position + Vector3.up * 0.18f;
            var inBag = new PoseTR(mp + Vector3.down * 0.06f, Quaternion.LookRotation(Vector3.up, -_fwd));
            StartCoroutine(Arms.Retract(true, 0.5f));
            yield return Arms.Move(false, () => Arms.SocketForProp(letter1, false, HandRig.Socket.Pinch, new PoseTR(mp + Vector3.up * 0.10f, inBag.rot)), HandRig.Socket.Pinch, Poses.PinchPaper, 0.9f, 0.05f);
            yield return Arms.Move(false, () => Arms.SocketForProp(letter1, false, HandRig.Socket.Pinch, inBag), HandRig.Socket.Pinch, Poses.PinchPaper, 0.4f, 0f);
            Arms.Detach(letter1, bag);
            Snd?.Play("SFX/paper_in_bag", mp, 0.6f);
            StartCoroutine(Arms.Retract(false, 0.7f));
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(mp + Vector3.up * 0.06f - _fwd * 0.05f, _fwd, 40f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.02f);
            if (strap) strap.gameObject.SetActive(true);
            Snd?.Play("SFX/buckle_click", mp, 0.8f);
            yield return new WaitForSeconds(0.2f);
            letter0.gameObject.SetActive(false); letter1.gameObject.SetActive(false);
            StartCoroutine(Arms.Retract(true, 0.6f));
            yield return Say("H05", S.Heard("H05"));
            GameStore.Write("hongKong.done", s => s.hongKong.done = true);
            // he closes the ledger on the line he did not tick
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(ledger.position - _right * 0.1f + Vector3.up * 0.04f, _fwd, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.02f);
            yield return HingeCover(false);
            StartCoroutine(Arms.Retract(true, 0.6f));
            Snd?.Play("SFX/AUD_HK_WHISTLE", transform.position + _right * 6f, 0.55f, Bus.Sfx, 1f, 3f, 40f);
            yield return new WaitForSeconds(3f);
            GameFlow.I.Travel(RoomId.HongKong, RoomId.FortSantiago);
        }

        IEnumerator RingBell()
        {
            // he slides the letters back onto the desk, draws the open ledger over them, and rings
            yield return SetLettersDown();
            letter0.SetParent(transform, true);
            yield return Tween(letter1, _l1Home, 0.5f);
            yield return Tween(letter0, _l0Home, 0.3f);
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(ledger.position - _right * 0.08f + Vector3.up * 0.02f, _fwd, 20f), HandRig.Socket.Grip, Poses.Open, 0.6f, 0.03f);
            Arms.Attach(ledger, true, HandRig.Socket.Grip);
            var over = new PoseTR(_ledgerHome.pos + Vector3.up * 0.002f, _ledgerHome.rot);
            yield return Arms.Move(true, () => Arms.SocketForProp(ledger, true, HandRig.Socket.Grip, over), HandRig.Socket.Grip, Poses.Open, 0.8f, 0.04f);
            Arms.Detach(ledger, transform);
            Snd?.Play("SFX/book_slide", ledger.position, 0.6f);
            var grip = T("HK_HandbellGrip");
            yield return Arms.Move(true, () => Grip(grip ? grip.position : bell.position + Vector3.up * 0.12f, _fwd, 0f, -10f), HandRig.Socket.Grip, Poses.PowerGrip, 0.6f, 0.03f);
            Arms.Attach(bell, true, HandRig.Socket.Grip);
            var up = new PoseTR(bell.position + Vector3.up * 0.10f, bell.rotation);
            yield return Arms.Move(true, () => Arms.SocketForProp(bell, true, HandRig.Socket.Grip, up), HandRig.Socket.Grip, Poses.PowerGrip, 0.4f, 0f);
            Snd?.Play("SFX/AUD_HK_BELL", bell.position, 0.9f);
            for (int i = 0; i < 3; i++)
            {
                var a = new PoseTR(up.pos, up.rot * Quaternion.Euler(0, 0, 14f)); var b = new PoseTR(up.pos, up.rot * Quaternion.Euler(0, 0, -14f));
                yield return Arms.Move(true, () => Arms.SocketForProp(bell, true, HandRig.Socket.Grip, a), HandRig.Socket.Grip, Poses.PowerGrip, 0.18f, 0f);
                yield return Arms.Move(true, () => Arms.SocketForProp(bell, true, HandRig.Socket.Grip, b), HandRig.Socket.Grip, Poses.PowerGrip, 0.18f, 0f);
            }
            GameStore.Write("hongKong.whatIf", s => s.hongKong.whatIf = true);
            // the shadow stands; the handle begins to turn; the light goes flatter and greener; the clock louder
            SetPatient(true);
            Snd?.Play("SFX/door_handle", doorGlass ? doorGlass.position : transform.position, 0.6f);
            SetFlat(true, false);
            Snd?.Play("SFX/AUD_HK_WHISTLE", transform.position + _right * 12f, 0.25f, Bus.Sfx, 0.97f, 6f, 60f);
            // he sets the bell down on the ledger's open page
            var onLedger = new PoseTR(ledger.position + Vector3.up * 0.031f + _right * 0.06f, _bellHome.rot);
            yield return Arms.Move(true, () => Arms.SocketForProp(bell, true, HandRig.Socket.Grip, onLedger), HandRig.Socket.Grip, Poses.PowerGrip, 0.6f, 0.03f);
            Arms.Detach(bell, transform);
            Snd?.Play("SFX/bell_knock", bell.position, 0.4f);
            CaptionCard.ShowItalic("T08");
            yield return Arms.Retract(true, 0.6f);
        }

        IEnumerator LedgerRouteBack()
        {
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(bell.position + Vector3.up * 0.12f, _fwd, 0f, -10f), HandRig.Socket.Grip, Poses.PowerGrip, 0.6f, 0.03f);
            Arms.Attach(bell, true, HandRig.Socket.Grip);
            yield return Arms.Move(true, () => Arms.SocketForProp(bell, true, HandRig.Socket.Grip, _bellHome), HandRig.Socket.Grip, Poses.PowerGrip, 0.7f, 0.04f);
            Arms.Detach(bell, transform);
            yield return Arms.Move(true, () => Grip(ledger.position + _right * 0.115f + Vector3.up * 0.016f, _fwd - _right * 0.6f, 5f, -40f), HandRig.Socket.Grip, Poses.Cylinder, 0.6f, 0.02f);
            Arms.Attach(ledger, true, HandRig.Socket.Grip);
            yield return Arms.Move(true, () => Arms.SocketForProp(ledger, true, HandRig.Socket.Grip, LedgerOpenRight()), HandRig.Socket.Grip, Poses.Cylinder, 0.9f, 0.08f);
            Arms.Detach(ledger, transform);
            GameStore.Write("hongKong.whatIf", s => s.hongKong.whatIf = false);
            SetPatient(false);
            SetFlat(false, false);
            yield return Arms.Retract(true, 0.6f);
        }

        IEnumerator Leave()
        {
            yield return SetLettersDown();
            GameFlow.I.Travel(RoomId.HongKong, RoomId.FortSantiago);
        }

        public override void OnExit() { _lettersInHand = false; base.OnExit(); }

        // ------------------------------------------------------------------ light / sound
        void SetFlat(bool flat, bool instant)
        {
            if (_lightRoutine != null) StopCoroutine(_lightRoutine);
            _lightRoutine = StartCoroutine(FlatRoutine(flat, instant ? 0 : 2.5f));
        }

        IEnumerator FlatRoutine(bool flat, float dur)
        {
            float i0 = sun ? sun.intensity : 0, f0 = fill ? fill.intensity : 0;
            Color c0 = sun ? sun.color : Color.white;
            float i1 = flat ? _sunI * 0.45f : _sunI, f1 = flat ? _fillI * 1.35f : _fillI;
            Color c1 = flat ? Color.Lerp(_sunColor, new Color(0.70f, 0.86f, 0.72f), 0.6f) : _sunColor;
            for (float k = 0; k < 1 && dur > 0; k += Time.deltaTime / dur)
            {
                float e = Ease.Smooth(k);
                if (sun) { sun.intensity = Mathf.Lerp(i0, i1, e); sun.color = Color.Lerp(c0, c1, e); }
                if (fill) fill.intensity = Mathf.Lerp(f0, f1, e);
                yield return null;
            }
            if (sun) { sun.intensity = i1; sun.color = c1; }
            if (fill) fill.intensity = f1;
            RoomGrade.SetWhatIf(RoomId.HongKong, flat);
            if (_clock) _clock.volume = AudioDirector.BusVolume(Bus.Ambience) * (flat ? 0.8f : 0.35f);
        }

        protected override void Update()
        {
            base.Update();
            // the wall clock keeps real time
            var now = System.DateTime.Now;
            if (clockMin) clockMin.localRotation = Quaternion.AngleAxis(now.Minute * 6f + now.Second * 0.1f, ClockAxis(clockMin));
            if (clockHr) clockHr.localRotation = Quaternion.AngleAxis((now.Hour % 12) * 30f + now.Minute * 0.5f, ClockAxis(clockHr));
        }

        Vector3 _clockAxis; bool _clockAxisInit;
        Vector3 ClockAxis(Transform hand)
        {
            if (!_clockAxisInit)
            {
                _clockAxisInit = true;
                var mf = hand.GetComponent<MeshFilter>();
                var s = mf && mf.sharedMesh ? mf.sharedMesh.bounds.size : Vector3.one;
                // the thin axis of a clock hand is its rotation axis
                _clockAxis = s.x <= s.y && s.x <= s.z ? Vector3.right : (s.y <= s.z ? Vector3.up : Vector3.forward);
            }
            return _clockAxis;
        }
    }
}
