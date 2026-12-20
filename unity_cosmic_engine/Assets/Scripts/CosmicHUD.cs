using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CosmicZoom
{
    /// <summary>An original survey console: navigation, observation and light-travel instruments.</summary>
    public class CosmicHUD : MonoBehaviour
    {
        public static CosmicHUD Instance { get; private set; }
        public enum HUDViewMode { Full, Minimal, Hidden }
        public HUDViewMode currentHUDMode = HUDViewMode.Full;
        public bool isLeftPanelCollapsed;
        public bool isRightPanelCollapsed;
        public UnitSystem activeUnitSystem = UnitSystem.Kilometers;
        public float userScale = 1.15f;
        public bool isHighContrast;
        [SerializeField] private CosmicZoomEngine engine;
        [SerializeField] private CosmicAudioController audioController;
        [SerializeField] private CelestialMessierCatalog messierCatalog;

        private readonly CosmicConsoleDrawing art = new CosmicConsoleDrawing();
        public CosmicGallery Gallery { get; } = new CosmicGallery();
        public bool BlocksSceneInput => Gallery.IsOpen || showSettings || showLocationPicker || showExitConfirm || showControlsOverlay;
        private int overlayEscapeFrame = -1;
        public bool HandledOverlayEscape => overlayEscapeFrame == Time.frameCount;
        private string latitudeText = "", longitudeText = "";
        private readonly List<Rect> skyLabelBounds = new List<Rect>();
        private Vector2 navigationScroll, instrumentScroll;
        private int activeRightTab;
        private bool showLocationPicker;
        private bool showSettings;
        private bool showExitConfirm;
        private bool showControlsOverlay;
        private bool aboveHorizonOnly = true;
        private Rect header, navigation, instrument, footer, settings;
        private float width, height;
        private bool SkyActive => messierCatalog != null && messierCatalog.isStarryNightActive;
        private int Stage => engine != null ? engine.activeStageIndex : 1;
        private LightPulseEmitter Pulse => engine != null ? engine.lightPulseEmitter : null;
        private static readonly string[] StageNames = { "Solar system", "Milky Way", "Local group", "Cosmic web" };
        private static readonly string[] StageSpans = { "60.14 AU / orbital diameter", "100,000 light-years", "10 million light-years", "93 billion light-years" };
        private static readonly string[] StageNotes = {
            "Across Neptune's orbit. Planet sizes and orbit spacing are illustrative.",
            "Our Sun is in the Orion Spur, between Sagittarius and Perseus. Select its gold beacon to go home.",
            "Three major spirals: Milky Way, Andromeda and Triangulum. Dwarf galaxies are not modeled; spacing is schematic.",
            "The observable universe. An illustrative web within the particle horizon."
        };

        private void Awake() { Instance = this; }
        private void Start()
        {
            if (engine == null) engine = FindAnyObjectByType<CosmicZoomEngine>();
            if (audioController == null) audioController = FindAnyObjectByType<CosmicAudioController>();
            if (messierCatalog == null) messierCatalog = FindAnyObjectByType<CelestialMessierCatalog>();
            activeUnitSystem = (UnitSystem)Mathf.Clamp(PlayerPrefs.GetInt("Cosmic_Unit_System", 0), 0, 2);
            userScale = Mathf.Clamp(PlayerPrefs.GetFloat("Cosmic_A11y_Scale", 1.15f), 0.9f, 1.8f);
            isHighContrast = PlayerPrefs.GetInt("Cosmic_A11y_Contrast", 0) == 1;
        }
        private void OnDestroy() { Gallery.Dispose(); art.Dispose(); if (Instance == this) Instance = null; }
        // The engine owns keyboard dispatch so each shortcut runs exactly once.
        public void CycleHUDMode() { currentHUDMode = (HUDViewMode)(((int)currentHUDMode + 1) % 3); showSettings = false; }
        public void CycleUnitSystem()
        {
            activeUnitSystem = (UnitSystem)(((int)activeUnitSystem + 1) % 3);
            PlayerPrefs.SetInt("Cosmic_Unit_System", (int)activeUnitSystem);
        }
        public void ToggleStarryNight()
        {
            if (messierCatalog == null) return;
            if (SkyActive) messierCatalog.ExitStarryNight();
            else
            {
                engine?.StopTour();
                activeRightTab = 2;
                isRightPanelCollapsed = false;
                instrumentScroll = Vector2.zero;
                messierCatalog.EnsureDatabaseBuilt();
                if (messierCatalog.currentTarget == null && messierCatalog.Catalog.Count > 0) messierCatalog.currentTarget = messierCatalog.Catalog[0];
                messierCatalog.EnterObservatory();
                navigationScroll = Vector2.zero;
            }
        }
        public void SelectInstrument(int index) { activeRightTab = Mathf.Clamp(index, 0, 2); instrumentScroll = Vector2.zero; if (activeRightTab != 2) showLocationPicker = false; }
        public void OpenGallery(CelestialObjectData target = null) { showSettings = showLocationPicker = showExitConfirm = false; engine?.StopTour(); Gallery.Open(target); }
        public void OpenObservatoryGallery(string mission = "All") { showSettings = showLocationPicker = showExitConfirm = false; engine?.StopTour(); Gallery.OpenObservatoryLibrary(mission); }
        public bool IsExitConfirmOpen => showExitConfirm;
        public bool IsControlsOverlayOpen => showControlsOverlay;
        public void OpenExitConfirm() { showSettings = showLocationPicker = showControlsOverlay = false; showExitConfirm = true; }
        public void ToggleControlsOverlay() { showSettings = showLocationPicker = showExitConfirm = false; showControlsOverlay = !showControlsOverlay; }
        public Rect ActiveMissionBriefingRect { get; private set; }
        public bool CloseOverlay()
        {
            if (showExitConfirm) { showExitConfirm = false; return true; }
            if (showControlsOverlay) { showControlsOverlay = false; return true; }
            if (Gallery.IsOpen) { Gallery.Close(); return true; }
            if (showLocationPicker) { showLocationPicker = false; return true; }
            if (!showSettings) return false;
            showSettings = false;
            return true;
        }

        public float InterfaceScale => Mathf.Max(0.4f, Mathf.Min(userScale * Mathf.Clamp(Screen.dpi > 0 ? Screen.dpi / 96f : 1, 1, 1.5f), Screen.width / 1120f, Screen.height / 700f));
        private void Layout()
        {
            width = Screen.width / InterfaceScale;
            height = Screen.height / InterfaceScale;
            header = new Rect(22, 18, width - 44, 78);
            navigation = new Rect(22, 116, 242, height - 242);
            instrument = new Rect(width - 384, 116, 362, height - 242);
            footer = new Rect(22, height - 103, width - 44, 83);
            settings = new Rect(width - 374, 99, 352, 574);
            ActiveMissionBriefingRect = ComputeMissionBriefingRect();
        }
        private Rect ComputeMissionBriefingRect()
        {
            if (currentHUDMode == HUDViewMode.Hidden || SkyActive || engine == null || Stage != 1) return Rect.zero;
            if (!TryGetMissionBriefing(engine.currentTargetName, out _, out _, out _, out _)) return Rect.zero;
            float left = currentHUDMode == HUDViewMode.Full && !isLeftPanelCollapsed ? navigation.xMax + 30 : 42;
            float right = currentHUDMode == HUDViewMode.Full && !isRightPanelCollapsed ? instrument.x - 30 : width - 42;
            if (right - left < 280f) return Rect.zero;
            float cardW = Mathf.Min(450f, right - left);
            float cardH = 128f;
            float y = footer.y - 63f;
            float baseOffset = currentHUDMode == HUDViewMode.Minimal ? 44f : 12f;
            return new Rect(left, y - cardH - baseOffset, cardW, cardH);
        }
        private bool OverUI(Vector2 p)
        {
            if (Gallery.IsOpen || showExitConfirm || showControlsOverlay) return true;
            if (currentHUDMode == HUDViewMode.Hidden) return new Rect(width - 216, 18, 194, 34).Contains(p);
            if (header.Contains(p) || footer.Contains(p) || (showSettings && settings.Contains(p))) return true;
            if (ActiveMissionBriefingRect.width > 0 && ActiveMissionBriefingRect.Contains(p)) return true;
            if (currentHUDMode == HUDViewMode.Minimal && !SkyActive && new Rect(42, footer.y - 104, width - 84, 38).Contains(p)) return true;
            if (currentHUDMode != HUDViewMode.Full) return false;
            Rect left = isLeftPanelCollapsed ? new Rect(navigation.x, navigation.y, 134, 34) : navigation;
            Rect right = isRightPanelCollapsed ? new Rect(instrument.xMax - 134, instrument.y, 134, 34) : instrument;
            return left.Contains(p) || right.Contains(p);
        }
        public bool IsPointerOverInterface()
        {
            Layout();
            return OverUI(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / InterfaceScale);
        }

        private void OnGUI()
        {
            // Unity text fields can consume keys before legacy Input sees them.
            // Handle overlay Escape before drawing the focused field.
            if (BlocksSceneInput && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                CloseOverlay();
                overlayEscapeFrame = Time.frameCount;
                GUI.FocusControl(null);
                Event.current.Use();
                return;
            }
            art.Initialize();
            art.HighContrast = isHighContrast;
            Layout();
            Matrix4x4 old = GUI.matrix;
            bool oldEnabled = GUI.enabled;
            GUI.matrix = Matrix4x4.Scale(new Vector3(InterfaceScale, InterfaceScale, 1));
            try
            {
                if (Gallery.IsOpen)
                {
                    Gallery.Draw(art, new Rect(22, 18, width - 44, height - 38), messierCatalog);
                    return;
                }
                if (currentHUDMode == HUDViewMode.Hidden)
                {
                    if (art.Button(new Rect(width - 216, 18, 194, 34), "Restore instruments  [H]")) CycleHUDMode();
                    return;
                }
                DrawWorldLabels();
                DrawHeader();
                // Preferences / exit confirmation sit above the console; controls underneath must not click through.
                GUI.enabled = oldEnabled && !showSettings && !showExitConfirm && !showControlsOverlay;
                if (currentHUDMode == HUDViewMode.Full)
                {
                    if (isLeftPanelCollapsed)
                    {
                        if (art.Button(new Rect(navigation.x, navigation.y, 134, 34), "Navigation  +")) isLeftPanelCollapsed = false;
                    }
                    else DrawNavigation();
                    if (isRightPanelCollapsed)
                    {
                        if (art.Button(new Rect(instrument.xMax - 134, instrument.y, 134, 34), "Instruments  +")) isRightPanelCollapsed = false;
                    }
                    else DrawInstrument();
                }
                DrawViewportReadout();
                DrawFooter();
                GUI.enabled = oldEnabled;
                if (showSettings) DrawSettings();
                if (showControlsOverlay) DrawControlsOverlay();
                if (showExitConfirm) DrawExitConfirm();
            }
            finally { GUI.matrix = old; GUI.enabled = oldEnabled; }
        }

        private void DrawHeader()
        {
            art.Round(header, new Color(0.025f, 0.038f, 0.048f, 0.95f));
            Vector2 c = new Vector2(58, 56);
            art.Arc(c, 23, 30, 315, art.Amber, 2);
            art.Arc(c, 16, 200, 480, art.Teal);
            art.Line(c + new Vector2(-7, 9), c + new Vector2(0, -11), art.Ink, 2);
            art.Line(c + new Vector2(0, -11), c + new Vector2(7, 9), art.Ink, 2);
            art.Text(new Rect(98, 31, 290, 26), "A S T R O N A U T I C A", 19, art.Ink, bold: true);
            art.Text(new Rect(100, 62, 310, 16), $"DEEP SPACE SURVEY  /  COSMIC EXPLORER  ·  v{Application.version}", 10, art.Muted);
            if (width > 1380)
            {
                art.Text(new Rect(420, 32, width - 1120, 20), SkyActive ? "OBSERVATORY / CELESTIAL VAULT" : $"SECTOR 0{Stage} / {StageNames[Stage - 1].ToUpperInvariant()}", 12, art.Teal);
                art.Text(new Rect(420, 55, width - 1120, 19), "Explore the scale of the universe", 12, art.Muted);
            }
            float x = width - 694;
            bool muted = audioController != null && audioController.IsAudioMuted;
            if (art.Button(new Rect(x, 36, 78, 36), muted ? "Muted [M]" : "Audio [M]", muted)) audioController?.ToggleAudioMute();
            x += 86;
            if (art.Button(new Rect(x, 36, 134, 36), SkyActive ? "Return to flight [S]" : "Observatory [S]", SkyActive)) ToggleStarryNight();
            if (art.Button(new Rect(x + 142, 36, 126, 36), currentHUDMode == HUDViewMode.Full ? "HUD: full [H]" : "HUD: quiet [H]")) CycleHUDMode();
            if (art.Button(new Rect(x + 276, 36, 108, 36), "Settings", showSettings)) { showSettings = !showSettings; showExitConfirm = false; }
            if (art.Button(new Rect(x + 392, 36, 86, 36), "Gallery [G]")) OpenGallery();
            art.Line(new Vector2(x + 487, 40), new Vector2(x + 487, 68), art.Edge);
            if (art.Button(new Rect(x + 496, 36, 68, 36), "Exit", showExitConfirm)) { showExitConfirm = !showExitConfirm; showSettings = false; }
        }

        private void DrawNavigation()
        {
            if (SkyActive) { DrawSkyNavigation(); return; }
            art.Panel(navigation, "01", "NAVIGATION");
            if (art.Button(new Rect(navigation.xMax - 42, navigation.y + 10, 32, 32), "−")) isLeftPanelCollapsed = true;
            Rect view = new Rect(navigation.x + 14, navigation.y + 52, navigation.width - 28, navigation.height - 68);
            float navContentH = Stage == 1 ? 1230f : 636f;
            navigationScroll = GUI.BeginScrollView(view, navigationScroll, new Rect(0, 0, view.width - 16, navContentH), false, false);
            float w = view.width - 18;
            art.Text(new Rect(2, 0, w, 17), "CHOOSE A SCALE  /  1-4", 10, art.Muted);
            for (int i = 0; i < 4; i++)
            {
                Rect row = new Rect(0, 30 + i * 68, w, 60);
                bool active = Stage == i + 1 && !SkyActive;
                if (active) art.Round(row, new Color(0.085f, 0.16f, 0.17f));
                art.Arc(new Vector2(16, row.y + 23), active ? 8 : 5, 0, 360, active ? art.Teal : art.Edge, active ? 2 : 1);
                art.Text(new Rect(36, row.y + 8, w - 42, 23), StageNames[i], 15, active ? art.Teal : art.Ink, bold: active);
                art.Text(new Rect(36, row.y + 33, w - 40, 25), StageSpans[i], 10, art.Muted);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) engine?.JumpToStage(i + 1);
                if (i < 3) art.Line(new Vector2(16, row.y + 35), new Vector2(16, row.y + 72), art.Edge);
            }
            art.Line(new Vector2(0, 312), new Vector2(w, 312), art.Edge);
            if (Stage == 1)
            {
                string cur = engine != null ? (engine.currentTargetName ?? "") : "";
                art.Text(new Rect(2, 326, w, 18), "EARTH ORBIT & SATELLITES", 10, art.Teal);
                if (art.Button(new Rect(0, 348, w, 34), "Earth & Satellites  [E]", engine != null && engine.IsViewingEarthSystem)) engine?.FocusOnEarthOrbit();
                if (art.Button(new Rect(0, 388, (w - 6) / 2, 32), "ISS  [I]", cur.Contains("ISS"))) engine?.FocusOnISS();
                if (art.Button(new Rect((w + 6) / 2, 388, (w - 6) / 2, 32), "Starlink", cur.Contains("Starlink"))) engine?.FocusOnStarlink();
                if (art.Button(new Rect(0, 426, (w - 6) / 2, 32), "Moon", cur.Contains("The Moon"))) engine?.FocusOnMoon();
                if (art.Button(new Rect((w + 6) / 2, 426, (w - 6) / 2, 32), "Overview", cur.Contains("Overview"))) engine?.FocusOnOverview();

                art.Text(new Rect(2, 472, w, 18), "LAGRANGE TELESCOPES (L1 / L2)", 10, art.Amber);
                if (art.Button(new Rect(0, 494, w, 32), "L2 Observatory Hub  [L]", engine != null && engine.IsViewingLagrangeSystem)) engine?.FocusOnLagrangeL2();
                if (art.Button(new Rect(0, 532, (w - 6) / 2, 32), "JWST  [J]", cur.Contains("Webb"))) engine?.FocusOnJWST();
                if (art.Button(new Rect((w + 6) / 2, 532, (w - 6) / 2, 32), "Roman", cur.Contains("Roman"))) engine?.FocusOnRoman();
                if (art.Button(new Rect(0, 570, (w - 6) / 2, 32), "Euclid", cur.Contains("Euclid"))) engine?.FocusOnEuclid();
                if (art.Button(new Rect((w + 6) / 2, 570, (w - 6) / 2, 32), "Gaia", cur.Contains("Gaia"))) engine?.FocusOnGaia();
                if (art.Button(new Rect(0, 608, (w - 6) / 2, 32), "SOHO / L1", cur.Contains("SOHO"))) engine?.FocusOnSohoDscovr();
                if (art.Button(new Rect((w + 6) / 2, 608, (w - 6) / 2, 32), "Images ↗")) OpenObservatoryGallery("All");

                art.Text(new Rect(2, 654, w, 18), "DEEP SPACE MISSIONS", 10, art.Amber);
                if (art.Button(new Rect(0, 676, w, 32), "Tesla Roadster  [X]", cur.Contains("Tesla"))) engine?.FocusOnTeslaRoadster();
                if (art.Button(new Rect(0, 714, (w - 6) / 2, 32), "Voyager 1  [V]", cur.Contains("Voyager 1"))) engine?.FocusOnVoyager1();
                if (art.Button(new Rect((w + 6) / 2, 714, (w - 6) / 2, 32), "Voyager 2", cur.Contains("Voyager 2"))) engine?.FocusOnVoyager2();

                art.Text(new Rect(2, 760, w, 18), "PLANETS & BELTS", 10, art.Amber);
                string[] solarTargets = { "Sun", "Mercury", "Venus", "Earth", "Mars", "Asteroid Belt", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto / Kuiper", "Halley Comet" };
                string[] solarMatch = { "Photosphere", "Mercury", "Venus", "Earth & Satellites", "Mars", "Asteroid Belt", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto", "Halley" };
                for (int i = 0; i < solarTargets.Length; i++)
                {
                    Rect r = new Rect((i % 2) * (w / 2 + 2), 782 + (i / 2) * 38, w / 2 - 3, 32);
                    if (art.Button(r, solarTargets[i], cur.Contains(solarMatch[i]))) FocusTarget(i);
                }
                art.Text(new Rect(2, 1020, w, 140), "All 8 planets, Asteroid & Kuiper Belts, Earth LEO/MEO/GEO satellites, Sun-Earth L1/L2 telescopes (JWST, Roman, Euclid, Gaia, SOHO), Tesla Roadster & Voyager 1/2.", 12, art.Muted);
            }
            else
            {
                art.Text(new Rect(2, 330, w, 18), "FOCUS A TARGET", 10, art.Amber);
                string[] names = Stage == 2 ? new[] { "Galactic core", "Orion Spur", "Galaxy overview", "Solar system" } : Stage == 3 ? new[] { "Milky Way", "Andromeda", "Triangulum", "Group overview" } : new[] { "Web filaments", "Particle horizon" };
                for (int i = 0; i < names.Length; i++)
                {
                    Rect r = new Rect((i % 2) * (w / 2 + 2), 358 + (i / 2) * 40, w / 2 - 3, 34);
                    if (art.Button(r, names[i])) FocusTarget(i);
                }
                art.Text(new Rect(2, 532, w, 80), StageNotes[Stage - 1], 12, art.Muted);
            }
            GUI.EndScrollView();
        }
        private void FocusTarget(int i)
        {
            if (engine == null) return;
            engine.StopTour();
            if (Stage == 1)
            {
                Action[] actions =
                {
                    engine.FocusOnSun, engine.FocusOnMercury, engine.FocusOnVenus, engine.FocusOnEarth,
                    engine.FocusOnMars, engine.FocusOnAsteroidBelt, engine.FocusOnJupiter, engine.FocusOnSaturn,
                    engine.FocusOnUranus, engine.FocusOnNeptune, engine.FocusOnPluto, engine.FocusOnHalleyComet
                };
                if (i >= 0 && i < actions.Length) actions[i]();
            }
            else if (Stage == 2) { if (i == 0) engine.FocusOnSgrA(); else if (i == 1) engine.FocusOnOrionSpur(); else if (i == 2) engine.FocusOnMilkyWay(); else engine.ReturnToSolarSystem(); }
            else if (Stage == 3) { if (i == 0) engine.FocusOnLocalMilkyWay(); else if (i == 1) engine.FocusOnAndromeda(); else if (i == 2) engine.FocusOnTriangulum(); else engine.FocusOnLocalGroup(); }
            else { if (i == 0) engine.FocusOnCosmicFilaments(); else engine.FocusOnCMB(); }
        }

        private void DrawInstrument()
        {
            art.Panel(instrument, "02", SkyActive ? "SKY CATALOG" : "SCIENCE INSTRUMENTS");
            if (art.Button(new Rect(instrument.xMax - 42, instrument.y + 10, 32, 32), "−")) isRightPanelCollapsed = true;
            string[] tabs = { "Light transit", "Craft", "Sky" };
            if (!SkyActive)
                for (int i = 0; i < 3; i++)
                    if (art.Button(new Rect(instrument.x + 16 + i * 110, instrument.y + 50, 104, 34), tabs[i], activeRightTab == i)) SelectInstrument(i);
            float top = SkyActive ? 56 : 98;
            Rect view = new Rect(instrument.x + 18, instrument.y + top, instrument.width - 36, instrument.height - top - 18);
            int tab = SkyActive ? 2 : activeRightTab;
            float contentHeight = tab == 2 ? ObservatoryContentHeight() : tab == 1 ? 615 : 564;
            instrumentScroll = GUI.BeginScrollView(view, instrumentScroll, new Rect(0, 0, view.width - 17, contentHeight), false, false);
            float w = view.width - 20;
            if (tab == 0) DrawTransit(w);
            else if (tab == 1) DrawBenchmarks(w);
            else DrawObservatory(w);
            GUI.EndScrollView();
        }
        private void DrawTransit(float w)
        {
            double span = TravelTimeCalculator.GetSpanKmFromZoom(Stage);
            art.Text(new Rect(0, 0, w, 18), "LIGHT TRAVEL / ACROSS THIS SCALE", 10, art.Muted);
            art.Text(new Rect(0, 26, w, 38), TravelTimeCalculator.FormatDuration(span / TravelTimeCalculator.C_KM_S), 25, art.Amber);
            art.Text(new Rect(0, 74, w, 40), TravelTimeCalculator.FormatSpan(span, activeUnitSystem), 12, art.Muted);
            float progress = Pulse != null ? Pulse.ProgressNormalized : 0;
            bool running = Pulse != null && Pulse.IsPulseActive;
            bool paused = Pulse != null && Pulse.IsPaused;
            Vector2 c = new Vector2(w / 2, 204);
            art.Arc(c, 75, 135, 405, art.Edge, 2);
            art.Arc(c, 67, 135, 135 + 270 * progress, art.Teal, 3);
            for (int i = 0; i <= 30; i++)
            {
                float a = (135 + 9 * i) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                art.Line(c + d * 81, c + d * (i % 5 == 0 ? 88 : 84), i % 5 == 0 ? art.Muted : art.Edge);
            }
            art.Text(new Rect(0, 170, w, 48), $"{progress * 100:0}%", 32, art.Ink, TextAnchor.MiddleCenter);
            art.Text(new Rect(0, 222, w, 20), running ? (paused ? "PAUSED" : "WAVE IN TRANSIT") : progress >= 1 ? "TRANSIT COMPLETE" : "READY TO EMIT", 10, art.Teal, TextAnchor.MiddleCenter);
            if (running || progress >= 1)
            {
                string milestone = TravelTimeCalculator.GetLightPulseMilestone(Stage, Pulse != null ? Pulse.CurrentDistanceKm : span);
                art.Text(new Rect(0, 276, w, 20), milestone, 11, art.Amber, TextAnchor.MiddleCenter, bold: true);
                art.Text(new Rect(0, 297, w, 24), TravelTimeCalculator.FormatRawDistance(Pulse != null ? Pulse.CurrentDistanceKm : span, activeUnitSystem) + " traversed", 11, art.Muted, TextAnchor.MiddleCenter);
            }
            else
            {
                art.Text(new Rect(0, 284, w, 36), "c = " + TravelTimeCalculator.FormatRawDistance(TravelTimeCalculator.C_KM_S, activeUnitSystem) + "/s", 12, art.Muted, TextAnchor.MiddleCenter);
            }
            if (art.Button(new Rect(0, 331, w, 42), running ? "Restart light pulse" : "Emit light pulse  [Space]", primary: true, enabled: !SkyActive)) engine?.FirePulse();
            if (art.Button(new Rect(0, 381, w, 34), paused ? "Resume wave" : "Pause wave", paused, enabled: running)) Pulse?.TogglePause();
            art.Text(new Rect(0, 433, w, 18), "PLAYBACK RATE", 10, art.Muted);
            float[] speeds = { 0.25f, 0.5f, 1 };
            for (int i = 0; i < 3; i++)
                if (art.Button(new Rect(i * (w + 6) / 3, 458, (w - 12) / 3, 30), speeds[i].ToString("0.##") + "x", Pulse != null && Mathf.Approximately(Pulse.SpeedMultiplier, speeds[i]))) Pulse?.SetSpeedMultiplier(speeds[i]);
            art.Text(new Rect(0, 505, w, 56), Stage == 4 ? "Illustrative playback. Distance / c assumes a static universe; cosmic expansion is not modeled." : "Illustrative playback: the full crossing is compressed into 10 seconds at 1x. Travel time above is physical time.", 12, art.Muted);
        }
        private void DrawBenchmarks(float w)
        {
            double span = TravelTimeCalculator.GetSpanKmFromZoom(Stage);
            art.Text(new Rect(0, 0, w, 20), "SAME DISTANCE / DIFFERENT SPEEDS", 10, art.Muted);
            string[] names = { "Photon", "Relativistic probe", "Parker Solar Probe", "Voyager 1", "Commercial jet" };
            double[] speeds = { TravelTimeCalculator.SPEED_PHOTON, TravelTimeCalculator.SPEED_RELATIVISTIC, TravelTimeCalculator.SPEED_PARKER_SOLAR_PROBE, TravelTimeCalculator.SPEED_VOYAGER_1, TravelTimeCalculator.SPEED_JETLINER };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 36 + i * 102;
                art.Text(new Rect(0, y, w, 23), names[i], 15, i == 0 ? art.Teal : art.Ink);
                art.Text(new Rect(0, y + 27, w, 34), TravelTimeCalculator.FormatVelocity(speeds[i], activeUnitSystem), 11, art.Muted);
                art.Text(new Rect(0, y + 60, w, 23), TravelTimeCalculator.FormatDuration(span / speeds[i]), 16, art.Amber);
                art.Line(new Vector2(0, y + 92), new Vector2(w, y + 92), art.Edge);
            }
            art.Text(new Rect(0, 558, w, 55), "Constant-speed comparisons in the observer's frame. No acceleration or cosmic expansion is modeled.", 12, art.Muted);
        }
        private void DrawSkyNavigation()
        {
            art.Panel(navigation, "01", "LOOK AROUND");
            if (art.Button(new Rect(navigation.xMax - 42, navigation.y + 10, 32, 32), "−")) isLeftPanelCollapsed = true;
            Rect view = new Rect(navigation.x + 14, navigation.y + 52, navigation.width - 28, navigation.height - 68);
            navigationScroll = GUI.BeginScrollView(view, navigationScroll, new Rect(0, 0, view.width - 16, 632), false, false);
            float w = view.width - 18;
            Vector2 c = new Vector2(w / 2, 88);
            art.Arc(c, 55, 0, 360, art.Edge, 2);
            for (int i = 0; i < 24; i++)
            {
                float angle = i * 15 * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                art.Line(c + d * 50, c + d * (i % 6 == 0 ? 40 : 46), i % 6 == 0 ? art.Amber : art.Muted);
            }
            string[] compass = { "N", "E", "S", "W" };
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2;
                Vector2 p = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 70;
                art.Text(new Rect(p.x - 14, p.y - 10, 28, 20), compass[i], 12, art.Ink, TextAnchor.MiddleCenter);
            }
            float heading = messierCatalog.ViewAzimuth * Mathf.Deg2Rad;
            Vector2 needle = new Vector2(Mathf.Sin(heading), -Mathf.Cos(heading));
            art.Line(c - needle * 14, c + needle * 36, art.Teal, 2);
            art.Arc(c, 4, 0, 360, art.Amber, 2);
            art.Text(new Rect(0, 173, w, 24), $"{messierCatalog.ViewDirection} / {messierCatalog.ViewAzimuth:000}°", 15, art.Teal, TextAnchor.MiddleCenter);
            string[] names = { "North", "East", "South", "West" };
            for (int i = 0; i < 4; i++)
                if (art.Button(new Rect((i % 2) * (w + 6) / 2, 211 + (i / 2) * 40, (w - 6) / 2, 34), names[i])) messierCatalog.LookToward(i * 90);
            if (art.Button(new Rect(0, 299, w, 38), "Horizon overview  [R]", primary: true)) messierCatalog.ResetSkyView();
            art.Text(new Rect(0, 355, w, 68), "Drag the sky or use arrow keys to look around. Scroll to zoom. Select a target to aim at it.", 12, art.Ink);
            art.Text(new Rect(0, 434, w, 18), "SKY LAYERS", 10, art.Amber);
            if (art.Button(new Rect(0, 461, w, 32), "Ground + horizon", messierCatalog.showLocalHorizonPlane)) messierCatalog.showLocalHorizonPlane = !messierCatalog.showLocalHorizonPlane;
            if (art.Button(new Rect(0, 501, w, 32), "Constellation lines", messierCatalog.showConstellationLines)) messierCatalog.showConstellationLines = !messierCatalog.showConstellationLines;
            if (art.Button(new Rect(0, 541, w, 32), "Deep-sky markers", messierCatalog.showMessierMarkers)) messierCatalog.showMessierMarkers = !messierCatalog.showMessierMarkers;
            if (art.Button(new Rect(0, 581, w, 32), "Star names", messierCatalog.showStarLabels)) messierCatalog.showStarLabels = !messierCatalog.showStarLabels;
            GUI.EndScrollView();
        }

        private float ObservatoryContentHeight()
        {
            int count = 0;
            if (messierCatalog != null)
                foreach (var obj in messierCatalog.Catalog)
                    if (!aboveHorizonOnly || messierCatalog.CalculateAltAz(obj.raHours, obj.decDegrees).isAboveHorizon) count++;
            return 425 + count * 58 + (showLocationPicker ? 412 : 0);
        }

        private void DrawObservatory(float w)
        {
            if (messierCatalog == null) return;
            var loc = messierCatalog.currentObserver;
            art.Text(new Rect(0, 0, w, 16), "OBSERVER / LOCAL SKY", 10, art.Muted);
            art.Text(new Rect(0, 23, w, 40), loc.locationName, 16, art.Amber);
            double offsetH = messierCatalog.TimeOffsetHours;
            string offsetTag = Math.Abs(offsetH) < 0.01 ? "LIVE" : (offsetH > 0 ? $"+{offsetH:0.#}h" : $"{offsetH:0.#}h");
            art.Text(new Rect(0, 60, w, 19), $"UTC {messierCatalog.CurrentObservationUtc:yyyy-MM-dd HH:mm}  ·  {offsetTag}", 11, Math.Abs(offsetH) < 0.01 ? art.Muted : art.Teal);
            float tbw = (w - 16) / 5f;
            if (art.Button(new Rect(0, 82, tbw, 26), "-6h")) messierCatalog.AddTimeOffsetHours(-6);
            if (art.Button(new Rect(tbw + 4, 82, tbw, 26), "-1h")) messierCatalog.AddTimeOffsetHours(-1);
            if (art.Button(new Rect((tbw + 4) * 2, 82, tbw, 26), "Now", Math.Abs(offsetH) < 0.01)) messierCatalog.ResetTimeOffset();
            if (art.Button(new Rect((tbw + 4) * 3, 82, tbw, 26), "+1h")) messierCatalog.AddTimeOffsetHours(1);
            if (art.Button(new Rect((tbw + 4) * 4, 82, tbw, 26), "+6h")) messierCatalog.AddTimeOffsetHours(6);
            if (art.Button(new Rect(0, 114, w, 30), showLocationPicker ? "Close locations" : "Change observer location", showLocationPicker))
            {
                showLocationPicker = !showLocationPicker;
                latitudeText = loc.latitude.ToString("0.0000", CultureInfo.InvariantCulture);
                longitudeText = loc.longitude.ToString("0.0000", CultureInfo.InvariantCulture);
            }
            float y = 156;
            if (showLocationPicker)
            {
                for (int i = 0; i < CelestialMessierCatalog.BuiltinLocations.Length; i++)
                {
                    var place = CelestialMessierCatalog.BuiltinLocations[i];
                    Rect r = new Rect((i % 2) * (w + 6) / 2, y + (i / 2) * 48, (w - 6) / 2, 42);
                    if (art.Button(r, place.locationName, place.locationName == loc.locationName))
                    {
                        messierCatalog.SetObserverLocation(place.locationName, place.latitude, place.longitude, place.regionDesc);
                        showLocationPicker = false;
                    }
                }
                y += 296;
                art.Text(new Rect(0, y, w, 18), "CUSTOM LOCATION / LATITUDE, LONGITUDE", 10, art.Muted);
                latitudeText = GUI.TextField(new Rect(0, y + 24, (w - 8) / 2, 28), latitudeText);
                longitudeText = GUI.TextField(new Rect((w + 8) / 2, y + 24, (w - 8) / 2, 28), longitudeText);
                bool validLat = float.TryParse(latitudeText, NumberStyles.Float, CultureInfo.InvariantCulture, out float customLat) && customLat >= -90 && customLat <= 90;
                bool validLon = float.TryParse(longitudeText, NumberStyles.Float, CultureInfo.InvariantCulture, out float customLon) && customLon >= -180 && customLon <= 180;
                if (art.Button(new Rect(0, y + 62, w, 32), "Use coordinates (north / east positive)", enabled: validLat && validLon))
                {
                    messierCatalog.SetObserverLocation("Custom observer", customLat, customLon, "User-entered coordinates");
                    showLocationPicker = false;
                }
                y += 116;
            }
            var target = messierCatalog.currentTarget;
            if (target != null)
            {
                var (alt, az, above) = messierCatalog.CalculateAltAz(target.raHours, target.decDegrees);
                art.Text(new Rect(0, y, w, 26), target.commonName, 18, art.Ink);
                art.Text(new Rect(0, y + 28, w, 20), $"Altitude {alt:+0.0;-0.0}° / Azimuth {az:000.0}°", 11, art.Muted);
                if (art.Button(new Rect(0, y + 55, w, 34), above ? "Aim at " + target.id : target.id + " is below the horizon", primary: true, enabled: above)) messierCatalog.LockTelescopeOnTarget(target);
            }
            if (art.Button(new Rect(0, y + 98, w, 30), target != null && target.HasImage ? "View telescope image / " + target.id : "Browse image gallery [G]")) OpenGallery(target);
            y += 142;
            art.Text(new Rect(0, y, w, 18), "CATALOG / SELECT TO AIM", 10, art.Teal);
            y += 22;
            if (art.Button(new Rect(0, y, (w - 6) / 2, 30), "Above horizon", aboveHorizonOnly)) aboveHorizonOnly = true;
            if (art.Button(new Rect((w + 6) / 2, y, (w - 6) / 2, 30), "All targets", !aboveHorizonOnly)) aboveHorizonOnly = false;
            y += 34;
            foreach (var obj in messierCatalog.Catalog)
            {
                var (alt, az, above) = messierCatalog.CalculateAltAz(obj.raHours, obj.decDegrees);
                if (aboveHorizonOnly && !above) continue;
                string title = (obj.objectType == CelestialObjectType.MajorStar ? obj.commonName : obj.id + " / " + obj.commonName);
                string status = $"Alt {alt:+0.0;-0.0}°   Az {az:000.0}°" + (above ? "" : "   below");
                bool selected = target == obj;
                Rect row = new Rect(0, y, w, 52);
                if (selected) art.Round(row, new Color(0.085f, 0.16f, 0.17f));
                art.Text(new Rect(8, y + 4, w - 16, 23), title, 12, above ? art.Ink : art.Muted);
                art.Text(new Rect(8, y + 29, w - 16, 20), status, 11, above ? art.Teal : art.Muted);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    messierCatalog.currentTarget = obj;
                    if (above) messierCatalog.LockTelescopeOnTarget(obj);
                }
                y += 58;
            }
            art.Text(new Rect(0, y + 8, w, 54), "110 Messier objects + 12 highlights; decorative background stars. Above horizon does not account for daylight or weather.", 11, art.Muted);
        }

        private void DrawViewportReadout()
        {
            float left = currentHUDMode == HUDViewMode.Full && !isLeftPanelCollapsed ? navigation.xMax + 30 : 42;
            float right = currentHUDMode == HUDViewMode.Full && !isRightPanelCollapsed ? instrument.x - 30 : width - 42;
            if (right - left < 230) return;
            string headingTitle = SkyActive ? $"{messierCatalog.ViewDirection} / {messierCatalog.ViewAltitude:+0;-0}°" : StageNames[Stage - 1];
            float titlePlateW = Mathf.Min(right - left, Mathf.Max(210f, headingTitle.Length * 15f + 44f));
            art.Round(new Rect(left - 12, 121, titlePlateW, 92), new Color(0.012f, 0.022f, 0.030f, 0.72f));
            art.Text(new Rect(left, 129, titlePlateW - 20, 18), SkyActive ? "CELESTIAL OBSERVATION" : $"EXPLORATION / 0{Stage}", 10, art.Teal);
            art.Text(new Rect(left, 155, titlePlateW - 20, 34), headingTitle, 27, art.Ink);
            art.Line(new Vector2(left, 204), new Vector2(left + 52, 204), art.Amber, 2);
            float y = footer.y - 63;
            if (currentHUDMode == HUDViewMode.Minimal && !SkyActive)
            {
                float qx = left;
                float qy = y - 38;
                if (Stage == 1)
                {
                    (string label, Action act)[] quickStage1 =
                    {
                        ("Earth [E]", () => engine?.FocusOnEarthOrbit()),
                        ("ISS [I]", () => engine?.FocusOnISS()),
                        ("Starlink", () => engine?.FocusOnStarlink()),
                        ("Asteroid Belt", () => engine?.FocusOnAsteroidBelt()),
                        ("Tesla [X]", () => engine?.FocusOnTeslaRoadster()),
                        ("Voyager 1 [V]", () => engine?.FocusOnVoyager1()),
                        ("Overview", () => engine?.FocusOnOverview())
                    };
                    for (int i = 0; i < quickStage1.Length; i++)
                    {
                        float pillW = Mathf.Min(128f, Mathf.Max(80f, quickStage1[i].label.Length * 8.2f + 22f));
                        if (qx + pillW > right) break;
                        if (art.Button(new Rect(qx, qy, pillW, 30), quickStage1[i].label)) { engine?.StopTour(); quickStage1[i].act(); }
                        qx += pillW + 8f;
                    }
                }
                else
                {
                    string[] quickTargets = Stage == 2 ? new[] { "Galactic core", "Orion Spur", "Galaxy overview", "Solar system" } :
                        Stage == 3 ? new[] { "Milky Way", "Andromeda", "Triangulum", "Group overview" } :
                        new[] { "Web filaments", "Particle horizon" };
                    for (int i = 0; i < quickTargets.Length; i++)
                    {
                        float pillW = Mathf.Min(126f, Mathf.Max(82f, quickTargets[i].Length * 8.5f + 24f));
                        if (qx + pillW > right) break;
                        if (art.Button(new Rect(qx, qy, pillW, 30), quickTargets[i])) FocusTarget(i);
                        qx += pillW + 8f;
                    }
                }
            }
            string readoutLine = SkyActive
                ? $"Bearing {messierCatalog.ViewAzimuth:000}°  /  Field of view {messierCatalog.ViewFieldOfView:0}°"
                : engine != null ? engine.currentTargetName + "  ·  " + TravelTimeCalculator.FormatCameraRange(Stage, engine.cameraDistance, activeUnitSystem) : "Survey camera";
            if (!SkyActive && engine != null && Stage == 1)
            {
                if (engine.currentTargetName.Contains("Tesla"))
                    readoutLine += "  ·  " + SolarSystemExpansion.GetTeslaRoadsterTelemetry(activeUnitSystem);
                else if (engine.currentTargetName.Contains("Voyager 1"))
                    readoutLine += "  ·  " + SolarSystemExpansion.GetVoyager1Telemetry(activeUnitSystem);
                else if (engine.currentTargetName.Contains("Voyager 2"))
                    readoutLine += "  ·  " + SolarSystemExpansion.GetVoyager2Telemetry(activeUnitSystem);
            }
            float readoutPlateW = Mathf.Min(right - left + 16, Mathf.Max(310f, readoutLine.Length * 7.6f + 28f));
            art.Round(new Rect(left - 10, y - 6, readoutPlateW, 56), new Color(0.012f, 0.022f, 0.030f, 0.72f));
            art.Text(new Rect(left, y, right - left, 22), readoutLine, 13, art.Ink);
            DrawMissionBriefingCard(left, right, y);
            art.Text(new Rect(left, y + 27, right - left, 20), SkyActive ? "DRAG / LOOK     SCROLL / ZOOM     R / HORIZON" : "DRAG / ORBIT     SCROLL / INSPECT     R / RESET", 10, art.Muted);
        }

        private static bool TryGetMissionBriefing(string targetName, out string key, out string title, out string body, out string galleryMission)
        {
            string t = targetName ?? "";
            key = title = body = galleryMission = null;

            if (t.Contains("Webb") || t.Contains("L2 Lagrange"))
            {
                key = "JWST"; galleryMission = "JWST";
                title = "JAMES WEBB SPACE TELESCOPE  ·  SUN-EARTH L2 (1.5M KM)";
                body = "6.5m gold-coated beryllium mirror behind a 5-layer sunshield operating near -233°C to image the earliest galaxies, star nurseries, and exoplanet atmospheres.";
            }
            else if (t.Contains("Roman"))
            {
                key = "Roman"; galleryMission = "Roman";
                title = "NANCY GRACE ROMAN TELESCOPE  ·  SUN-EARTH L2";
                body = "2.4m mirror with 100x Hubble's field of view — built to map billions of galaxies, measure dark energy, and test a starlight-blocking exoplanet coronagraph.";
            }
            else if (t.Contains("Euclid"))
            {
                key = "Euclid"; galleryMission = "Euclid";
                title = "ESA EUCLID TELESCOPE  ·  SUN-EARTH L2";
                body = "Wide-field visible & near-infrared dark-universe surveyor creating the largest 3D map of billions of galaxies across 10 billion years of cosmic history.";
            }
            else if (t.Contains("Gaia"))
            {
                key = "Gaia"; galleryMission = "Gaia";
                title = "ESA GAIA OBSERVATORY  ·  SUN-EARTH L2";
                body = "Dual astrometric telescopes behind a 10m circular sunshield charting the exact positions, distances, and 3D motions of nearly 2 billion Milky Way stars.";
            }
            else if (t.Contains("SOHO"))
            {
                key = "SOHO/DSCOVR"; galleryMission = "SOHO/DSCOVR";
                title = "SOHO & DSCOVR  ·  SUN-EARTH L1 (1.5M KM SUNWARD)";
                body = "Permanent sentinels between Earth and the Sun: SOHO monitors solar flares and comets while DSCOVR images the full sunlit Earth every 2 hours.";
            }
            else if (t.Contains("Tesla"))
            {
                key = "Tesla";
                title = "SPACEX TESLA ROADSTER ('STARMAN')  ·  HELIOCENTRIC ORBIT";
                body = "Launched Feb 6, 2018 on Falcon Heavy's maiden flight. Loops the Sun every 557 days from Earth's orbit (0.99 AU) out past Mars (1.66 AU).";
            }
            else if (t.Contains("Voyager"))
            {
                key = "Voyager";
                title = "VOYAGER 1 & 2  ·  INTERSTELLAR SPACE (LAUNCHED 1977)";
                body = "Humanity's farthest probes beyond the heliopause (>15 km/s). Radio signals take nearly a full day at light speed, carrying the Golden Record into the galaxy.";
            }
            else if (t.Contains("Earth") || t.Contains("ISS") || t.Contains("Starlink"))
            {
                key = "Earth";
                title = "EARTH ORBITAL SHELL  ·  LEO / MEO / GEO";
                body = "ISS (408 km) & SpaceX Starlink (550 km) race around Earth every 90 min, surrounded by Hubble, Polar weather sats, GPS (20,200 km), and GEO (35,786 km).";
            }
            return key != null;
        }

        private void DrawMissionBriefingCard(float left, float right, float readoutY)
        {
            if (SkyActive || engine == null || Stage != 1) return;
            if (!TryGetMissionBriefing(engine.currentTargetName, out string key, out string title, out string body, out string galleryMission)) return;

            Rect card = ActiveMissionBriefingRect;
            if (card.width < 280f) return;
            float cardW = card.width;
            art.Round(card, new Color(0.022f, 0.038f, 0.048f, 0.94f));
            art.Line(new Vector2(card.x + 10, card.y + 1), new Vector2(card.xMax - 10, card.y + 1), art.Amber, 2);
            art.Text(new Rect(card.x + 14, card.y + 10, cardW - 28, 18), title, 10, art.Amber, bold: true);
            art.Text(new Rect(card.x + 14, card.y + 30, cardW - 28, 52), body, 11, art.Ink);

            float btnY = card.yMax - 38f;
            bool playing = audioController != null && audioController.IsNarrationPlaying;
            if (playing && audioController.NarrationDuration > 0.1f)
            {
                float barY = btnY - 12f;
                float barW = cardW - 92f;
                art.Fill(new Rect(card.x + 14, barY, barW, 3f), new Color(0.16f, 0.24f, 0.28f, 0.9f));
                art.Fill(new Rect(card.x + 14, barY, barW * audioController.NarrationProgress, 3f), art.Teal);
                int curS = Mathf.FloorToInt(audioController.NarrationTime);
                int totS = Mathf.FloorToInt(audioController.NarrationDuration);
                art.Text(new Rect(card.x + 20 + barW, barY - 6f, 62f, 15f), $"{curS / 60}:{curS % 60:00} / {totS / 60}:{totS % 60:00}", 9, art.Teal, TextAnchor.MiddleRight);
            }
            float audioBtnW = galleryMission != null ? 156f : 184f;
            if (art.Button(new Rect(card.x + 14, btnY, audioBtnW, 28), playing ? "Stop audio briefing" : "Play audio briefing", playing))
            {
                if (playing) audioController?.StopNarration();
                else audioController?.PlayBriefing(key, force: true);
            }
            if (galleryMission != null)
            {
                if (art.Button(new Rect(card.x + 14 + audioBtnW + 10, btnY, cardW - audioBtnW - 38, 28), $"View {galleryMission} Images  ↗", primary: true))
                {
                    OpenObservatoryGallery(galleryMission);
                }
            }
        }
        private void DrawWorldLabels()
        {
            if (Camera.main == null) return;
            if (!SkyActive)
            {
                if (Stage == 1) DrawSolarSystemLabels();
                else DrawGalaxyLabels();
                return;
            }
            DrawHorizonLabels();
            skyLabelBounds.Clear();
            // Reserve the selected target first; crowded neighbors remain selectable in the catalog.
            for (int i = -1; i < messierCatalog.Catalog.Count; i++)
            {
                var obj = i < 0 ? messierCatalog.currentTarget : messierCatalog.Catalog[i];
                if (obj == null || (i >= 0 && obj == messierCatalog.currentTarget)) continue;
                if (messierCatalog.showLocalHorizonPlane && !messierCatalog.CalculateAltAz(obj.raHours, obj.decDegrees).isAboveHorizon) continue;
                bool star = obj.objectType == CelestialObjectType.MajorStar;
                if (star ? !messierCatalog.showStarLabels : !messierCatalog.showMessierMarkers) continue;
                Vector3 screen = Camera.main.WorldToScreenPoint(messierCatalog.GetWorldPositionOfObject(obj));
                Vector2 p = new Vector2(screen.x, Screen.height - screen.y) / InterfaceScale;
                if (screen.z <= 0 || p.x < 26 || p.x > width - 150 || p.y < 220 || p.y > footer.y - 95 || OverUI(p) || OverUI(p + Vector2.right * 140)) continue;
                bool selected = messierCatalog.currentTarget == obj;
                art.Arc(p, selected ? 11 : 4, 0, 360, selected ? art.Amber : art.Teal);
                Rect labelBounds = new Rect(p.x - 12, p.y - 12, 180, 43);
                bool overlaps = false;
                foreach (Rect used in skyLabelBounds) if (used.Overlaps(labelBounds)) { overlaps = true; break; }
                if (overlaps) continue;
                skyLabelBounds.Add(labelBounds);
                art.Text(new Rect(p.x + 17, p.y - 9, 150, 20), star ? obj.commonName : obj.id, 11, selected ? art.Amber : art.Muted);
                var horizontal = messierCatalog.CalculateAltAz(obj.raHours, obj.decDegrees);
                art.Text(new Rect(p.x + 17, p.y + 10, 150, 19), $"Alt {horizontal.altitudeDeg:+0.0;-0.0}°  Az {horizontal.azimuthDeg:000}°", 10, art.Muted);
                if (!showSettings && GUI.Button(labelBounds, GUIContent.none, GUIStyle.none)) messierCatalog.LockTelescopeOnTarget(obj);
            }
            if (messierCatalog.showConstellationLines && messierCatalog.Constellations != null)
            {
                foreach (var c in messierCatalog.Constellations)
                {
                    if (c.starCoordsRaDec == null || c.starCoordsRaDec.Length == 0) continue;
                    Vector3 centroid = Vector3.zero;
                    int visibleCount = 0;
                    foreach (var star in c.starCoordsRaDec)
                    {
                        if (messierCatalog.showLocalHorizonPlane && !messierCatalog.CalculateAltAz(star.x, star.y).isAboveHorizon) continue;
                        centroid += messierCatalog.RaDecToSpherePoint(star.x, star.y, messierCatalog.celestialSphereRadius * 0.99f);
                        visibleCount++;
                    }
                    if (visibleCount == 0) continue;
                    Vector3 worldPos = messierCatalog.vault3DRoot != null
                        ? messierCatalog.vault3DRoot.transform.TransformPoint(centroid / visibleCount)
                        : centroid / visibleCount;
                    Vector3 scr = Camera.main.WorldToScreenPoint(worldPos);
                    Vector2 cp = new Vector2(scr.x, Screen.height - scr.y) / InterfaceScale;
                    Rect cr = new Rect(cp.x - 56, cp.y - 10, 112, 20);
                    if (scr.z <= 0 || cr.xMin < 26 || cr.xMax > width - 26 || cr.yMin < 220 || cr.yMax > footer.y - 95 || OverUI(cp)) continue;
                    bool overlaps = false;
                    foreach (Rect used in skyLabelBounds) if (used.Overlaps(cr)) { overlaps = true; break; }
                    if (overlaps) continue;
                    skyLabelBounds.Add(cr);
                    art.Text(cr, c.name.ToUpperInvariant(), 10, new Color(0.45f, 0.78f, 0.86f, 0.82f), TextAnchor.MiddleCenter, bold: true);
                }
            }
        }

        private bool GalaxyLabel(Transform target, out Vector2 point, out Rect label)
        {
            point = Vector2.zero; label = new Rect();
            if (target == null || Camera.main == null || currentHUDMode == HUDViewMode.Hidden || SkyActive) return false;
            Vector3 screen = Camera.main.WorldToScreenPoint(target.position);
            point = new Vector2(screen.x, Screen.height - screen.y) / InterfaceScale;
            label = new Rect(point.x - 14, point.y - 15, 238, 62);
            if (OverUI(label.max) || label.xMax > width - 20) label.x = point.x - 224;
            if (label.yMax > footer.y - 100) label.y = point.y - 68;
            if (ActiveMissionBriefingRect.width > 0)
            {
                Rect paddedCard = new Rect(ActiveMissionBriefingRect.x - 8, ActiveMissionBriefingRect.y - 8, ActiveMissionBriefingRect.width + 16, ActiveMissionBriefingRect.height + 16);
                if (paddedCard.Overlaps(label)) return false;
            }
            return screen.z > 0 && label.xMin > 20 && label.xMax < width - 20 && label.yMin > 215 && label.yMax < footer.y - 100
                && !OverUI(label.min) && !OverUI(label.max);
        }

        public bool TryGetGalaxyLabelBounds(Transform target, out Rect bounds)
        {
            Layout();
            return GalaxyLabel(target, out _, out bounds);
        }

        public bool SunLabelContains(Vector2 screenPoint)
        {
            Layout();
            return !BlocksSceneInput && engine != null && Stage == 2 && GalaxyLabel(engine.SolarBeacon, out _, out Rect rect)
                && rect.Contains(new Vector2(screenPoint.x, Screen.height - screenPoint.y) / InterfaceScale);
        }

        private void DrawSolarSystemLabels()
        {
            if (engine == null || BlocksSceneInput || currentHUDMode == HUDViewMode.Hidden) return;
            var exp = SolarSystemExpansion.Instance;
            if (exp == null) return;

            skyLabelBounds.Clear();
            if (engine.IsViewingLagrangeSystem)
            {
                DrawSolarCallout(exp.JWST, "JAMES WEBB (JWST)", "Sun-Earth L2 · Infrared flagship", engine.FocusOnJWST, highlight: true);
                DrawSolarCallout(exp.Roman, "NANCY GRACE ROMAN", "Sun-Earth L2 · 100x Hubble FoV", engine.FocusOnRoman, highlight: true);
                DrawSolarCallout(exp.Euclid, "ESA EUCLID", "Sun-Earth L2 · Dark Universe survey", engine.FocusOnEuclid);
                DrawSolarCallout(exp.Gaia, "ESA GAIA", "Sun-Earth L2 · 1.8B star astrometry", engine.FocusOnGaia);
                DrawSolarCallout(exp.SohoDscovr, "SOHO & DSCOVR (L1)", "Sun-Earth L1 · Solar & Earth watch", engine.FocusOnSohoDscovr);
            }
            else if (engine.IsViewingEarthSystem)
            {
                DrawSolarCallout(exp.ISS, "ISS / LEO 408 KM", "51.6° incl · Space Station", engine.FocusOnISS, highlight: true);
                DrawSolarCallout(exp.StarlinkLead, "SPACEX STARLINK", "LEO 550 km · 53° shells & train", engine.FocusOnStarlink);
                DrawSolarCallout(exp.Hubble, "HUBBLE TELESCOPE", "LEO 540 km · 28.5° incl", null);
                DrawSolarCallout(exp.GPSLead, "GPS / MEO 20,200 KM", "55° navigation planes", null);
                DrawSolarCallout(exp.GEOLead, "GEOSTATIONARY BELT", "GEO 35,786 km · Equatorial", null);
                DrawSolarCallout(exp.Moon, "THE MOON", "384,400 km · Natural satellite", engine.FocusOnMoon);
                DrawSolarCallout(exp.LagrangeL2Hub, "L2 TELESCOPES (JWST)", "1.5M km · JWST, Roman, Euclid, Gaia", engine.FocusOnLagrangeL2, highlight: true);
            }
            else
            {
                // Keep floating mission callouts clear of the Sun's screen disk in Solar System overview.
                if (Camera.main != null && engine.stage1SolarSystem != null)
                {
                    Vector3 sunScr = Camera.main.WorldToScreenPoint(engine.stage1SolarSystem.transform.position);
                    if (sunScr.z > 0)
                    {
                        Vector2 sp = new Vector2(sunScr.x, Screen.height - sunScr.y) / InterfaceScale;
                        skyLabelBounds.Add(new Rect(sp.x - 56f, sp.y - 56f, 112f, 112f));
                    }
                }
                DrawSolarCallout(exp.LagrangeL2Hub, "L2 TELESCOPES (JWST)", "JWST, Roman, Euclid & Gaia at L2", engine.FocusOnLagrangeL2, highlight: true);
                DrawSolarCallout(exp.TeslaRoadster, "TESLA ROADSTER", SolarSystemExpansion.GetTeslaRoadsterTelemetry(activeUnitSystem), engine.FocusOnTeslaRoadster, highlight: true);
                DrawSolarCallout(exp.Voyager1, "VOYAGER 1", SolarSystemExpansion.GetVoyager1Telemetry(activeUnitSystem), engine.FocusOnVoyager1, highlight: true);
                DrawSolarCallout(exp.Voyager2, "VOYAGER 2", SolarSystemExpansion.GetVoyager2Telemetry(activeUnitSystem), engine.FocusOnVoyager2);
                DrawSolarCallout(exp.Ceres, "ASTEROID BELT", "2.2–3.2 AU · Mars to Jupiter", engine.FocusOnAsteroidBelt);
                DrawSolarCallout(exp.HalleyComet, "HALLEY'S COMET", "Periodic comet · 76-year orbit", engine.FocusOnHalleyComet);
            }
            if (engine.HasHoveredSolarBody)
            {
                Vector2 hp = new Vector2(engine.HoveredSolarBodyScreenPos.x, Screen.height - engine.HoveredSolarBodyScreenPos.y) / InterfaceScale;
                if (!OverUI(hp))
                {
                    art.Arc(hp, 14f, 0, 360, art.Teal, 2);
                    string hint = "Click to focus · " + engine.HoveredSolarBodyLabel;
                    float pw = Mathf.Max(148f, hint.Length * 7.0f + 22f);
                    float px = hp.x + 20f + pw > width - 20f ? hp.x - pw - 20f : hp.x + 20f;
                    Rect pill = new Rect(px, hp.y - 13f, pw, 26f);
                    art.Round(pill, new Color(0.015f, 0.030f, 0.038f, 0.92f));
                    art.Text(pill, hint, 11, art.Teal, TextAnchor.MiddleCenter, bold: true);
                }
            }
        }

        private void DrawSolarCallout(Transform target, string title, string subtitle, Action focus, bool highlight = false)
        {
            if (!GalaxyLabel(target, out Vector2 p, out Rect label)) return;
            foreach (Rect used in skyLabelBounds) if (used.Overlaps(label)) return;
            skyLabelBounds.Add(label);
            art.Arc(p, highlight ? 8 : 5, 0, 360, highlight ? art.Amber : art.Teal, 2);
            float textX = label.x < p.x - 30 ? label.x + 8 : p.x + 22;
            art.Round(new Rect(textX - 8, label.y + 1, 214, 54), new Color(.015f, .027f, .032f, .88f));
            art.Text(new Rect(textX, label.y + 4, 198, 19), title, 11, highlight ? art.Amber : art.Teal, bold: true);
            art.Text(new Rect(textX, label.y + 24, 198, 28), subtitle, 10, art.Ink);
            if (focus != null && GUI.Button(label, GUIContent.none, GUIStyle.none)) { engine.StopTour(); focus(); }
        }

        private void DrawGalaxyLabels()
        {
            if (engine == null || BlocksSceneInput) return;
            if (Stage == 2)
                DrawGalaxyLabel(engine.SolarBeacon, "OUR SUN / ORION SPUR", "26,000 ly from center · Click to go home", null, true);
            else if (Stage == 3)
            {
                DrawGalaxyLabel(engine.LocalMilkyWay, "MILKY WAY", "Our home galaxy", engine.FocusOnLocalMilkyWay);
                DrawGalaxyLabel(engine.Andromeda, "ANDROMEDA / M31", "Major spiral galaxy", engine.FocusOnAndromeda);
                DrawGalaxyLabel(engine.Triangulum, "TRIANGULUM / M33", "Third-largest Local Group galaxy", engine.FocusOnTriangulum);
            }
            else return;
            float left = currentHUDMode == HUDViewMode.Full && !isLeftPanelCollapsed ? navigation.xMax + 30 : 42;
            float right = currentHUDMode == HUDViewMode.Full && !isRightPanelCollapsed ? instrument.x - 30 : width - 42;
            string credit = Stage == 2 ? "Milky Way artist's map: NASA/JPL-Caltech/R. Hurt (SSC/Caltech)" :
                "M33: ESO/Digitized Sky Survey 2. Acknowledgement: Davide De Martin\nMilky Way map: NASA/JPL-Caltech/R. Hurt (SSC/Caltech)";
            art.Text(new Rect(left, footer.y - 108, right - left, 42), credit, 10, art.Muted);
        }

        private void DrawGalaxyLabel(Transform target, string title, string subtitle, Action focus, bool sun = false)
        {
            if (!GalaxyLabel(target, out Vector2 p, out Rect label)) return;
            art.Arc(p, sun ? 10 : 5, 0, 360, sun ? art.Amber : art.Teal, 2);
            float textX = label.x < p.x - 30 ? label.x + 8 : p.x + 25;
            art.Round(new Rect(textX - 8, label.y + 1, 210, 56), new Color(.015f, .027f, .032f, .91f));
            art.Text(new Rect(textX, label.y + 4, 195, 20), title, 11, sun ? art.Amber : art.Teal, bold: true);
            art.Text(new Rect(textX, label.y + 25, 193, 30), subtitle, 10, art.Ink);
            // Sun activation is handled on pointer release by the engine, with drag cancellation.
            if (focus != null && GUI.Button(label, GUIContent.none, GUIStyle.none)) { engine.StopTour(); focus(); }
        }
        private void DrawHorizonLabels()
        {
            if (!messierCatalog.showLocalHorizonPlane) return;
            string[] labels = { "NORTH", "NORTHEAST", "EAST", "SOUTHEAST", "SOUTH", "SOUTHWEST", "WEST", "NORTHWEST" };
            for (int i = 0; i < 24; i++)
            {
                Vector3 screen = Camera.main.WorldToScreenPoint(messierCatalog.HorizonDirection(i * 15, 0) * 5800);
                Vector2 p = new Vector2(screen.x, Screen.height - screen.y) / InterfaceScale;
                if (screen.z <= 0 || p.x < 90 || p.x > width - 90 || p.y < 230 || p.y > footer.y - 110 || OverUI(p) || OverUI(p + Vector2.right * 80) || OverUI(p - Vector2.right * 80)) continue;
                art.Line(p + Vector2.up * -7, p + Vector2.up * 7, i % 3 == 0 ? art.Amber : art.Muted, 2);
                if (i % 3 == 0) art.Text(new Rect(p.x - 80, p.y + 14, 160, 28), labels[i / 3] + $" / {i * 15:000}°", 11, art.Amber, TextAnchor.MiddleCenter);
            }
        }

        private void DrawFooter()
        {
            if (SkyActive)
            {
                art.Round(footer, new Color(0.025f, 0.038f, 0.048f, 0.97f));
                float x0 = footer.x + 18, y0 = footer.y + 25;
                art.Text(new Rect(x0, footer.y + 12, 280, 17), "OBSERVATORY / HORIZON VIEW", 10, art.Teal);
                art.Text(new Rect(x0, footer.y + 39, 350, 25), "Arrow keys to pan · S to return to flight", 12, art.Ink);
                float x1 = footer.xMax - 558;
                bool leftSkyOpen = currentHUDMode == HUDViewMode.Full && !isLeftPanelCollapsed;
                if (art.Button(new Rect(x1, y0, 100, 36), "Zoom out −")) messierCatalog.ZoomView(10);
                if (art.Button(new Rect(x1 + 108, y0, 100, 36), "Zoom in +")) messierCatalog.ZoomView(-10);
                if (art.Button(new Rect(x1 + 222, y0, 156, 36), "Horizon overview [R]", primary: !leftSkyOpen)) messierCatalog.ResetSkyView();
                if (art.Button(new Rect(x1 + 388, y0, 152, 36), "Return to flight [S]")) ToggleStarryNight();
                return;
            }
            art.Round(footer, new Color(0.025f, 0.038f, 0.048f, 0.97f));
            float x = footer.x + 18;
            bool leftNavOpen = currentHUDMode == HUDViewMode.Full && !isLeftPanelCollapsed;
            bool rightTransitOpen = currentHUDMode == HUDViewMode.Full && !isRightPanelCollapsed && activeRightTab == 0;
            if (!leftNavOpen)
            {
                art.Text(new Rect(x, footer.y + 12, 310, 16), "SURVEY SCALE / SELECT A SECTOR", 10, art.Muted);
                string[] labels = { "01  SOL", "02  GALAXY", "03  GROUP", "04  WEB" };
                for (int i = 0; i < 4; i++)
                    if (art.Button(new Rect(x + i * 91, footer.y + 36, 85, 32), labels[i], Stage == i + 1 && !SkyActive)) engine?.JumpToStage(i + 1);
            }
            else
            {
                art.Text(new Rect(x, footer.y + 18, 340, 18), $"ACTIVE SECTOR  /  0{Stage} {StageNames[Stage - 1].ToUpperInvariant()}", 11, art.Teal);
                art.Text(new Rect(x, footer.y + 42, 360, 20), StageSpans[Stage - 1], 12, art.Muted);
            }
            float right = footer.xMax - 18;
            if (art.Button(new Rect(right - 122, footer.y + 25, 122, 38), "Reset view [R]")) engine?.ResetCamera();
            bool touring = engine != null && engine.isTourActive;
            if (art.Button(new Rect(right - 258, footer.y + 25, 128, 38), touring ? "Stop tour [T]" : "Guided tour [T]", touring)) engine?.ToggleTour();
            if (art.Button(new Rect(right - 414, footer.y + 25, 148, 38), "Light pulse [Space]", primary: !rightTransitOpen, enabled: !SkyActive)) engine?.FirePulse();
            float orbScale = engine != null ? engine.orbitalTimeScale : 1f;
            string orbLabel = orbScale <= 0.01f ? "Orbits: paused [P]" : orbScale > 2f ? "Orbits: 5x [P]" : "Orbits: 1x [P]";
            if (art.Button(new Rect(right - 560, footer.y + 25, 138, 38), orbLabel, orbScale <= 0.01f || orbScale > 2f)) engine?.CycleOrbitalTimeScale();
            if (width > 1650)
            {
                float tx = x + 394;
                art.Text(new Rect(tx, footer.y + 25, right - 586 - tx, 20), touring ? $"GUIDED TOUR / SECTOR {engine.tourCurrentStage}" : "FREE EXPLORATION", 11, art.Teal);
                art.Text(new Rect(tx, footer.y + 49, right - 586 - tx, 18), "SCHEMATIC SPATIAL SCALES", 10, art.Muted);
            }
        }
        private void DrawSettings()
        {
            if (Event.current.type == EventType.MouseDown && !settings.Contains(Event.current.mousePosition) && !header.Contains(Event.current.mousePosition))
            {
                showSettings = false;
                Event.current.Use();
                return;
            }
            bool previousContrast = art.HighContrast;
            art.HighContrast = true;
            art.Panel(settings, "03", $"PREFERENCES  ·  v{Application.version}");
            if (art.Button(new Rect(settings.xMax - 42, settings.y + 10, 32, 32), "×")) { showSettings = false; art.HighContrast = previousContrast; return; }
            art.HighContrast = previousContrast;
            float x = settings.x + 16, y = settings.y + 54, w = settings.width - 32;
            string units = activeUnitSystem == UnitSystem.Kilometers ? "Metric" : activeUnitSystem == UnitSystem.Miles ? "Miles" : "Dual";
            if (art.Button(new Rect(x, y, w, 32), "Units: " + units + " [U]")) CycleUnitSystem();
            if (art.Button(new Rect(x, y + 42, 50, 32), "A-")) SetScale(userScale - 0.1f);
            art.Text(new Rect(x + 58, y + 42, 166, 32), $"Text scale {userScale:0.0}x", 12, art.Ink, TextAnchor.MiddleCenter);
            if (art.Button(new Rect(x + w - 50, y + 42, 50, 32), "A+")) SetScale(userScale + 0.1f);
            if (art.Button(new Rect(x, y + 84, w, 32), "High contrast", isHighContrast))
            {
                isHighContrast = !isHighContrast;
                PlayerPrefs.SetInt("Cosmic_A11y_Contrast", isHighContrast ? 1 : 0);
            }
            bool narration = audioController != null && audioController.IsNarratorAutoPlay;
            if (art.Button(new Rect(x, y + 126, w, 28), narration ? "Narration: on" : "Narration: off", narration)) audioController?.ToggleNarrator();
            if (audioController != null)
            {
                art.Text(new Rect(x, y + 168, w, 18), $"SPACE MUSIC / {audioController.TrackCount} INSTRUMENTALS", 10, art.Teal);
                art.Text(new Rect(x, y + 194, w, 36), audioController.GetCurrentTrackTitle(), 15, art.Ink);
                if (art.Button(new Rect(x, y + 240, (w - 8) / 2, 30), audioController.IsMusicEnabled ? "Pause music" : "Play music")) audioController.ToggleMusic();
                if (art.Button(new Rect(x + (w + 8) / 2, y + 240, (w - 8) / 2, 30), "Next track ›")) audioController.NextTrack();
                if (art.Button(new Rect(x, y + 280, (w - 8) / 2, 30), "Shuffle", audioController.ShuffleMusic)) audioController.ToggleShuffle();
                if (art.Button(new Rect(x + (w + 8) / 2, y + 280, (w - 8) / 2, 30), audioController.IsAudioMuted ? "Unmute audio" : "Mute all audio", audioController.IsAudioMuted)) audioController.ToggleAudioMute();
                art.Text(new Rect(x, y + 326, w, 18), $"Music volume / {audioController.musicTargetVolume * 100:0}%", 12, art.Muted);
                float volume = GUI.HorizontalSlider(new Rect(x, y + 358, w, 20), audioController.musicTargetVolume, 0, 1);
                if (!Mathf.Approximately(volume, audioController.musicTargetVolume)) audioController.SetMusicVolume(volume);
            }
            if (art.Button(new Rect(x, y + 390, (w - 8) / 2, 32), "Field guide [F1]")) OpenHelp();
            if (art.Button(new Rect(x + (w + 8) / 2, y + 390, (w - 8) / 2, 32), "Shortcuts [?]")) { showSettings = false; showControlsOverlay = true; }
            bool startEarth = engine != null && engine.startWithEarth;
            if (art.Button(new Rect(x, y + 430, w, 32), startEarth ? "Start view: Earth orbit" : "Start view: Solar system", startEarth))
            {
                engine?.SetStartWithEarth(!startEarth);
            }
            bool reduced = engine != null && engine.reducedMotion;
            if (art.Button(new Rect(x, y + 470, w, 32), reduced ? "Reduced motion: on" : "Reduced motion: off", reduced))
            {
                engine?.SetReducedMotion(!reduced);
            }
        }

        private void DrawControlsOverlay()
        {
            art.Fill(new Rect(0, 0, width, height), new Color(0.005f, 0.012f, 0.018f, 0.78f));
            float mw = Mathf.Min(760f, width - 64f);
            float mh = Mathf.Min(476f, height - 64f);
            Rect modal = new Rect((width - mw) * 0.5f, (height - mh) * 0.5f, mw, mh);
            art.Panel(modal, "05", "KEYBOARD & NAVIGATION SHORTCUTS");
            if (art.Button(new Rect(modal.xMax - 114, modal.y + 12, 98, 32), "Close [Esc]")) { showControlsOverlay = false; return; }
            (string key, string desc)[] leftCol =
            {
                ("1 – 4", "Jump between Solar System, Milky Way, Local Group & Cosmic Web"),
                ("Click planet", "Directly focus any 3D planet, Sun, Moon, Ceres or Pluto"),
                ("E  /  I", "Earth Orbit & Satellites  /  International Space Station (ISS)"),
                ("L  /  J", "Sun–Earth L2 Lagrange Hub  /  James Webb Space Telescope"),
                ("X  /  V", "SpaceX Tesla Roadster (Starman)  /  Voyager 1 Interstellar"),
                ("Drag  /  Wheel", "Orbit target or look around  /  Inspect closer or zoom FOV"),
                ("R", "Reset current sector view or restore Observatory horizon")
            };
            (string key, string desc)[] rightCol =
            {
                ("Space", "Emit or restart Light Pulse with live cosmic milestones"),
                ("P", "Cycle Orbital Time speed: 1x  →  5x  →  Paused"),
                ("T", "Start or stop automated narrated Cosmic Tour"),
                ("S", "Enter or exit local-sky Celestial Observatory"),
                ("G  /  ← →", "Open Deep Sky & Telescope Gallery  /  Step detail photos"),
                ("M  /  H  /  U", "Mute audio  /  Cycle HUD mode  /  Cycle km / miles / dual"),
                ("?  /  F1  /  Esc", "This shortcut guide  /  Offline HTML guide  /  Close or Exit")
            };
            float colW = (mw - 68f) * 0.5f;
            float topY = modal.y + 66f;
            for (int i = 0; i < leftCol.Length; i++)
            {
                float ry = topY + i * 50f;
                art.Round(new Rect(modal.x + 22, ry, 96, 28), new Color(0.11f, 0.17f, 0.20f, 0.96f));
                art.Text(new Rect(modal.x + 22, ry, 96, 28), leftCol[i].key, 11, art.Amber, TextAnchor.MiddleCenter, bold: true);
                art.Text(new Rect(modal.x + 128, ry - 2, colW - 106, 36), leftCol[i].desc, 11, art.Ink);

                float rx = modal.x + 46 + colW;
                art.Round(new Rect(rx, ry, 102, 28), new Color(0.11f, 0.17f, 0.20f, 0.96f));
                art.Text(new Rect(rx, ry, 102, 28), rightCol[i].key, 11, art.Teal, TextAnchor.MiddleCenter, bold: true);
                art.Text(new Rect(rx + 112, ry - 2, colW - 112, 36), rightCol[i].desc, 11, art.Ink);
            }
            art.Text(new Rect(modal.x + 22, modal.yMax - 36, mw - 44, 22), "Tip: Press F1 anytime to open the full illustrated offline HTML Field Guide in your browser.", 11, art.Muted);
        }

        private void DrawExitConfirm()
        {
            art.Fill(new Rect(0, 0, width, height), new Color(0.005f, 0.012f, 0.018f, 0.72f));
            Rect modal = new Rect((width - 360f) * 0.5f, (height - 172f) * 0.5f, 360f, 172f);
            art.Panel(modal, "00", $"EXIT ASTRONAUTICA  v{Application.version}");
            art.Text(new Rect(modal.x + 22, modal.y + 58, modal.width - 44, 42), "Close the deep space survey console and exit to desktop?", 13, art.Ink);
            float bw = (modal.width - 56f) * 0.5f;
            if (art.Button(new Rect(modal.x + 22, modal.yMax - 54, bw, 36), "Cancel  [Esc]")) showExitConfirm = false;
            if (art.Button(new Rect(modal.x + 34 + bw, modal.yMax - 54, bw, 36), "Exit app", primary: true)) engine?.QuitApplication();
        }

        public static string HelpPath => System.IO.Path.Combine(Application.streamingAssetsPath, "Help/index.html");

        public void OpenHelp()
        {
            if (!System.IO.File.Exists(HelpPath))
            {
                Debug.LogWarning("The offline field guide is missing. Reinstall the complete Astronautica package.");
                return;
            }
            Application.OpenURL(new System.Uri(HelpPath).AbsoluteUri);
        }
        private void SetScale(float value)
        {
            userScale = Mathf.Clamp(value, 0.9f, 1.8f);
            PlayerPrefs.SetFloat("Cosmic_A11y_Scale", userScale);
        }
    }
}
