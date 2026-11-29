using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Salinlahi.Core;
using Salinlahi.Interaction;
using Salinlahi.Audio;
using Salinlahi.Rooms;

namespace Salinlahi.UI
{
    /// All screen UI, built in code on one UIDocument: title, settings, pause, credits, language
    /// choice, and the minimal HUD (reticle + ring, gaze label, captions, location card, hint).
    [RequireComponent(typeof(UIDocument))]
    public class UIRoot : MonoBehaviour
    {
        public static UIRoot I { get; private set; }
        public StyleSheet styleSheet;
        [TextArea] public string creditsText;

        VisualElement _root, _hud, _title, _menuPanel, _settings, _pause, _credits, _lang, _fade, _confirm;
        Label _caption, _gazeLabel, _cardA, _cardB, _hint;
        VisualElement _captionBox, _card;
        Reticle _reticle;
        bool _settingsFromPause;
        Coroutine _cardRoutine, _hintRoutine;
        readonly List<Action> _localize = new List<Action>();

        void Awake() { I = this; }

        void OnEnable()
        {
            var doc = GetComponent<UIDocument>();
            _root = doc.rootVisualElement;
            if (_root == null) return;
            _root.Clear();
            if (styleSheet) _root.styleSheets.Add(styleSheet);
            _root.AddToClassList("sal-root");
            BuildHud();
            BuildTitle();
            BuildSettings();
            BuildPause();
            BuildCredits();
            BuildLanguage();
            BuildConfirm();
            _fade = new VisualElement { name = "fade", pickingMode = PickingMode.Ignore };
            _fade.AddToClassList("sal-fade");
            _root.Add(_fade);
            HideMenus();
            ApplyTextScale();
            GameSettings.Changed += ApplyTextScale;
            Loc.LanguageChanged += Relocalize;
            RoomDirector.CardRequested += ShowCard;
            RoomDirector.HintRequested += ShowHint;
            if (AudioDirector.I) { AudioDirector.I.Caption += ShowCaption; AudioDirector.I.CaptionClear += ClearCaption; }
        }

        void Start()
        {
            if (AudioDirector.I) { AudioDirector.I.Caption -= ShowCaption; AudioDirector.I.CaptionClear -= ClearCaption; AudioDirector.I.Caption += ShowCaption; AudioDirector.I.CaptionClear += ClearCaption; }
        }

        void OnDisable()
        {
            GameSettings.Changed -= ApplyTextScale;
            Loc.LanguageChanged -= Relocalize;
            RoomDirector.CardRequested -= ShowCard;
            RoomDirector.HintRequested -= ShowHint;
            if (AudioDirector.I) { AudioDirector.I.Caption -= ShowCaption; AudioDirector.I.CaptionClear -= ClearCaption; }
        }

        // ------------------------------------------------------------------ helpers
        static T Cls<T>(T e, params string[] cls) where T : VisualElement { foreach (var c in cls) e.AddToClassList(c); return e; }

        Label L(string key, params string[] cls)
        {
            var l = Cls(new Label(Loc.Get(key)), cls);
            _localize.Add(() => l.text = Loc.Get(key));
            return l;
        }

        Button MenuButton(string key, Action onClick)
        {
            var b = Cls(new Button(onClick), "sal-menu-button");
            b.text = Loc.Get(key);
            _localize.Add(() => b.text = Loc.Get(key));
            b.focusable = true;
            b.RegisterCallback<FocusInEvent>(_ => AudioDirector.I?.Play("UI/ui_focus", null, 0.25f, Bus.Sfx));
            b.clicked += () => AudioDirector.I?.Play("UI/ui_select", null, 0.4f, Bus.Sfx);
            return b;
        }

        void Relocalize() { foreach (var a in _localize) a(); }

        void ApplyTextScale()
        {
            float s = Mathf.Clamp(GameSettings.Data.textScale, 0.8f, 1.6f);
            if (_captionBox != null) _captionBox.style.scale = new Scale(new Vector3(s, s, 1));
            if (_card != null) _card.style.scale = new Scale(new Vector3(s, s, 1));
        }

