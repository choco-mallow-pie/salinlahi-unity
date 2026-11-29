using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Salinlahi.Core;

namespace Salinlahi.Audio
{
    public enum Bus { Music, Sfx, Ambience, Voice }

    /// Central sound: buses (persisted settings), room beds with crossfades, positional one-shots,
    /// and the voice/caption player. Clips are loaded by id from Resources/Audio/<folder>/<id>.
    /// Voice is dry, centred and identical in every room (screenplay §3).
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector I { get; private set; }

        // ------------------------------------------------------------------ buses
        static readonly Dictionary<Bus, float> Duck = new Dictionary<Bus, float> { { Bus.Music, 1 }, { Bus.Sfx, 1 }, { Bus.Ambience, 1 }, { Bus.Voice, 1 } };
        public static float BusVolume(Bus b)
        {
            var s = GameSettings.Data;
            float v = b == Bus.Music ? s.music : b == Bus.Sfx ? s.sfx : b == Bus.Ambience ? s.ambience : s.voice;
            return s.master * v * Duck[b];
        }

        class Voice { public AudioSource src; public float baseVol; public Bus bus; public float fade = 1; }
        readonly List<Voice> _voices = new List<Voice>();
        readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();

        // beds: room -> sources
        readonly Dictionary<RoomId, List<Voice>> _beds = new Dictionary<RoomId, List<Voice>>();
        readonly Dictionary<RoomId, float> _bedGain = new Dictionary<RoomId, float>();
        readonly Dictionary<RoomId, float> _bedTarget = new Dictionary<RoomId, float>();
        readonly Dictionary<RoomId, float> _bedRate = new Dictionary<RoomId, float>();

        AudioSource _voiceSrc, _musicSrc;
        Coroutine _cueRoutine;
        public string CurrentCue { get; private set; }
        public bool CuePlaying => _voiceSrc && _voiceSrc.isPlaying;
        public event Action<string, string> Caption; // text (may contain \n), speaker
        public event Action CaptionClear;
        public float CueStartTime { get; private set; }

        void Awake()
        {
            I = this;
            _voiceSrc = gameObject.AddComponent<AudioSource>();
            _voiceSrc.playOnAwake = false; _voiceSrc.spatialBlend = 0; _voiceSrc.priority = 0;
            _musicSrc = gameObject.AddComponent<AudioSource>();
            _musicSrc.playOnAwake = false; _musicSrc.spatialBlend = 0; _musicSrc.loop = true; _musicSrc.priority = 1;
        }

