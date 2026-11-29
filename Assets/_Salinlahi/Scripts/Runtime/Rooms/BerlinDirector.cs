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
    /// INT. A RENTED ROOM, BERLIN — March 1887 (screenplay §5).
    public class BerlinDirector : RoomDirector
    {
        public static BerlinDirector I { get; private set; }
        public Transform Proof => proof;

        Transform proof, manuscript, topSheet, slip, tray, drawer, ribbon, gloveL, gloveR, hat;
        Light sun, fill;
        Transform shaft;
        Vector3 _fwd, _right;
        float _top;
        PoseTR _proofHome, _topHome, _slipHome, _msHome, _drawerHome, _trayHome;
        Color _sunColor; float _sunI, _fillI;
        bool _slipInHand;
        Coroutine _lightRoutine;

        protected override void Awake()
        {
            base.Awake();
            I = this;
            id = RoomId.Berlin;
            hintKey = "T05"; cardKey = "T02";
        }

        void Start()
        {
            proof = T("BER_Proof"); manuscript = T("BER_Manuscript"); topSheet = T("BER_TopSheet"); slip = T("BER_LoanSlip");
            tray = T("BER_Tray"); drawer = T("BER_Drawer"); ribbon = T("BER_Ribbon");
            gloveL = T("BER_GloveL"); gloveR = T("BER_GloveR"); hat = T("BER_Hat");
            sun = T("BER_Sun")?.GetComponent<Light>(); fill = T("BER_Fill")?.GetComponent<Light>();
            shaft = T("BER_SunShaft");
            _fwd = Vector3.ProjectOnPlane(seatEye.forward, Vector3.up).normalized;
            _right = Vector3.Cross(Vector3.up, _fwd);
            _top = manuscript.position.y;
            _proofHome = PoseTR.Of(proof); _topHome = PoseTR.Of(topSheet); _slipHome = PoseTR.Of(slip);
            _msHome = PoseTR.Of(manuscript); _drawerHome = PoseTR.Of(drawer); _trayHome = PoseTR.Of(tray);
            if (sun) { _sunColor = sun.color; _sunI = sun.intensity; }
            if (fill) _fillI = fill.intensity;
            BindProps();
        }

        void BindProps()
        {
            Bind("BER_Proof", "Proof", "T11", false, () => !S.berlin.whatIf || true, () => Run(Leave(), "Proof", "Travel"),
                () => StartCoroutine(Nudge(proof, _right, 6f, 0.4f, proof.position)),
                () => Grip(proof.position + Vector3.up * 0.04f - _fwd * 0.05f, _fwd + _right * 0.3f, 30f), Poses.PinchPaper);
            Bind("BER_TopSheet", "TopSheet", null, false, () => !S.berlin.lifted, () => Run(LiftTopSheet(), "TopSheet", "Lift"),
                () => StartCoroutine(Nudge(topSheet, _fwd, 5f, 0.4f, topSheet.position - _right * 0.1f)),
                () => Grip(topSheet.position + Vector3.up * 0.04f - _fwd * 0.10f - _right * 0.06f, _fwd + _right * 0.3f, 30f), Poses.PinchPaper);
            Bind("BER_LoanSlip", "Slip", null, false, () => S.berlin.lifted && !_slipInHand && !S.berlin.whatIf, () => Run(ExamineSlip(), "Slip", "Examine"),
                () => StartCoroutine(Tween(slip, new PoseTR(slip.position + _right * 0.004f, slip.rotation), 0.2f)),
                () => Grip(slip.position + Vector3.up * 0.04f - _fwd * 0.04f, _fwd + _right * 0.2f, 30f), Poses.PinchPaper);
            var dr = Bind("BER_Drawer", "Drawer", null, true, () => S.berlin.examined && (!S.berlin.done) && !HesitationPending(),
                () => Run(S.berlin.whatIf ? DrawerBack() : DrawerWhatIf(), "Drawer", S.berlin.whatIf ? "RouteBack" : "WhatIf"),
                () => { Snd?.Play("SFX/drawer_knock", drawer.position, 0.6f); StartCoroutine(Rattle(drawer, 0.0012f, 0.15f)); },
                () => Grip(drawer.position + Vector3.up * 0.02f - _fwd * 0.05f, _fwd, 10f), Poses.Open);
            var tr = Bind("BER_Tray", "Tray", null, true, () => S.berlin.examined && !S.berlin.whatIf && !S.berlin.done && !HesitationPending(),
                () => Run(Commit(), "Tray", "Commit"),
                () => { Snd?.Play("SFX/tray_knock", tray.position, 0.6f); },
                () => Grip(tray.position + Vector3.up * 0.05f - _fwd * 0.08f, _fwd, 25f), Poses.Open);
            dr.OnGazeFirst = Hesitate; tr.OnGazeFirst = Hesitate;
            Bind("BER_Ribbon", "Ribbon", null, true, () => false, () => { }, () => StartCoroutine(Rattle(ribbon, 0.001f, 0.3f)));
        }

        bool HesitationPending() => S.berlin.examined && !S.berlin.hesitationHeard && _slipInHand;

        void Hesitate()
        {
            if (!Active || !S.berlin.examined || S.berlin.hesitationHeard || S.berlin.done || S.berlin.whatIf) return;
            if (Busy) return;
            GameStore.Write("berlin.hesitation", s => s.berlin.hesitationHeard = true);
            // his hand hovers between the two while he weighs them; the ring will not start until he has finished
            SayAsync("B04");
            StartCoroutine(HoverBetween());
        }

        IEnumerator HoverBetween()
        {
            if (!Arms.Claim(true)) yield break;
            var mid = (drawer.position + tray.position) * 0.5f + Vector3.up * 0.12f - _fwd * 0.08f;
            yield return Arms.Move(true, () => Grip(mid, _fwd, 20f), HandRig.Socket.Grip, Poses.Hover, 1.0f, 0.03f);
            float t = 0;
            while (Snd != null && Snd.CurrentCue == "B04")
            {
                t += Time.deltaTime;
                var p = Grip(mid + _right * Mathf.Sin(t * 0.9f) * 0.05f, _fwd, 20f);
                Arms.R.rig.SetTarget(p, HandRig.Socket.Grip);
                yield return null;
            }
            yield return Arms.Retract(true, 0.8f);
        }

        protected override IEnumerable<Interactable> NextUsable()
        {
            var b = S.berlin;
            if (b.done) yield break;
            if (b.whatIf) { yield return props["Drawer"]; yield break; }
            if (!b.lifted) { yield return props["TopSheet"]; yield break; }
            if (!b.examined) { yield return props["Slip"]; yield break; }
            yield return props["Drawer"]; yield return props["Tray"];
        }

        public override void OnEnter(bool firstVisit)
        {
            base.OnEnter(firstVisit);
            Card("T02", firstVisit ? 3f : 2f);
            if (!S.Heard("B01")) StartCoroutine(Entry());
        }

        IEnumerator Entry()
        {
            BreathFX.Puff();
            yield return new WaitForSeconds(2f);
            if (Active) SayAsync("B01");
        }

        public override void PlaceIdleHands(bool snap)
        {
            if (!Arms) return;
            Arms.SeatForward = _fwd;
            Vector3 c = _msHome.pos;
            Arms.SetRest(false, Grip(c - _right * 0.24f - _fwd * 0.16f + Vector3.up * 0.03f, _fwd + _right * 0.35f, 8f, 8f), Poses.Relaxed, HandRig.Socket.Grip, snap);
            Arms.SetRest(true, Grip(c + _right * 0.20f - _fwd * 0.17f + Vector3.up * 0.03f, _fwd - _right * 0.3f, 8f, -8f), Poses.Relaxed, HandRig.Socket.Grip, snap);
        }

        // ------------------------------------------------------------------ state → world
        public override void ApplyState()
        {
            var b = S.berlin;
            _slipInHand = false;
            if (Arms && Arms.L.scripted && slip && slip.parent && slip.parent.name.Contains("Socket")) Arms.Release(false);
            proof.SetParent(transform, true); slip.SetParent(transform, true);
            proof.SetPositionAndRotation(_proofHome.pos, _proofHome.rot);
            topSheet.SetPositionAndRotation(b.lifted ? TopAsidePose().pos : _topHome.pos, b.lifted ? TopAsidePose().rot : _topHome.rot);
            manuscript.gameObject.SetActive(true);
            drawer.SetPositionAndRotation(_drawerHome.pos, _drawerHome.rot);
            manuscript.SetPositionAndRotation(_msHome.pos, _msHome.rot);
            ribbon.gameObject.SetActive(!b.whatIf);
            slip.gameObject.SetActive(true);
            if (b.done)
            {
                var pt = ProofInTrayPose();
                proof.SetParent(tray, true); proof.SetPositionAndRotation(pt.pos, pt.rot);
                var st = SlipOnProofPose(pt);
                slip.SetParent(tray, true); slip.SetPositionAndRotation(st.pos, st.rot);
            }
            else if (b.whatIf)
            {
                var ms = ManuscriptInDrawerPose();
                manuscript.SetParent(drawer, true);
                drawer.SetPositionAndRotation(DrawerPose(0.015f).pos, _drawerHome.rot);
                manuscript.SetPositionAndRotation(ms.pos, ms.rot);
                topSheet.gameObject.SetActive(false);
                slip.SetPositionAndRotation(SlipByRightHand().pos, SlipByRightHand().rot);
            }
            else if (b.examined)
            {
                var p = SlipByRightHand(); slip.SetPositionAndRotation(p.pos, p.rot);
            }
            else slip.SetPositionAndRotation(_slipHome.pos, _slipHome.rot);
            if (!b.whatIf) { manuscript.SetParent(transform, true); topSheet.gameObject.SetActive(true); }
            foreach (var x in new[] { gloveL, gloveR, hat }) if (x) x.gameObject.SetActive(!b.whatIf);
            SetCold(b.whatIf, true);
            Snd?.SetBedImmediate(RoomId.Berlin, Snd.BedGain(RoomId.Berlin));
            if (b.done) PressLoop(true);
        }

        PoseTR TopAsidePose()
        {
            Vector3 p = _topHome.pos - _right * 0.25f + _fwd * 0.02f; p.y = _top + 0.0006f;
            Vector3 longL = _topHome.rot * Vector3.right;
            return new PoseTR(p, Quaternion.AngleAxis(180f, _fwd) * _topHome.rot);
        }
        PoseTR SlipByRightHand()
        {
            Vector3 p = _msHome.pos + _right * 0.16f - _fwd * 0.10f; p.y = _top + 0.0006f;
            return new PoseTR(p, Quaternion.AngleAxis(12f, Vector3.up) * _slipHome.rot);
        }
        PoseTR ProofInTrayPose()
        {
            var lr = Quaternion.FromToRotation(Vector3.ProjectOnPlane(_proofHome.rot * Vector3.forward, Vector3.up), Vector3.ProjectOnPlane(_trayHome.rot * Vector3.forward, Vector3.up));
            return new PoseTR(_trayHome.pos + Vector3.up * 0.0095f, lr * _proofHome.rot);
        }
        PoseTR SlipOnProofPose(PoseTR proofPose) => new PoseTR(proofPose.pos + Vector3.up * 0.0006f - _fwd * 0.04f + _right * 0.01f, Quaternion.AngleAxis(-6f, Vector3.up) * proofPose.rot);
        PoseTR DrawerPose(float open) => new PoseTR(_drawerHome.pos - _fwd * open, _drawerHome.rot);
        PoseTR ManuscriptInDrawerPose() => new PoseTR(_drawerHome.pos - _fwd * 0.015f + _fwd * 0.20f + Vector3.up * -0.030f, _msHome.rot);

        // ------------------------------------------------------------------ actions
        IEnumerator LiftTopSheet()
        {
            Arms.Claim(false);
            Vector3 corner = _topHome.pos - _right * 0.10f - _fwd * 0.14f + Vector3.up * 0.002f;
            yield return Arms.Move(false, () => Grip(corner, _fwd + _right * 0.3f, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.75f, 0.03f);
            Arms.Attach(topSheet, false, HandRig.Socket.Pinch);
            Snd?.Play("SFX/paper_lift_2", topSheet.position, 0.7f);
            var aside = TopAsidePose();
            var mid = new PoseTR(Vector3.Lerp(topSheet.position, aside.pos, 0.5f) + Vector3.up * 0.14f, Quaternion.Slerp(topSheet.rotation, aside.rot, 0.5f));
            yield return Arms.Move(false, () => Arms.SocketForProp(topSheet, false, HandRig.Socket.Pinch, mid), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0f);
            yield return Arms.Move(false, () => Arms.SocketForProp(topSheet, false, HandRig.Socket.Pinch, aside), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0f);
            Arms.Detach(topSheet, transform);
            topSheet.SetPositionAndRotation(aside.pos, aside.rot);
            Snd?.Play("SFX/paper_down_2", topSheet.position, 0.6f);
            GameStore.Write("berlin.lifted", s => s.berlin.lifted = true);
            StartCoroutine(Arms.Retract(false, 0.6f));
            yield return Say("B02", S.Heard("B02"));
        }

        IEnumerator ExamineSlip()
        {
            Arms.Claim(false);
            yield return Arms.Move(false, () => Grip(slip.position + Vector3.up * 0.002f - _fwd * 0.07f, _fwd + _right * 0.2f, 30f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.7f, 0.03f);
            Arms.Attach(slip, false, HandRig.Socket.Pinch);
            Snd?.Play("SFX/paper_lift_1", slip.position, 0.6f);
            // up to reading distance, turned to the window light
            yield return Arms.Move(false, () => Arms.SocketForProp(slip, false, HandRig.Socket.Pinch, ReadingPose(0.30f, 0.05f, -0.02f, 18f)), HandRig.Socket.Pinch, Poses.HoldSheet, 0.9f, 0.03f);
            bool first = !S.Heard("B03");
            bool done = false;
            Snd?.Cue("B03", !first, () => done = true);
            while (!done)
            {
                Arms.L.rig.SetTarget(Arms.SocketForProp(slip, false, HandRig.Socket.Pinch, ReadingPose(0.30f, 0.05f, -0.02f, 18f)), HandRig.Socket.Pinch);
                yield return null;
            }
            GameStore.Write("berlin.examined", s => s.berlin.examined = true);
            // when the eyes leave it, the slip stays between his fingers at the lower left of the frame
            _slipInHand = true;
            StartCoroutine(KeepSlip());
        }

        IEnumerator KeepSlip()
        {
            float k = 0;
            var from = Arms.L.rig.SocketPose(HandRig.Socket.Pinch);
            while (_slipInHand && Active)
            {
                k = Mathf.Min(1, k + Time.deltaTime / 0.9f);
                Arms.L.rig.SetTarget(PoseTR.Lerp(from, LowerLeftHold(), Ease.MinJerk(k)), HandRig.Socket.Pinch);
                Arms.L.rig.TargetPose = Poses.HoldSheet;
                yield return null;
            }
        }

        IEnumerator SetSlipDown()
        {
            if (!_slipInHand) yield break;
            _slipInHand = false;
            var by = SlipByRightHand();
            yield return Arms.Move(false, () => Arms.SocketForProp(slip, false, HandRig.Socket.Pinch, by), HandRig.Socket.Pinch, Poses.PinchPaper, 0.8f, 0.03f);
            Arms.Detach(slip, transform);
            slip.SetPositionAndRotation(by.pos, by.rot);
            yield return Arms.Retract(false, 0.5f);
        }

        IEnumerator Commit()
        {
            // he takes up the proof, pencils his initials and a stroke in its margin, lays the slip on it,
            // and slides both into the tray, squared to the desk edge
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(proof.position + _right * 0.06f + Vector3.up * 0.03f, _fwd - _right * 0.3f, 40f), HandRig.Socket.Pen, Poses.PenTripod, 0.7f, 0.03f);
            var pencil = Snd != null ? Snd.Play("SFX/pencil_mark", proof.position, 0.6f) : null;
            for (float k = 0; k < 1; k += Time.deltaTime / 1.1f)
            {
                var p = Grip(proof.position + _right * (0.06f - 0.02f * k) + _fwd * (0.06f + Mathf.Sin(k * 30f) * 0.004f) + Vector3.up * 0.022f, _fwd - _right * 0.3f, 40f);
                Arms.R.rig.SetTarget(p, HandRig.Socket.Pen);
                yield return null;
            }
            FortSantiagoDirector.I?.SetMarkedPublic(true);
            // the slip comes down onto the proof
            _slipInHand = false;
            var onProof = SlipOnProofPose(PoseTR.Of(proof));
            yield return Arms.Move(false, () => Arms.SocketForProp(slip, false, HandRig.Socket.Pinch, new PoseTR(onProof.pos + Vector3.up * 0.04f, onProof.rot)), HandRig.Socket.Pinch, Poses.PinchPaper, 0.7f, 0.02f);
            yield return Arms.Move(false, () => Arms.SocketForProp(slip, false, HandRig.Socket.Pinch, onProof), HandRig.Socket.Pinch, Poses.PinchPaper, 0.3f, 0f);
            Arms.Detach(slip, proof);
            StartCoroutine(Arms.Retract(false, 0.6f));
            // slide both into the tray
            yield return Arms.Move(true, () => Grip(proof.position - _fwd * 0.10f + Vector3.up * 0.012f, _fwd, 10f), HandRig.Socket.Palm, Poses.Flat, 0.5f, 0.02f);
            Arms.Attach(proof, true, HandRig.Socket.Palm);
            var inTray = ProofInTrayPose();
            Snd?.Play("SFX/paper_slide_2", proof.position, 0.6f);
            yield return Arms.Move(true, () => Arms.SocketForProp(proof, true, HandRig.Socket.Palm, new PoseTR(inTray.pos + Vector3.up * 0.03f, inTray.rot)), HandRig.Socket.Palm, Poses.Flat, 0.8f, 0.03f);
            yield return Arms.Move(true, () => Arms.SocketForProp(proof, true, HandRig.Socket.Palm, inTray), HandRig.Socket.Palm, Poses.Flat, 0.3f, 0f);
            Arms.Detach(proof, tray);
            proof.SetPositionAndRotation(inTray.pos, inTray.rot);
            // he squares the tray to the desk edge
            yield return Arms.Move(true, () => Grip(tray.position - _fwd * 0.17f + Vector3.up * 0.02f, _fwd, 10f), HandRig.Socket.Grip, Poses.Open, 0.45f, 0.01f);
            var sq = new PoseTR(_trayHome.pos - _fwd * 0.01f, Quaternion.LookRotation(_fwd, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(_fwd, Vector3.up)) * Quaternion.FromToRotation(_trayHome.rot * Vector3.forward, Vector3.ProjectOnPlane(_trayHome.rot * Vector3.forward, Vector3.up)) * _trayHome.rot);
            yield return Tween(tray, new PoseTR(sq.pos, Quaternion.LookRotation(_fwd, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(_trayHome.rot * Vector3.forward, Vector3.up).normalized, Vector3.up)) * _trayHome.rot), 0.35f);
            Snd?.Play("SFX/tray_knock", tray.position, 0.5f);
            StartCoroutine(Arms.Retract(true, 0.7f));
            yield return Say("B05", S.Heard("B05"));
            GameStore.Write("berlin.done", s => s.berlin.done = true);
            PressLoop(true);
            // three seconds in which nothing happens, then the return starts by itself
            yield return new WaitForSeconds(3f);
            GameFlow.I.Travel(RoomId.Berlin, RoomId.FortSantiago);
        }

        IEnumerator DrawerWhatIf()
        {
            _slipInHand = false;
            yield return SetSlipDown();
            Arms.Claim(true);
            // open the drawer
            yield return Arms.Move(true, () => Grip(drawer.position - _fwd * 0.02f + Vector3.up * 0.0f, _fwd, 5f, 0f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.02f);
            Arms.Attach(drawer, true, HandRig.Socket.Pinch);
            Snd?.Play("SFX/drawer_open", drawer.position, 0.7f);
            yield return Arms.Move(true, () => Arms.SocketForProp(drawer, true, HandRig.Socket.Pinch, DrawerPose(0.24f)), HandRig.Socket.Pinch, Poses.PinchPaper, 0.7f, 0f);
            Arms.Detach(drawer, transform);
            drawer.SetPositionAndRotation(DrawerPose(0.24f).pos, _drawerHome.rot);
            // square the manuscript and lay it in
            Arms.Claim(false);
            topSheet.SetParent(manuscript, true);
            StartCoroutine(Arms.Move(false, () => Grip(manuscript.position - _right * 0.11f + Vector3.up * 0.03f, _fwd + _right * 0.4f, 10f, 30f), HandRig.Socket.Grip, Poses.Cylinder, 0.7f, 0.03f));
            yield return Arms.Move(true, () => Grip(manuscript.position + _right * 0.11f + Vector3.up * 0.03f, _fwd - _right * 0.4f, 10f, -30f), HandRig.Socket.Grip, Poses.Cylinder, 0.7f, 0.03f);
            Arms.Attach(manuscript, true, HandRig.Socket.Grip);
            Snd?.Play("SFX/paper_stack", manuscript.position, 0.7f);
            var inDrawer = new PoseTR(DrawerPose(0.24f).pos + _fwd * 0.20f - Vector3.up * 0.03f, _msHome.rot);
            StartCoroutine(Arms.Retract(false, 0.8f));
            yield return Arms.Move(true, () => Arms.SocketForProp(manuscript, true, HandRig.Socket.Grip, new PoseTR(inDrawer.pos + Vector3.up * 0.08f, inDrawer.rot)), HandRig.Socket.Grip, Poses.Cylinder, 0.8f, 0.05f);
            yield return Arms.Move(true, () => Arms.SocketForProp(manuscript, true, HandRig.Socket.Grip, inDrawer), HandRig.Socket.Grip, Poses.Cylinder, 0.35f, 0f);
            Arms.Detach(manuscript, drawer);
            topSheet.gameObject.SetActive(false);
            ribbon.gameObject.SetActive(false);
            // push the drawer to a finger's width; page edges show in the gap
            yield return Arms.Move(true, () => Grip(drawer.position - _fwd * 0.012f, _fwd, 0f), HandRig.Socket.Palm, Poses.Flat, 0.4f, 0.01f);
            Arms.Attach(drawer, true, HandRig.Socket.Palm);
            Snd?.Play("SFX/drawer_close", drawer.position, 0.7f);
            yield return Arms.Move(true, () => Arms.SocketForProp(drawer, true, HandRig.Socket.Palm, DrawerPose(0.015f)), HandRig.Socket.Palm, Poses.Flat, 0.6f, 0f);
            Arms.Detach(drawer, transform);
            GameStore.Write("berlin.whatIf", s => s.berlin.whatIf = true);
            StartCoroutine(Arms.Retract(true, 0.7f));
            // the window light drops two stops colder; a street door closes below; the chair is bare
            SetCold(true, false);
            Snd?.Play("SFX/street_door", transform.position + _fwd * 3f - Vector3.up * 3f, 0.5f, Bus.Sfx, 1f, 2f, 20f);
            foreach (var x in new[] { gloveL, gloveR, hat }) if (x) x.gameObject.SetActive(false);
            CaptionCard.ShowItalic("T07");
        }

        IEnumerator DrawerBack()
        {
            Arms.Claim(true);
            yield return Arms.Move(true, () => Grip(drawer.position - _fwd * 0.02f, _fwd, 5f), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0.02f);
            Arms.Attach(drawer, true, HandRig.Socket.Pinch);
            Snd?.Play("SFX/drawer_open", drawer.position, 0.7f);
            yield return Arms.Move(true, () => Arms.SocketForProp(drawer, true, HandRig.Socket.Pinch, DrawerPose(0.24f)), HandRig.Socket.Pinch, Poses.PinchPaper, 0.6f, 0f);
            Arms.Detach(drawer, transform);
            yield return Arms.Move(true, () => Grip(manuscript.position + _right * 0.11f + Vector3.up * 0.03f, _fwd - _right * 0.4f, 10f, -30f), HandRig.Socket.Grip, Poses.Cylinder, 0.6f, 0.02f);
            Arms.Attach(manuscript, true, HandRig.Socket.Grip);
            yield return Arms.Move(true, () => Arms.SocketForProp(manuscript, true, HandRig.Socket.Grip, new PoseTR(_msHome.pos + Vector3.up * 0.06f, _msHome.rot)), HandRig.Socket.Grip, Poses.Cylinder, 0.8f, 0.05f);
            yield return Arms.Move(true, () => Arms.SocketForProp(manuscript, true, HandRig.Socket.Grip, _msHome), HandRig.Socket.Grip, Poses.Cylinder, 0.35f, 0f);
            Arms.Detach(manuscript, transform);
            Snd?.Play("SFX/paper_stack", manuscript.position, 0.6f);
            topSheet.SetParent(transform, true);
            topSheet.gameObject.SetActive(true);
            ribbon.gameObject.SetActive(true);
            yield return Arms.Move(true, () => Grip(drawer.position - _fwd * 0.012f, _fwd, 0f), HandRig.Socket.Palm, Poses.Flat, 0.5f, 0.01f);
            Arms.Attach(drawer, true, HandRig.Socket.Palm);
            yield return Arms.Move(true, () => Arms.SocketForProp(drawer, true, HandRig.Socket.Palm, DrawerPose(0.03f)), HandRig.Socket.Palm, Poses.Flat, 0.5f, 0f);
            Arms.Detach(drawer, transform);
            Snd?.Play("SFX/drawer_close", drawer.position, 0.6f);
            GameStore.Write("berlin.whatIf", s => s.berlin.whatIf = false);
            SetCold(false, false);
            foreach (var x in new[] { gloveL, gloveR, hat }) if (x) x.gameObject.SetActive(true);
            yield return Arms.Retract(true, 0.6f);
        }

        IEnumerator Leave()
        {
            yield return SetSlipDown();
            GameFlow.I.Travel(RoomId.Berlin, RoomId.FortSantiago);
        }

        public override void OnExit()
        {
            _slipInHand = false;
            base.OnExit();
        }

        // ------------------------------------------------------------------ light / sound
        void SetCold(bool cold, bool instant)
        {
            if (_lightRoutine != null) StopCoroutine(_lightRoutine);
            _lightRoutine = StartCoroutine(ColdRoutine(cold, instant ? 0 : 2.5f));
        }

        IEnumerator ColdRoutine(bool cold, float dur)
        {
            float i0 = sun ? sun.intensity : 0, f0 = fill ? fill.intensity : 0;
            Color c0 = sun ? sun.color : Color.white;
            float i1 = cold ? _sunI * 0.25f : _sunI, f1 = cold ? _fillI * 0.5f : _fillI;
            Color c1 = cold ? Color.Lerp(_sunColor, new Color(0.62f, 0.74f, 1f), 0.6f) : _sunColor;
            for (float k = 0; k < 1 && dur > 0; k += Time.deltaTime / dur)
            {
                float e = Ease.Smooth(k);
                if (sun) { sun.intensity = Mathf.Lerp(i0, i1, e); sun.color = Color.Lerp(c0, c1, e); }
                if (fill) fill.intensity = Mathf.Lerp(f0, f1, e);
                yield return null;
            }
            if (sun) { sun.intensity = i1; sun.color = c1; }
            if (fill) fill.intensity = f1;
            RoomGrade.SetWhatIf(RoomId.Berlin, cold);
        }

        AudioSource _press;
        void PressLoop(bool on)
        {
            if (on && !_press && Snd) _press = Snd.PlayLoop("SFX/AUD_BER_PRESS", transform.position + _fwd * 6f - Vector3.up * 2f, 0.35f, Bus.Ambience, 3f, 30f, transform);
        }
    }
}