        // ------------------------------------------------------------------ HUD
        void BuildHud()
        {
            _hud = Cls(new VisualElement { name = "hud", pickingMode = PickingMode.Ignore }, "sal-hud");
            _reticle = new Reticle();
            _hud.Add(_reticle);
            _gazeLabel = Cls(new Label(), "sal-gaze-label");
            _gazeLabel.pickingMode = PickingMode.Ignore;
            _hud.Add(_gazeLabel);
            _card = Cls(new VisualElement { pickingMode = PickingMode.Ignore }, "sal-card");
            var rule = Cls(new VisualElement(), "sal-card-rule");
            _cardA = Cls(new Label(), "sal-card-place");
            _cardB = Cls(new Label(), "sal-card-date");
            _card.Add(rule); _card.Add(_cardA); _card.Add(_cardB);
            _hud.Add(_card);
            _captionBox = Cls(new VisualElement { pickingMode = PickingMode.Ignore }, "sal-caption-box");
            _caption = Cls(new Label(), "sal-caption");
            _captionBox.Add(_caption);
            _hud.Add(_captionBox);
            _hint = Cls(new Label(), "sal-hint");
            _hint.pickingMode = PickingMode.Ignore;
            _hud.Add(_hint);
            _root.Add(_hud);
            _card.style.opacity = 0; _captionBox.style.opacity = 0; _hint.style.opacity = 0;
        }

        void Update()
        {
            var g = GazeInteractor.I;
            bool playing = GameFlow.I && GameFlow.I.State == FlowState.Playing || GameFlow.I && GameFlow.I.State == FlowState.Transition;
            _hud.style.display = playing ? DisplayStyle.Flex : DisplayStyle.None;
            if (g != null && playing)
            {
                bool live = g.Target && g.Target.IsLive();
                _reticle.Set(g.Target != null, live, g.Progress, InputGate.Has("transition"));
                string label = g.LabelVisible ? g.Target.CurrentLabel : "";
                if (_gazeLabel.text != label) _gazeLabel.text = label;
                _gazeLabel.EnableInClassList("visible", !string.IsNullOrEmpty(label) && !InputGate.Has("transition"));
            }
        }

        public void ShowCaption(string text, string speaker)
        {
            _caption.text = text;
            _captionBox.EnableInClassList("italic", false);
            _captionBox.style.opacity = 1;
        }

        public void ShowItalicCaption(string text, float seconds)
        {
            _caption.text = text;
            _captionBox.EnableInClassList("italic", true);
            _captionBox.style.opacity = 1;
            if (_hintRoutine != null) StopCoroutine(_hintRoutine);
            _hintRoutine = StartCoroutine(After(seconds, ClearCaption));
        }

        public void ClearCaption() { _captionBox.style.opacity = 0; }

        IEnumerator After(float s, Action a) { yield return new WaitForSeconds(s); a(); }

        /// Location card (T01..T03) or label (T00 / T23). seconds < 0 keeps it until replaced.
        public void ShowCard(string key, float seconds)
        {
            if (_cardRoutine != null) StopCoroutine(_cardRoutine);
            if (string.IsNullOrEmpty(key)) { _card.style.opacity = 0; return; }
            var parts = Loc.Get(key).Split(new[] { " / " }, StringSplitOptions.None);
            _cardA.text = parts[0];
            _cardB.text = parts.Length > 1 ? parts[1] : "";
            _card.EnableInClassList("prompt", key == "T00" || key == "T23");
            _card.style.opacity = 1;
            if (seconds > 0) _cardRoutine = StartCoroutine(After(seconds, () => _card.style.opacity = 0));
        }

        public void ShowHint(string key)
        {
            _hint.text = Loc.Get(key).Replace(" / ", "\n");
            _hint.style.opacity = 1;
            if (_hintRoutine != null) StopCoroutine(_hintRoutine);
            _hintRoutine = StartCoroutine(After(7f, () => _hint.style.opacity = 0));
        }

        public void ClearTransient()
        {
            _hint.style.opacity = 0;
            _card.style.opacity = 0;
        }

        public IEnumerator FadeBlack(float to, float dur)
        {
            float from = _fade.resolvedStyle.opacity;
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / dur)
            {
                _fade.style.opacity = Mathf.Lerp(from, to, Ease.Smooth(k));
                yield return null;
            }
            _fade.style.opacity = to;
        }

