using System;
using UnityEngine;

namespace Salinlahi.Core
{
    public enum Language { English, Filipino }

    [Serializable]
    public class SettingsData
    {
        public float master = 0.9f, music = 0.7f, sfx = 0.85f, ambience = 0.8f, voice = 1f;
        public float sensitivity = 1f;
        public bool invertY;
        public bool subtitles = true;
        public float textScale = 1f;            // 0.85 .. 1.4
        public Language language = Language.English;
        public float holdSeconds = 0.8f;        // 0.5 / 0.8 / 1.2 (screenplay)
        public bool reducedMotion;
        public bool standing;                   // seated is the production default
        public int resolutionIndex = -1;        // -1 = native
        public FullScreenMode fullscreen = FullScreenMode.FullScreenWindow;
        public int quality = -1;                // -1 = keep project default
        public bool vsync = true;
        public float fov = 60f;
        public float brightness = 0f;           // exposure offset in EV, -1 .. 1
        public bool languageChosen;             // first-run language prompt shown
    }

    /// Persistent player preferences, applied immediately on change.
    public static class GameSettings
    {
        const string Key = "salinlahi.settings.v1";
        static SettingsData _data;
        public static event Action Changed;

        public static SettingsData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            _data = new SettingsData();
            if (PlayerPrefs.HasKey(Key))
            {
                try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key), _data); }
                catch { _data = new SettingsData(); }
            }
            _data.holdSeconds = SnapHold(_data.holdSeconds);
        }

        public static float SnapHold(float s)
        {
            if (s < 0.65f) return 0.5f;
            if (s < 1.0f) return 0.8f;
            return 1.2f;
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void Mutate(Action<SettingsData> m, bool applyDisplay = false)
        {
            m(Data);
            Save();
            if (applyDisplay) ApplyDisplay();
            Changed?.Invoke();
        }

        public static void ApplyDisplay()
        {
            var d = Data;
            QualitySettings.vSyncCount = d.vsync ? 1 : 0;
            Application.targetFrameRate = d.vsync ? -1 : 120;
            if (d.quality >= 0 && d.quality < QualitySettings.names.Length)
                QualitySettings.SetQualityLevel(d.quality, true);
#if !UNITY_EDITOR
            var res = Screen.resolutions;
            if (d.resolutionIndex >= 0 && d.resolutionIndex < res.Length)
            {
                var r = res[d.resolutionIndex];
                Screen.SetResolution(r.width, r.height, d.fullscreen, r.refreshRateRatio);
            }
            else Screen.fullScreenMode = d.fullscreen;
#endif
        }

        public static string LangCode => Data.language == Language.Filipino ? "fil" : "en";
    }
}