        public AudioClip Clip(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (_cache.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + path);
            if (!c) Debug.LogWarning($"[Audio] missing clip Audio/{path}");
            _cache[path] = c;
            return c;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var r in _beds.Keys)
            {
                float g = _bedGain[r], t = _bedTarget[r];
                float rate = _bedRate.TryGetValue(r, out var rr) ? rr : 1f;
                g = Mathf.MoveTowards(g, t, dt * rate);
                _bedGain[r] = g;
                foreach (var v in _beds[r])
                {
                    if (!v.src) continue;
                    v.src.volume = v.baseVol * g * BusVolume(v.bus);
                    if (g <= 0.0001f && v.src.isPlaying) v.src.Pause();
                    else if (g > 0.0001f && !v.src.isPlaying) v.src.UnPause();
                }
            }
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                var v = _voices[i];
                if (!v.src) { _voices.RemoveAt(i); continue; }
                v.src.volume = v.baseVol * v.fade * BusVolume(v.bus);
            }
            if (_voiceSrc) _voiceSrc.volume = _voiceBase * BusVolume(Bus.Voice);
            if (_musicSrc) _musicSrc.volume = _musicBase * _musicFade * BusVolume(Bus.Music);
        }

        // ------------------------------------------------------------------ beds
        public void RegisterBed(RoomId room, AudioSource src, float baseVol, Bus bus = Bus.Ambience)
        {
            if (!_beds.ContainsKey(room)) { _beds[room] = new List<Voice>(); _bedGain[room] = 0; _bedTarget[room] = 0; }
            src.loop = true;
            src.playOnAwake = false;
            src.volume = 0;
            if (!src.isPlaying) { src.time = UnityEngine.Random.Range(0f, Mathf.Max(0.01f, src.clip ? src.clip.length - 0.1f : 0)); src.Play(); }
            _beds[room].Add(new Voice { src = src, baseVol = baseVol, bus = bus });
        }

        /// Fade a room's bed to a gain over 'seconds' (linear in gain; 0.7 ≈ -3 dB).
        public void FadeBed(RoomId room, float gain, float seconds)
        {
            if (!_beds.ContainsKey(room)) { _beds[room] = new List<Voice>(); _bedGain[room] = 0; }
            _bedTarget[room] = gain;
            float from = _bedGain[room];
            _bedRate[room] = Mathf.Abs(gain - from) / Mathf.Max(0.01f, seconds);
        }
        public void SetBedImmediate(RoomId room, float gain)
        {
            if (!_beds.ContainsKey(room)) { _beds[room] = new List<Voice>(); }
            _bedGain[room] = gain; _bedTarget[room] = gain;
        }
        public float BedGain(RoomId r) => _bedGain.TryGetValue(r, out var g) ? g : 0;

        // ------------------------------------------------------------------ one-shots
        public AudioSource Play(string clipPath, Vector3? at = null, float volume = 1f, Bus bus = Bus.Sfx, float pitch = 1f,
                                float minDist = 0.6f, float maxDist = 14f, Transform follow = null, float spatial = 1f)
        {
            var clip = Clip(clipPath);
            if (!clip) return null;
            var go = new GameObject("snd_" + clipPath);
            if (follow) { go.transform.SetParent(follow, false); }
            else go.transform.position = at ?? (Camera.main ? Camera.main.transform.position : Vector3.zero);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.spatialBlend = at.HasValue || follow ? spatial : 0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = minDist; src.maxDistance = maxDist;
            src.pitch = pitch;
            src.dopplerLevel = 0;
            src.volume = volume * BusVolume(bus);
            src.Play();
            _voices.Add(new Voice { src = src, baseVol = volume, bus = bus });
            Destroy(go, clip.length / Mathf.Max(0.1f, Mathf.Abs(pitch)) + 0.2f);
            return src;
        }

        /// A looping positional source that lives until stopped (press, rain on glass...).
        public AudioSource PlayLoop(string clipPath, Vector3 at, float volume, Bus bus, float minDist = 1f, float maxDist = 25f, Transform parent = null)
        {
            var clip = Clip(clipPath);
            if (!clip) return null;
            var go = new GameObject("loop_" + clipPath);
            if (parent) go.transform.SetParent(parent, true);
            go.transform.position = at;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.spatialBlend = 1f; src.minDistance = minDist; src.maxDistance = maxDist;
            src.rolloffMode = AudioRolloffMode.Logarithmic; src.dopplerLevel = 0;
            src.volume = volume * BusVolume(bus);
            src.Play();
            _voices.Add(new Voice { src = src, baseVol = volume, bus = bus });
            return src;
        }

        /// Play one of several variations (e.g. "SFX/paper_*" with ids paper_1..paper_n).
        public AudioSource PlayVar(string basePath, int count, Vector3? at = null, float volume = 1f, float pitchJitter = 0.04f)
        {
            int k = UnityEngine.Random.Range(1, count + 1);
            return Play($"{basePath}_{k}", at, volume, Bus.Sfx, 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter));
        }

        public void DuckBus(Bus b, float gain) => Duck[b] = gain;

        // ------------------------------------------------------------------ music
        float _musicBase = 0.8f, _musicFade = 0f;
        Coroutine _musicRoutine;
        public void PlayMusic(string clipPath, float fadeIn = 3f, float volume = 0.8f)
        {
            var c = Clip(clipPath);
            if (!c) return;
            _musicBase = volume;
            if (_musicSrc.clip != c) { _musicSrc.clip = c; _musicSrc.Play(); }
            if (_musicRoutine != null) StopCoroutine(_musicRoutine);
            _musicRoutine = StartCoroutine(FadeMusic(1f, fadeIn));
        }
        public void StopMusic(float fadeOut = 2.5f)
        {
            if (_musicRoutine != null) StopCoroutine(_musicRoutine);
            _musicRoutine = StartCoroutine(FadeMusic(0f, fadeOut));
        }
        IEnumerator FadeMusic(float to, float secs)
        {
            float from = _musicFade;
            for (float t = 0; t < secs; t += Time.unscaledDeltaTime)
            {
                _musicFade = Mathf.Lerp(from, to, t / secs);
                yield return null;
            }
            _musicFade = to;
            if (to <= 0) _musicSrc.Stop();
        }

        // ------------------------------------------------------------------ voice + captions
        float _voiceBase = 1f;

        /// Speak a cue. firstTime=true blocks the hold ring until the cue ends (screenplay §2).
        /// quieter=true replays 6 dB down (examining a thing again).
        public void Cue(string id, bool quieter = false, Action onDone = null)
        {
            if (_cueRoutine != null) { StopCoroutine(_cueRoutine); EndCue(); }
            _cueRoutine = StartCoroutine(CueRoutine(id, quieter, onDone));
        }

        public void StopCue() { if (_cueRoutine != null) { StopCoroutine(_cueRoutine); EndCue(); } }

        /// A line never follows the player into another room: travel fades it under the dolly.
        public void FadeOutCue(float seconds)
        {
            if (_cueRoutine == null) return;
            StartCoroutine(FadeCueRoutine(Mathf.Max(0.05f, seconds)));
        }

        IEnumerator FadeCueRoutine(float seconds)
        {
            float v0 = _voiceBase, k = 0f;
            var routine = _cueRoutine;
            while (k < 1f && _cueRoutine == routine)
            {
                k += Time.unscaledDeltaTime / seconds;
                _voiceBase = Mathf.Lerp(v0, 0f, k);
                yield return null;
            }
            if (_cueRoutine == routine) StopCue();
        }

        void EndCue()
        {
            if (_voiceSrc) _voiceSrc.Stop();
            InputGate.Unblock("cue");
            CaptionClear?.Invoke();
            if (CurrentCue != null) GameEvents.RaiseCueFinished(CurrentCue);
            CurrentCue = null;
            _cueRoutine = null;
        }

        IEnumerator CueRoutine(string id, bool quieter, Action onDone)
        {
            var q = Loc.GetCue(id);
            bool first = !GameStore.State.Heard(id);
            string lang = GameSettings.LangCode;
            var clip = Clip($"Voice/{lang}/{id}");
            if (!clip) clip = Clip($"Voice/en/{id}");
            CurrentCue = id;
            CueStartTime = Time.time;
            GameEvents.RaiseCueStarted(id);
            if (first) InputGate.Block("cue");
            _voiceBase = quieter ? 0.5f : 1f;
            float length = clip ? clip.length : 3f;
            if (q != null)
            {
                float stop = lang == "fil" ? q.stopFil : q.stopEn;
                if (stop > 0) length = Mathf.Min(length, stop);
            }
            if (clip)
            {
                _voiceSrc.clip = clip;
                _voiceSrc.time = 0;
                _voiceSrc.Play();
            }
            var cards = q != null ? Loc.Cards(q) : null;
            int shown = -1;
            float cardShownAt = 0;
            float t = 0;
            // captions advance with the audio clock, but each card stays at least 3 s (screenplay)
            while (t < length || (cards != null && shown >= 0 && Time.time - cardShownAt < 3f && shown < cards.Count - 1))
            {
                t = clip && _voiceSrc.isPlaying ? _voiceSrc.time : t + Time.deltaTime;
                if (t >= length && _voiceSrc.isPlaying) _voiceSrc.Stop();
                if (cards != null && cards.Count > 0)
                {
                    int want = 0;
                    while (want + 1 < cards.Count && t >= cards[want + 1].start) want++;
                    if (want > shown && (shown < 0 || Time.time - cardShownAt >= 3f || t >= length))
                    {
                        shown = Mathf.Min(shown + 1, want);
                        cardShownAt = Time.time;
                        if (GameSettings.Data.subtitles) Caption?.Invoke(cards[shown].text, q.speaker);
                    }
                }
                if (!clip && t >= length) break;
                if (!_voiceSrc.isPlaying && t >= length - 0.05f && (cards == null || shown >= cards.Count - 1)) break;
                yield return null;
            }
            // let the last card breathe to its 3 s minimum
            while (Time.time - cardShownAt < 3f && shown >= 0) yield return null;
            GameStore.Write("heard", s => s.MarkHeard(id));
            EndCue();
            onDone?.Invoke();
        }
    }
}