        // ------------------------------------------------------------------ title
        Button _continueBtn, _beginBtn;
        void BuildTitle()
        {
            _title = Cls(new VisualElement { name = "title" }, "sal-title-screen");
            var shade = Cls(new VisualElement { pickingMode = PickingMode.Ignore }, "sal-title-shade");
            _title.Add(shade);
            var col = Cls(new VisualElement(), "sal-title-col");
            var seal = Cls(new VisualElement(), "sal-seal");
            col.Add(seal);
            col.Add(Cls(new Label("SALINLAHI"), "sal-wordmark"));
            col.Add(Cls(new Label("Ang Unang Pilipino"), "sal-subtitle"));
            col.Add(Cls(new VisualElement(), "sal-title-rule"));
            _menuPanel = Cls(new VisualElement(), "sal-menu");
            _continueBtn = MenuButton("ui.continue", () => GameFlow.I.Begin(true));
            _beginBtn = MenuButton("ui.begin", () => GameFlow.I.Begin(false));
            _menuPanel.Add(_continueBtn);
            _menuPanel.Add(_beginBtn);
            _menuPanel.Add(MenuButton("ui.settings", () => OpenSettings(false)));
            _menuPanel.Add(MenuButton("ui.credits", OpenCredits));
            _menuPanel.Add(MenuButton("ui.exit", () => GameFlow.I.Exit()));
            col.Add(_menuPanel);
            _title.Add(col);
            var foot = Cls(new VisualElement(), "sal-title-foot");
            foot.Add(L("ui.footer", "sal-foot-text"));
            foot.Add(L("ui.controls", "sal-foot-text"));
            _title.Add(foot);
            _root.Add(_title);
        }

        public void ShowTitle(bool canContinue)
        {
            HideMenus();
            _title.style.display = DisplayStyle.Flex;
            _title.RemoveFromClassList("hidden");
            _continueBtn.style.display = canContinue ? DisplayStyle.Flex : DisplayStyle.None;
            _beginBtn.text = Loc.Get(canContinue ? "ui.newgame" : "ui.begin");
            (canContinue ? _continueBtn : _beginBtn).Focus();
            _fade.style.opacity = 0;
        }

        public void HideMenus()
        {
            foreach (var p in new[] { _title, _settings, _pause, _credits, _lang, _confirm })
                if (p != null) p.style.display = DisplayStyle.None;
        }

        public bool CanBackOutOfPause()
        {
            if (_settings.style.display == DisplayStyle.Flex) { CloseSettings(); return false; }
            if (_confirm.style.display == DisplayStyle.Flex) { _confirm.style.display = DisplayStyle.None; _pause.style.display = DisplayStyle.Flex; return false; }
            return true;
        }

        // ------------------------------------------------------------------ language choice
        Action _langDone;
        void BuildLanguage()
        {
            _lang = Cls(new VisualElement(), "sal-modal");
            var box = Cls(new VisualElement(), "sal-modal-box");
            box.Add(Cls(new Label("Choose a language  ·  Pumili ng wika"), "sal-modal-title"));
            var row = Cls(new VisualElement(), "sal-row-center");
            var en = Cls(new Button(() => PickLang(Language.English)) { text = "English" }, "sal-lang-button");
            var fil = Cls(new Button(() => PickLang(Language.Filipino)) { text = "Filipino" }, "sal-lang-button");
            row.Add(en); row.Add(fil);
            box.Add(row);
            box.Add(Cls(new Label("Spanish verse is spoken in Spanish in both.  ·  Sa Espanyol binibigkas ang tula sa dalawa."), "sal-modal-note"));
            _lang.Add(box);
            _root.Add(_lang);
        }

        void PickLang(Language l)
        {
            Loc.SetLanguage(l);
            _lang.style.display = DisplayStyle.None;
            _langDone?.Invoke();
        }

        public void ShowLanguageChoice(Action done)
        {
            _langDone = done;
            _title.style.display = DisplayStyle.None;
            _lang.style.display = DisplayStyle.Flex;
            _lang.Q<Button>()?.Focus();
        }

        // ------------------------------------------------------------------ pause
        void BuildPause()
        {
            _pause = Cls(new VisualElement(), "sal-modal");
            var box = Cls(new VisualElement(), "sal-pause-box");
            box.Add(L("ui.paused", "sal-pause-title"));
            box.Add(MenuButton("ui.resume", () => GameFlow.I.Resume()));
            box.Add(MenuButton("ui.settings", () => OpenSettings(true)));
            box.Add(MenuButton("ui.restart", () => { _pause.style.display = DisplayStyle.None; _confirm.style.display = DisplayStyle.Flex; _confirm.Q<Button>()?.Focus(); }));
            box.Add(MenuButton("ui.totitle", () => GameFlow.I.QuitToTitle()));
            box.Add(MenuButton("ui.exit", () => GameFlow.I.Exit()));
            _pause.Add(box);
            _root.Add(_pause);
        }

