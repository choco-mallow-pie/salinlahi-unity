using System;
using System.Collections.Generic;
using UnityEngine;

namespace Salinlahi.Core
{
    /// Bilingual strings (English / Filipino). Source files live in Resources/Localization:
    ///   strings.json  : { "entries": [ { "key": "T01", "en": "...", "fil": "..." }, ... ] }
    ///   captions.json : { "cues": [ { "id": "F01", "en": [ {start,text} ], "fil": [ ... ], "stopEn": 6.35, "stopFil": 7.12 } ] }
    /// Spanish verse stays Spanish in both (screenplay §8); captions carry the gloss on line two.
    public static class Loc
    {
        [Serializable] class Entry { public string key, en, fil; }
        [Serializable] class Table { public List<Entry> entries = new List<Entry>(); }

        [Serializable] public class Card { public float start; public string text; }
        [Serializable] public class Cue
        {
            public string id;
            public List<Card> en = new List<Card>();
            public List<Card> fil = new List<Card>();
            public float stopEn;   // >0: stop playback here (local adaptation, e.g. F01 title removed)
            public float stopFil;
            public string speaker = "Rizal";
        }
        [Serializable] class CueTable { public List<Cue> cues = new List<Cue>(); }

        static Dictionary<string, Entry> _strings;
        static Dictionary<string, Cue> _cues;
        public static event Action LanguageChanged;

        static void Ensure()
        {
            if (_strings != null) return;
            _strings = new Dictionary<string, Entry>();
            _cues = new Dictionary<string, Cue>();
            var s = Resources.Load<TextAsset>("Localization/strings");
            if (s != null)
                foreach (var e in JsonUtility.FromJson<Table>(s.text).entries) _strings[e.key] = e;
            var c = Resources.Load<TextAsset>("Localization/captions");
            if (c != null)
                foreach (var q in JsonUtility.FromJson<CueTable>(c.text).cues) _cues[q.id] = q;
        }

        public static string Get(string key)
        {
            Ensure();
            if (_strings.TryGetValue(key, out var e))
                return GameSettings.Data.language == Language.Filipino && !string.IsNullOrEmpty(e.fil) ? e.fil : e.en;
            return key;
        }

        public static bool Has(string key) { Ensure(); return _strings.ContainsKey(key); }

        public static Cue GetCue(string id) { Ensure(); _cues.TryGetValue(id, out var q); return q; }

        public static List<Card> Cards(Cue q) =>
            GameSettings.Data.language == Language.Filipino && q.fil.Count > 0 ? q.fil : q.en;

        public static void SetLanguage(Language l)
        {
            GameSettings.Mutate(d => { d.language = l; d.languageChosen = true; });
            LanguageChanged?.Invoke();
        }
    }
}