        void BuildConfirm()
        {
            _confirm = Cls(new VisualElement(), "sal-modal");
            var box = Cls(new VisualElement(), "sal-pause-box");
            box.Add(L("ui.restart.q", "sal-pause-title"));
            box.Add(L("ui.restart.note", "sal-modal-note"));
            box.Add(MenuButton("ui.restart.yes", () => GameFlow.I.RestartFromMenu()));
            box.Add(MenuButton("ui.cancel", () => { _confirm.style.display = DisplayStyle.None; _pause.style.display = DisplayStyle.Flex; }));
            _confirm.Add(box);
            _root.Add(_confirm);
        }

        public void ShowPause()
        {
            HideMenus();
            _pause.style.display = DisplayStyle.Flex;
            _pause.Q<Button>()?.Focus();
        }

        // ------------------------------------------------------------------ credits
        void BuildCredits()
        {
            _credits = Cls(new VisualElement(), "sal-modal");
            var box = Cls(new VisualElement(), "sal-credits-box");
            box.Add(L("ui.credits", "sal-pause-title"));
            var sv = new ScrollView(ScrollViewMode.Vertical);
            sv.AddToClassList("sal-credits-scroll");
            var t = Resources.Load<TextAsset>("Credits");
            var lbl = Cls(new Label(t ? t.text : creditsText), "sal-credits-text");
            sv.Add(lbl);
            box.Add(sv);
            box.Add(MenuButton("ui.back", () => { _credits.style.display = DisplayStyle.None; ShowTitle(GameStore.HasSave && GameStore.State.cell.phase != CellPhase.Arrival); }));
            _credits.Add(box);
            _root.Add(_credits);
        }

        void OpenCredits()
        {
            HideMenus();
            _credits.style.display = DisplayStyle.Flex;
            _credits.Q<Button>()?.Focus();
            AudioDirector.I?.PlayMusic("Music/title", 2f, 0.75f);
        }

        // ------------------------------------------------------------------ settings
        void BuildSettings()
        {
            _settings = Cls(new VisualElement(), "sal-modal");
            var box = Cls(new VisualElement(), "sal-settings-box");
            box.Add(L("ui.settings", "sal-pause-title"));
            var tabs = Cls(new VisualElement(), "sal-tabs");
            var pages = Cls(new VisualElement(), "sal-tab-pages");
            var names = new[] { "ui.tab.sound", "ui.tab.display", "ui.tab.controls", "ui.tab.access" };
            var pageEls = new List<VisualElement>();
            var tabBtns = new List<Button>();
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                var page = Cls(new ScrollView(), "sal-tab-page");
                pageEls.Add(page);
                pages.Add(page);
                var b = Cls(new Button(() => SelectTab(idx, pageEls, tabBtns)), "sal-tab");
                b.text = Loc.Get(names[i]);
                string key = names[i];
                _localize.Add(() => b.text = Loc.Get(key));
                tabBtns.Add(b);
                tabs.Add(b);
            }
            var d = GameSettings.Data;
            // sound
            var p0 = pageEls[0];
            p0.Add(SliderRow("ui.vol.master", () => d.master, v => GameSettings.Mutate(s => s.master = v)));
            p0.Add(SliderRow("ui.vol.music", () => d.music, v => GameSettings.Mutate(s => s.music = v)));
            p0.Add(SliderRow("ui.vol.sfx", () => d.sfx, v => GameSettings.Mutate(s => s.sfx = v)));
            p0.Add(SliderRow("ui.vol.ambience", () => d.ambience, v => GameSettings.Mutate(s => s.ambience = v)));
            p0.Add(SliderRow("ui.vol.voice", () => d.voice, v => GameSettings.Mutate(s => s.voice = v)));
            // display
            var p1 = pageEls[1];
            var res = Screen.resolutions;
            var resNames = new List<string> { Loc.Get("ui.native") };
            foreach (var r in res) resNames.Add($"{r.width} × {r.height} @ {Mathf.RoundToInt((float)r.refreshRateRatio.value)}");
            p1.Add(ChoiceRow("ui.resolution", resNames, () => d.resolutionIndex + 1, i => GameSettings.Mutate(s => s.resolutionIndex = i - 1, true)));
            var modes = new List<string> { Loc.Get("ui.fs.borderless"), Loc.Get("ui.fs.exclusive"), Loc.Get("ui.fs.windowed") };
            p1.Add(ChoiceRow("ui.fullscreen", modes, () => d.fullscreen == FullScreenMode.ExclusiveFullScreen ? 1 : d.fullscreen == FullScreenMode.Windowed ? 2 : 0,
                i => GameSettings.Mutate(s => s.fullscreen = i == 1 ? FullScreenMode.ExclusiveFullScreen : i == 2 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow, true)));
            var q = new List<string>(QualitySettings.names);
            p1.Add(ChoiceRow("ui.quality", q, () => d.quality < 0 ? QualitySettings.GetQualityLevel() : d.quality, i => GameSettings.Mutate(s => s.quality = i, true)));
            p1.Add(ToggleRow("ui.vsync", () => d.vsync, v => GameSettings.Mutate(s => s.vsync = v, true)));
            p1.Add(SliderRow("ui.fov", () => Mathf.InverseLerp(50, 75, d.fov), v => GameSettings.Mutate(s => s.fov = Mathf.Round(Mathf.Lerp(50, 75, v))), v => $"{Mathf.Round(Mathf.Lerp(50, 75, v))}°"));
            p1.Add(SliderRow("ui.brightness", () => Mathf.InverseLerp(-1, 1, d.brightness), v => GameSettings.Mutate(s => s.brightness = Mathf.Lerp(-1, 1, v)), v => $"{Mathf.Lerp(-1, 1, v):+0.0;-0.0;0.0}"));
            // controls
            var p2 = pageEls[2];
            p2.Add(SliderRow("ui.sensitivity", () => Mathf.InverseLerp(0.3f, 2.5f, d.sensitivity), v => GameSettings.Mutate(s => s.sensitivity = Mathf.Lerp(0.3f, 2.5f, v)), v => $"{Mathf.Lerp(0.3f, 2.5f, v):0.00}×"));
            p2.Add(ToggleRow("ui.invert", () => d.invertY, v => GameSettings.Mutate(s => s.invertY = v)));
            p2.Add(ChoiceRow("ui.hold", new List<string> { "0.5 s", "0.8 s", "1.2 s" }, () => d.holdSeconds < 0.65f ? 0 : d.holdSeconds < 1f ? 1 : 2,
                i => GameSettings.Mutate(s => s.holdSeconds = i == 0 ? 0.5f : i == 1 ? 0.8f : 1.2f)));
            p2.Add(ChoiceRow("ui.stance", new List<string> { Loc.Get("ui.seated"), Loc.Get("ui.standing") }, () => d.standing ? 1 : 0, i => GameSettings.Mutate(s => s.standing = i == 1)));
            p2.Add(Cls(L("ui.controls.help"), "sal-help"));
            // accessibility / language
            var p3 = pageEls[3];
            p3.Add(ChoiceRow("ui.language", new List<string> { "English", "Filipino" }, () => d.language == Language.Filipino ? 1 : 0, i => Loc.SetLanguage(i == 1 ? Language.Filipino : Language.English)));
            p3.Add(ToggleRow("ui.subtitles", () => d.subtitles, v => GameSettings.Mutate(s => s.subtitles = v)));
            p3.Add(SliderRow("ui.textsize", () => Mathf.InverseLerp(0.85f, 1.45f, d.textScale), v => GameSettings.Mutate(s => s.textScale = Mathf.Lerp(0.85f, 1.45f, v)), v => $"{Mathf.Round(Mathf.Lerp(85, 145, v))}%"));
            p3.Add(ToggleRow("ui.reducedmotion", () => d.reducedMotion, v => GameSettings.Mutate(s => s.reducedMotion = v)));
            box.Add(tabs);
            box.Add(pages);
            box.Add(MenuButton("ui.back", CloseSettings));
            _settings.Add(box);
            _root.Add(_settings);
            SelectTab(0, pageEls, tabBtns);
        }

        void SelectTab(int i, List<VisualElement> pages, List<Button> tabs)
        {
            for (int k = 0; k < pages.Count; k++)
            {
                pages[k].style.display = k == i ? DisplayStyle.Flex : DisplayStyle.None;
                tabs[k].EnableInClassList("active", k == i);
            }
        }

        VisualElement Row(string key, VisualElement control, Label value = null)
        {
            var row = Cls(new VisualElement(), "sal-row");
            row.Add(L(key, "sal-row-label"));
            row.Add(control);
            if (value != null) row.Add(value);
            return row;
        }

        VisualElement SliderRow(string key, Func<float> get, Action<float> set, Func<float, string> fmt = null)
        {
            var s = Cls(new Slider(0, 1) { value = get() }, "sal-slider");
            var v = Cls(new Label(), "sal-row-value");
            fmt ??= x => $"{Mathf.RoundToInt(x * 100)}";
            v.text = fmt(s.value);
            s.RegisterValueChangedCallback(e => { set(e.newValue); v.text = fmt(e.newValue); });
            s.focusable = true;
            return Row(key, s, v);
        }

        VisualElement ToggleRow(string key, Func<bool> get, Action<bool> set)
        {
            var t = Cls(new Toggle { value = get() }, "sal-toggle");
            t.RegisterValueChangedCallback(e => set(e.newValue));
            return Row(key, t);
        }

        VisualElement ChoiceRow(string key, List<string> options, Func<int> get, Action<int> set)
        {
            var wrap = Cls(new VisualElement(), "sal-choice");
            int idx = Mathf.Clamp(get(), 0, Mathf.Max(0, options.Count - 1));
            var val = Cls(new Label(options.Count > 0 ? options[idx] : ""), "sal-choice-value");
            var prev = Cls(new Button(() => { idx = (idx - 1 + options.Count) % options.Count; val.text = options[idx]; set(idx); }) { text = "‹" }, "sal-choice-arrow");
            var next = Cls(new Button(() => { idx = (idx + 1) % options.Count; val.text = options[idx]; set(idx); }) { text = "›" }, "sal-choice-arrow");
            wrap.Add(prev); wrap.Add(val); wrap.Add(next);
            return Row(key, wrap);
        }

        void OpenSettings(bool fromPause)
        {
            _settingsFromPause = fromPause;
            HideMenus();
            _settings.style.display = DisplayStyle.Flex;
            _settings.Q<Button>(className: "sal-tab")?.Focus();
        }

        void CloseSettings()
        {
            _settings.style.display = DisplayStyle.None;
            if (_settingsFromPause) ShowPause();
            else ShowTitle(GameStore.HasSave && GameStore.State.cell.phase != CellPhase.Arrival);
        }
    }

    /// Centre reticle: a small dot; a ring closes around it while a hold is in progress.
    public class Reticle : VisualElement
    {
        bool _target, _live, _transition;
        float _progress, _shown;
        public Reticle()
        {
            AddToClassList("sal-reticle");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(bool target, bool live, float progress, bool transition)
        {
            if (target == _target && live == _live && Mathf.Approximately(progress, _progress) && transition == _transition) return;
            _target = target; _live = live; _progress = progress; _transition = transition;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext mgc)
        {
            if (_transition) return;
            var p = mgc.painter2D;
            var c = contentRect.center;
            float dot = _target ? (_live ? 3.2f : 2.4f) : 2.0f;
            p.fillColor = new Color(1f, 0.96f, 0.88f, _target ? 0.95f : 0.55f);
            p.BeginPath(); p.Arc(c, dot, 0, 360); p.Fill();
            if (_live)
            {
                // faint full circle (where the ring will close)
                p.strokeColor = new Color(1f, 0.95f, 0.85f, 0.18f);
                p.lineWidth = 1.5f;
                p.BeginPath(); p.Arc(c, 13f, 0, 360); p.Stroke();
            }
            if (_progress > 0.001f)
            {
                p.strokeColor = new Color(0.98f, 0.82f, 0.52f, 0.95f);
                p.lineWidth = 2.4f;
                p.lineCap = LineCap.Round;
                p.BeginPath(); p.Arc(c, 13f, -90f, -90f + 360f * Mathf.Clamp01(_progress)); p.Stroke();
            }
        }
    }

    /// Static entry for italic what-if captions (T07 / T08).
    public static class CaptionCard
    {
        public static void ShowItalic(string key) => UIRoot.I?.ShowItalicCaption(Loc.Get(key).Replace(" / ", "\n"), 8f);
    }
}
