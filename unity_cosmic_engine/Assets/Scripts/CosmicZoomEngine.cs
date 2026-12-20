using System.Collections;
using UnityEngine;

namespace CosmicZoom
{
    /// <summary>
    /// Master engine coordinating the 4 Universal Scales in native Unity:
    /// Stage 1: The Solar System Scale (~8.33 Light-Hours)
    /// Stage 2: The Milky Way Galaxy Scale (~100,000 Light-Years)
    /// Stage 3: The Local Group Scale (~10 Million Light-Years)
    /// Stage 4: The Macro Cosmic Web & Boundary (~93 Billion Light-Years)
    /// Features continuous inspection zoom from close-up features out to full overview,
    /// target lock-on (Sun, Earth, Jupiter, Saturn, Sgr A*), 360-degree orbital view,
    /// and universal escape/quit handling.
    /// </summary>
    public class CosmicZoomEngine : MonoBehaviour
    {
        [Header("Stage Root Hierarchies")]
        public GameObject stage1SolarSystem;
        public GameObject stage2MilkyWay;
        public GameObject stage3LocalGroup;
        public GameObject stage4CosmicWeb;

        [Header("Camera & Viewport")]
        public Camera mainCamera;
        public Transform cameraFocusTarget;

        [Header("Audio Controller")]
        public CosmicAudioController audioController;

        [Header("Pulse Emitter")]
        public LightPulseEmitter lightPulseEmitter;

        [Header("Scale & Stage State")]
        [Range(1.0f, 4.0f)]
        public float currentZoom = 1.0f;
        public int activeStageIndex { get; private set; } = 1;

        [Header("Continuous Inspection Zoom & Orbit")]
        public string currentTargetName = "Sun";
        public Vector3 currentTargetPosition = Vector3.zero;
        public Transform currentTargetTransform = null;
        public float cameraDistance = 35.0f;
        public float targetDistance = 35.0f;
        public float minCameraDistance = 3.5f;
        public float maxCameraDistance = 250.0f;
        public float cameraPitch = 24.0f;
        public float cameraYaw = 0.0f;
        private float targetPitch = 24.0f;
        private float targetYaw = 0.0f;
        private bool sunPointerDown;
        private Vector2 sunPointerStart;
        private bool bodyPointerDown;
        private Vector2 bodyPointerStart;
        private string hoveredBodyLabel;
        private Vector2 hoveredBodyScreenPos;
        private struct PickableBody { public Transform tr; public string name; public float radius; public System.Action act; }
        private PickableBody[] cachedSolarBodies;
        public bool HasHoveredSolarBody => !string.IsNullOrEmpty(hoveredBodyLabel);
        public string HoveredSolarBodyLabel => hoveredBodyLabel;
        public Vector2 HoveredSolarBodyScreenPos => hoveredBodyScreenPos;
        public Transform SolarBeacon => FindChildRecursive(stage2MilkyWay, "Our_Position_Sun_Beacon");
        public Transform LocalMilkyWay => FindChildRecursive(stage3LocalGroup, "LocalGroup_MilkyWay");
        public Transform Andromeda => FindChildRecursive(stage3LocalGroup, "LocalGroup_Andromeda_M31");
        public Transform Triangulum => FindChildRecursive(stage3LocalGroup, "LocalGroup_Triangulum_M33");

        [Header("Automated Guided Tour")]
        public bool isTourActive { get; private set; } = false;
        public int tourCurrentStage { get; private set; } = 1;
        private Coroutine tourCoroutine = null;

        [Header("Startup & Motion Preferences")]
        public bool startWithEarth = false;
        public bool reducedMotion = false;
        public float orbitalTimeScale { get; private set; } = 1.0f;
        public static float EffectiveOrbitalTimeScale { get; private set; } = 1.0f;

        public bool IsViewingEarthSystem =>
            activeStageIndex == 1 && !IsViewingLagrangeSystem && (
                currentTargetName.Contains("Earth") ||
                currentTargetName.Contains("ISS") ||
                currentTargetName.Contains("Starlink") ||
                currentTargetName.Contains("Hubble") ||
                currentTargetName.Contains("GPS") ||
                currentTargetName.Contains("Geostationary") ||
                currentTargetName.Contains("The Moon"));

        public bool IsViewingLagrangeSystem =>
            activeStageIndex == 1 && (
                currentTargetName.Contains("Lagrange") ||
                currentTargetName.Contains("Webb") ||
                currentTargetName.Contains("Roman") ||
                currentTargetName.Contains("Euclid") ||
                currentTargetName.Contains("Gaia") ||
                currentTargetName.Contains("SOHO"));

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (audioController == null) audioController = FindAnyObjectByType<CosmicAudioController>();
            if (lightPulseEmitter == null) lightPulseEmitter = FindAnyObjectByType<LightPulseEmitter>();

            startWithEarth = PlayerPrefs.GetInt("Cosmic_Start_Earth", 0) == 1;
            reducedMotion = PlayerPrefs.GetInt("Cosmic_A11y_ReducedMotion", 0) == 1;
            RefreshEffectiveOrbitalScale();
            var expansion = stage1SolarSystem != null ? stage1SolarSystem.GetComponent<SolarSystemExpansion>() : null;
            if (expansion != null) expansion.EnsureBuilt();

            JumpToStage(1);
            if (startWithEarth)
            {
                FocusOnEarthOrbit();
            }
            cameraDistance = targetDistance;
            cameraPitch = targetPitch;
            cameraYaw = targetYaw;
        }

        public void SetStartWithEarth(bool enabled)
        {
            startWithEarth = enabled;
            PlayerPrefs.SetInt("Cosmic_Start_Earth", enabled ? 1 : 0);
        }

        public void SetReducedMotion(bool enabled)
        {
            reducedMotion = enabled;
            PlayerPrefs.SetInt("Cosmic_A11y_ReducedMotion", enabled ? 1 : 0);
            RefreshEffectiveOrbitalScale();
        }

        public void CycleOrbitalTimeScale()
        {
            if (orbitalTimeScale <= 0.01f) orbitalTimeScale = 1.0f;
            else if (orbitalTimeScale < 2.0f) orbitalTimeScale = 5.0f;
            else orbitalTimeScale = 0.0f;
            RefreshEffectiveOrbitalScale();
        }

        public void SetOrbitalTimeScale(float scale)
        {
            orbitalTimeScale = Mathf.Clamp(scale, 0f, 10f);
            RefreshEffectiveOrbitalScale();
        }

        private void RefreshEffectiveOrbitalScale()
        {
            EffectiveOrbitalTimeScale = reducedMotion ? orbitalTimeScale * 0.2f : orbitalTimeScale;
        }

        private void Update()
        {
            // Help remains available while a gallery, search field or settings overlay is open.
            if (Input.GetKeyDown(KeyCode.F1)) { CosmicHUD.Instance?.OpenHelp(); return; }
            // 1. Universal Escape Key: Exit Starry Night or Quit Game
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (CosmicHUD.Instance != null && CosmicHUD.Instance.HandledOverlayEscape) return;
                if (CosmicHUD.Instance != null && CosmicHUD.Instance.CloseOverlay()) return;
                var messier = CelestialMessierCatalog.Instance ?? FindAnyObjectByType<CelestialMessierCatalog>();
                if (messier != null && messier.isStarryNightActive)
                {
                    messier.ExitStarryNight();
                }
                else if (CosmicHUD.Instance != null)
                {
                    CosmicHUD.Instance.OpenExitConfirm();
                }
                else
                {
                    QuitApplication();
                }
            }

            if (CosmicHUD.Instance != null && CosmicHUD.Instance.BlocksSceneInput) { sunPointerDown = false; bodyPointerDown = false; hoveredBodyLabel = null; return; }
            if (Input.GetKeyDown(KeyCode.G)) { CosmicHUD.Instance?.OpenGallery(); return; }
            if (Input.GetKeyDown(KeyCode.Question) || Input.GetKeyDown(KeyCode.Slash)) { CosmicHUD.Instance?.ToggleControlsOverlay(); return; }
            if (Input.GetKeyDown(KeyCode.M)) { audioController?.ToggleAudioMute(); }
            if (Input.GetKeyDown(KeyCode.P)) { CycleOrbitalTimeScale(); }

            // Keyboard Shortcuts: Keys 1, 2, 3, 4 for Universal Scales
            if (Input.GetKeyDown(KeyCode.Alpha1)) JumpToStage(1);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) JumpToStage(2);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) JumpToStage(3);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) JumpToStage(4);

            // Direct Solar System, Earth Orbit & Lagrange shortcuts: E (Earth), I (ISS), J (JWST), L (L2 Hub), X (Tesla), V (Voyager 1)
            if (Input.GetKeyDown(KeyCode.E)) { if (activeStageIndex != 1) JumpToStage(1); FocusOnEarthOrbit(); }
            else if (Input.GetKeyDown(KeyCode.I)) { if (activeStageIndex != 1) JumpToStage(1); FocusOnISS(); }
            else if (Input.GetKeyDown(KeyCode.J)) { if (activeStageIndex != 1) JumpToStage(1); FocusOnJWST(); }
            else if (Input.GetKeyDown(KeyCode.L)) { if (activeStageIndex != 1) JumpToStage(1); FocusOnLagrangeL2(); }
            else if (Input.GetKeyDown(KeyCode.X)) { if (activeStageIndex != 1) JumpToStage(1); FocusOnTeslaRoadster(); }
            else if (Input.GetKeyDown(KeyCode.V)) { if (activeStageIndex != 1) JumpToStage(1); FocusOnVoyager1(); }

            // Guided Tour toggle: Key T
            if (Input.GetKeyDown(KeyCode.T))
            {
                ToggleTour();
            }

            // Light pulse trigger: Spacebar
            if (Input.GetKeyDown(KeyCode.Space))
            {
                FirePulse();
            }

            // Zero Gyro / Reset Camera: Key R
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetCamera();
            }

            // Starry Night & Messier observation mode toggle: Key S
            if (Input.GetKeyDown(KeyCode.S))
            {
                var hud = CosmicHUD.Instance ?? FindAnyObjectByType<CosmicHUD>();
                if (hud != null) hud.ToggleStarryNight();
            }

            // Unit system toggle: Key U
            if (Input.GetKeyDown(KeyCode.U))
            {
                var hud = CosmicHUD.Instance ?? FindAnyObjectByType<CosmicHUD>();
                if (hud != null) hud.CycleUnitSystem();
            }

            // HUD View Mode Toggle: Key H
            if (Input.GetKeyDown(KeyCode.H))
            {
                var hud = CosmicHUD.Instance ?? FindAnyObjectByType<CosmicHUD>();
                if (hud != null) hud.CycleHUDMode();
            }

            // Starry Night decouples flight camera
            var messierCat = CelestialMessierCatalog.Instance;
            if (messierCat != null && messierCat.isStarryNightActive)
            {
                return;
            }

            // 2. Continuous Inspection Mouse Wheel Zooming
            bool overUI = IsPointerOverConsoleUI();
            HandleMapPointer(Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButton(0), Input.GetMouseButtonUp(0), overUI);
            HandleSolarBodyPointer(Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButton(0), Input.GetMouseButtonUp(0), overUI);
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f && !overUI)
            {
                if (isTourActive) StopTour();
                // Proportional scroll step: smooth close-up control without abrupt stage jumps
                float zoomStep = (targetDistance * 0.22f + 0.8f) * (scroll > 0 ? 1f : -1f);
                targetDistance = Mathf.Clamp(targetDistance - zoomStep, minCameraDistance, maxCameraDistance);
            }

            // 3. Smooth Orbit Controls (Right Mouse Button ALWAYS, or Left Drag outside active HUD)
            if ((Input.GetMouseButton(1) || (Input.GetMouseButton(0) && !sunPointerDown)) && !IsPointerOverConsoleUI())
            {
                float mx = Input.GetAxis("Mouse X");
                float my = Input.GetAxis("Mouse Y");
                if (Mathf.Abs(mx) > 0.01f || Mathf.Abs(my) > 0.01f)
                {
                    if (isTourActive) StopTour();
                    targetYaw += mx * 2.8f;
                    targetPitch = Mathf.Clamp(targetPitch - my * 2.4f, -85f, 85f);
                }
            }

            // Keyboard Camera Orbiting / Panning: Arrow keys or WASD
            float kh = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            float kv = (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            if (Mathf.Abs(kh) > 0.05f || Mathf.Abs(kv) > 0.05f)
            {
                targetYaw += kh * 60f * Time.deltaTime;
                targetPitch = Mathf.Clamp(targetPitch - kv * 50f * Time.deltaTime, -85f, 85f);
            }

            // 4. Smooth Camera Positioning
            if (currentTargetTransform != null)
            {
                currentTargetPosition = currentTargetTransform.position;
            }

            float distRate = reducedMotion ? 28.0f : 6.5f;
            float rotRate = reducedMotion ? 28.0f : 8.0f;
            cameraDistance = Mathf.Lerp(cameraDistance, targetDistance, Mathf.Clamp01(Time.deltaTime * distRate));
            cameraPitch = Mathf.Lerp(cameraPitch, targetPitch, Mathf.Clamp01(Time.deltaTime * rotRate));
            cameraYaw = Mathf.Lerp(cameraYaw, targetYaw, Mathf.Clamp01(Time.deltaTime * rotRate));

            Quaternion rot = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
            Vector3 camPos = currentTargetPosition + rot * new Vector3(0, 0, -cameraDistance);

            if (mainCamera != null)
            {
                mainCamera.transform.position = camPos;
                mainCamera.transform.LookAt(currentTargetPosition);
            }
        }

        private bool IsPointerOverConsoleUI()
        {
            return CosmicHUD.Instance != null && CosmicHUD.Instance.IsPointerOverInterface();
        }

        public bool IsSunHit(Vector2 screenPoint)
        {
            if (activeStageIndex != 2 || SolarBeacon == null || mainCamera == null) return false;
            Vector3 p = mainCamera.WorldToScreenPoint(SolarBeacon.position);
            if (p.z <= 0) return false;
            Vector3 edge = mainCamera.WorldToScreenPoint(SolarBeacon.position + mainCamera.transform.right * .7f);
            float radius = Mathf.Max(16, Vector2.Distance(p, edge));
            return Vector2.Distance(screenPoint, p) <= radius || (CosmicHUD.Instance != null && CosmicHUD.Instance.SunLabelContains(screenPoint));
        }

        // The release must finish on the same target. Moving away and back is still a drag.
        public void HandleMapPointer(Vector2 position, bool down, bool held, bool up, bool overInterface)
        {
            if (overInterface || activeStageIndex != 2 || (CosmicHUD.Instance != null && CosmicHUD.Instance.BlocksSceneInput)
                || (CelestialMessierCatalog.Instance != null && CelestialMessierCatalog.Instance.isStarryNightActive))
            { sunPointerDown = false; return; }
            if (down) { sunPointerDown = IsSunHit(position); sunPointerStart = position; }
            if (sunPointerDown && (held || up) && Vector2.Distance(position, sunPointerStart) > 8) sunPointerDown = false;
            if (!up) return;
            bool travel = sunPointerDown && IsSunHit(position);
            sunPointerDown = false;
            if (travel) ReturnToSolarSystem();
        }

        public void ReturnToSolarSystem() { JumpToStage(1); }

        private void EnsureSolarBodyCache()
        {
            if (cachedSolarBodies != null && cachedSolarBodies.Length > 0 && cachedSolarBodies[0].tr != null) return;
            if (stage1SolarSystem == null) return;
            var exp = SolarSystemExpansion.Instance;
            cachedSolarBodies = new PickableBody[]
            {
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "Sun_Photosphere"), name = "Sun", radius = 3.6f, act = FocusOnSun },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "Mercury"), name = "Mercury", radius = 0.9f, act = FocusOnMercury },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "Venus"), name = "Venus", radius = 1.1f, act = FocusOnVenus },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "earth"), name = "Earth & Satellites", radius = 1.4f, act = FocusOnEarthOrbit },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "Mars"), name = "Mars", radius = 1.0f, act = FocusOnMars },
                new PickableBody { tr = exp != null ? exp.Ceres : null, name = "Ceres · Asteroid Belt", radius = 0.9f, act = FocusOnAsteroidBelt },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "jupiter"), name = "Jupiter", radius = 2.8f, act = FocusOnJupiter },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "saturn"), name = "Saturn & Rings", radius = 2.8f, act = FocusOnSaturn },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "Uranus"), name = "Uranus", radius = 2.0f, act = FocusOnUranus },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "neptune"), name = "Neptune", radius = 2.0f, act = FocusOnNeptune },
                new PickableBody { tr = FindChildRecursive(stage1SolarSystem, "Pluto"), name = "Pluto & Kuiper Belt", radius = 1.1f, act = FocusOnPluto },
                new PickableBody { tr = exp != null ? exp.Moon : null, name = "The Moon", radius = 0.6f, act = FocusOnMoon }
            };
        }

        public bool TryPickSolarBody(Vector2 screenPoint, out string label, out System.Action focusAction, out Vector2 bodyScreenPos)
        {
            label = null;
            focusAction = null;
            bodyScreenPos = Vector2.zero;
            if (activeStageIndex != 1 || stage1SolarSystem == null || mainCamera == null) return false;

            EnsureSolarBodyCache();
            if (cachedSolarBodies == null) return false;

            float bestDist = float.MaxValue;
            float bestDepth = float.MaxValue;
            for (int i = 0; i < cachedSolarBodies.Length; i++)
            {
                var b = cachedSolarBodies[i];
                if (b.tr == null || b.tr == currentTargetTransform) continue;
                Vector3 sp = mainCamera.WorldToScreenPoint(b.tr.position);
                if (sp.z <= 0.2f) continue;
                Vector3 edge = mainCamera.WorldToScreenPoint(b.tr.position + mainCamera.transform.right * b.radius);
                float hitRadius = Mathf.Clamp(Vector2.Distance(sp, edge), 18f, 64f);
                float d = Vector2.Distance(screenPoint, new Vector2(sp.x, sp.y));
                if (d <= hitRadius && (sp.z < bestDepth || (Mathf.Abs(sp.z - bestDepth) < 2f && d < bestDist)))
                {
                    bestDepth = sp.z;
                    bestDist = d;
                    label = b.name;
                    focusAction = b.act;
                    bodyScreenPos = new Vector2(sp.x, sp.y);
                }
            }
            return focusAction != null;
        }

        public void HandleSolarBodyPointer(Vector2 position, bool down, bool held, bool up, bool overInterface)
        {
            if (overInterface || activeStageIndex != 1 || (CosmicHUD.Instance != null && CosmicHUD.Instance.BlocksSceneInput)
                || (CelestialMessierCatalog.Instance != null && CelestialMessierCatalog.Instance.isStarryNightActive))
            {
                bodyPointerDown = false;
                hoveredBodyLabel = null;
                return;
            }
            if (!held && TryPickSolarBody(position, out string lbl, out _, out Vector2 bsp))
            {
                hoveredBodyLabel = lbl;
                hoveredBodyScreenPos = bsp;
            }
            else if (!held)
            {
                hoveredBodyLabel = null;
            }

            if (down)
            {
                bodyPointerDown = TryPickSolarBody(position, out _, out _, out _);
                bodyPointerStart = position;
            }
            if (bodyPointerDown && (held || up) && Vector2.Distance(position, bodyPointerStart) > 8f)
            {
                bodyPointerDown = false;
            }
            if (!up) return;
            bool shouldFocus = bodyPointerDown;
            bodyPointerDown = false;
            if (shouldFocus && TryPickSolarBody(position, out _, out System.Action act, out _))
            {
                if (isTourActive) StopTour();
                act();
            }
        }

        public void QuitApplication()
        {
            Debug.Log("[CosmicZoomEngine] Exiting application...");
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        public void FocusOnTarget(string name, Vector3 pos, float defaultDist, float minDist, float maxDist, Transform t = null)
        {
            if (t != null)
            {
                Renderer[] renderers = t.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    float radius = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
                    defaultDist = Mathf.Max(defaultDist, radius * 5f);
                    maxDist = Mathf.Max(maxDist, defaultDist * 2);
                }
            }
            currentTargetName = name;
            currentTargetPosition = pos;
            currentTargetTransform = t;
            minCameraDistance = minDist;
            maxCameraDistance = maxDist;
            targetDistance = defaultDist;
            targetPitch = 32.0f;
            targetYaw = 0.0f;

            if (audioController != null) audioController.PlaySoftChime();
        }

        // --- Quick Focus Targets for Features & Ships ---

        public void FocusOnSun()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "Sun_Photosphere");
            FocusOnTarget("Sun (Solar Photosphere)", Vector3.zero, defaultDist: 20.0f, minDist: 6.0f, maxDist: 150.0f, t);
        }

        public void FocusOnMercury()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "Mercury");
            FocusOnTarget("Mercury (0.39 AU)", t != null ? t.position : new Vector3(9f, 0, 0), defaultDist: 3.6f, minDist: 1.2f, maxDist: 45.0f, t);
        }

        public void FocusOnVenus()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "Venus");
            FocusOnTarget("Venus (0.72 AU)", t != null ? t.position : new Vector3(-13f, 0, 0), defaultDist: 4.5f, minDist: 1.6f, maxDist: 50.0f, t);
        }

        public void FocusOnEarth()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "earth");
            Vector3 p = t != null ? t.position : new Vector3(12.7f, 0.3f, 12.7f);
            FocusOnTarget("Earth & Satellites (1.0 AU)", p, defaultDist: 7.2f, minDist: 1.5f, maxDist: 60.0f, t);
        }

        public void FocusOnEarthOrbit()
        {
            FocusOnEarth();
            targetPitch = 26.0f;
            audioController?.PlayBriefing("Earth");
        }

        public void FocusOnISS()
        {
            Transform t = SolarSystemExpansion.Instance?.ISS ?? FindChildRecursive(stage1SolarSystem, "International_Space_Station");
            FocusOnTarget("ISS (LEO · 408 km · 51.6°)", t != null ? t.position : Vector3.zero, defaultDist: 1.2f, minDist: 0.45f, maxDist: 16.0f, t);
            targetPitch = 20.0f;
            audioController?.PlayBriefing("Earth");
        }

        public void FocusOnStarlink()
        {
            Transform t = SolarSystemExpansion.Instance?.StarlinkLead ?? FindChildRecursive(stage1SolarSystem, "Starlink_Constellation");
            FocusOnTarget("SpaceX Starlink (LEO · 550 km)", t != null ? t.position : Vector3.zero, defaultDist: 2.2f, minDist: 0.5f, maxDist: 20.0f, t);
            targetPitch = 24.0f;
        }

        public void FocusOnMoon()
        {
            Transform t = SolarSystemExpansion.Instance?.Moon ?? FindChildRecursive(stage1SolarSystem, "Moon");
            FocusOnTarget("The Moon (384,400 km)", t != null ? t.position : Vector3.zero, defaultDist: 2.4f, minDist: 0.8f, maxDist: 25.0f, t);
        }

        public void FocusOnMars()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "Mars");
            FocusOnTarget("Mars (1.52 AU)", t != null ? t.position : new Vector3(10f, 0, -21f), defaultDist: 4.2f, minDist: 1.4f, maxDist: 55.0f, t);
        }

        public void FocusOnAsteroidBelt()
        {
            Transform t = SolarSystemExpansion.Instance?.Ceres ?? FindChildRecursive(stage1SolarSystem, "Ceres");
            FocusOnTarget("Main Asteroid Belt & Ceres (2.2–3.2 AU)", t != null ? t.position : new Vector3(-27f, 0, -15f), defaultDist: 24.0f, minDist: 2.2f, maxDist: 140.0f, t);
            targetPitch = 38.0f;
        }

        public void FocusOnJupiter()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "jupiter");
            Vector3 p = t != null ? t.position : new Vector3(-31.1f, -0.6f, 21.8f);
            FocusOnTarget("Jupiter & Galilean Moons (5.2 AU)", p, defaultDist: 12.0f, minDist: 3.5f, maxDist: 90.0f, t);
        }

        public void FocusOnSaturn()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "saturn");
            Vector3 p = t != null ? t.position : new Vector3(-18.5f, 0.8f, -50.7f);
            FocusOnTarget("Saturn & Rings (9.5 AU)", p, defaultDist: 12.5f, minDist: 3.5f, maxDist: 100.0f, t);
        }

        public void FocusOnUranus()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "Uranus");
            FocusOnTarget("Uranus (19.2 AU · 97.8° tilt)", t != null ? t.position : new Vector3(-29f, 0, 62f), defaultDist: 9.0f, minDist: 3.0f, maxDist: 85.0f, t);
        }

        public void FocusOnNeptune()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "neptune");
            FocusOnTarget("Neptune (30.1 AU)", t != null ? t.position : new Vector3(0, 0, 88f), defaultDist: 9.5f, minDist: 3.0f, maxDist: 95.0f, t);
        }

        public void FocusOnPluto()
        {
            Transform t = FindChildRecursive(stage1SolarSystem, "Pluto");
            FocusOnTarget("Pluto & Kuiper Belt (39.5 AU)", t != null ? t.position : new Vector3(72f, 6.5f, 65f), defaultDist: 7.0f, minDist: 1.6f, maxDist: 140.0f, t);
        }

        public void FocusOnHalleyComet()
        {
            Transform t = SolarSystemExpansion.Instance?.HalleyComet ?? FindChildRecursive(stage1SolarSystem, "Halley_Comet");
            FocusOnTarget("Halley's Comet (Periodic · 76 yrs)", t != null ? t.position : Vector3.zero, defaultDist: 10.0f, minDist: 2.0f, maxDist: 100.0f, t);
        }

        public void FocusOnTeslaRoadster()
        {
            Transform t = SolarSystemExpansion.Instance?.TeslaRoadster ?? FindChildRecursive(stage1SolarSystem, "Tesla_Roadster_Starman");
            FocusOnTarget("SpaceX Tesla Roadster (Starman)", t != null ? t.position : new Vector3(-18f, 0, 14f), defaultDist: 4.5f, minDist: 1.0f, maxDist: 110.0f, t);
            targetPitch = 28.0f;
            audioController?.PlayBriefing("Tesla");
        }

        public void FocusOnVoyager1()
        {
            Transform t = SolarSystemExpansion.Instance?.Voyager1 ?? FindChildRecursive(stage1SolarSystem, "Voyager_1");
            FocusOnTarget("Voyager 1 (Interstellar Space)", t != null ? t.position : new Vector3(-95f, 70f, -25f), defaultDist: 8.5f, minDist: 2.2f, maxDist: 240.0f, t);
            targetPitch = 24.0f;
            audioController?.PlayBriefing("Voyager");
        }

        public void FocusOnVoyager2()
        {
            Transform t = SolarSystemExpansion.Instance?.Voyager2 ?? FindChildRecursive(stage1SolarSystem, "Voyager_2");
            FocusOnTarget("Voyager 2 (Interstellar Space)", t != null ? t.position : new Vector3(-62f, -84f, 44f), defaultDist: 8.5f, minDist: 2.2f, maxDist: 240.0f, t);
            targetPitch = 24.0f;
            audioController?.PlayBriefing("Voyager");
        }

        public void FocusOnLagrangeL2()
        {
            Transform t = SolarSystemExpansion.Instance?.LagrangeL2Hub ?? FindChildRecursive(stage1SolarSystem, "Sun_Earth_L2_Hub");
            FocusOnTarget("Sun-Earth L2 Lagrange Hub (1.5M km)", t != null ? t.position : Vector3.zero, defaultDist: 4.8f, minDist: 1.4f, maxDist: 60.0f, t);
            targetPitch = 22.0f;
            audioController?.PlayBriefing("JWST");
        }

        public void FocusOnJWST()
        {
            Transform t = SolarSystemExpansion.Instance?.JWST ?? FindChildRecursive(stage1SolarSystem, "James_Webb_Space_Telescope");
            FocusOnTarget("James Webb Space Telescope (JWST · L2)", t != null ? t.position : Vector3.zero, defaultDist: 1.8f, minDist: 0.55f, maxDist: 30.0f, t);
            targetPitch = 22.0f;
            audioController?.PlayBriefing("JWST");
        }

        public void FocusOnRoman()
        {
            Transform t = SolarSystemExpansion.Instance?.Roman ?? FindChildRecursive(stage1SolarSystem, "Nancy_Grace_Roman_Telescope");
            FocusOnTarget("Nancy Grace Roman Telescope (L2)", t != null ? t.position : Vector3.zero, defaultDist: 1.8f, minDist: 0.55f, maxDist: 30.0f, t);
            targetPitch = 22.0f;
            audioController?.PlayBriefing("Roman");
        }

        public void FocusOnEuclid()
        {
            Transform t = SolarSystemExpansion.Instance?.Euclid ?? FindChildRecursive(stage1SolarSystem, "ESA_Euclid_Telescope");
            FocusOnTarget("ESA Euclid Dark Universe Telescope (L2)", t != null ? t.position : Vector3.zero, defaultDist: 1.8f, minDist: 0.55f, maxDist: 30.0f, t);
            targetPitch = 22.0f;
            audioController?.PlayBriefing("Euclid");
        }

        public void FocusOnGaia()
        {
            Transform t = SolarSystemExpansion.Instance?.Gaia ?? FindChildRecursive(stage1SolarSystem, "ESA_Gaia_Observatory");
            FocusOnTarget("ESA Gaia Astrometry Observatory (L2)", t != null ? t.position : Vector3.zero, defaultDist: 1.8f, minDist: 0.55f, maxDist: 30.0f, t);
            targetPitch = 22.0f;
            audioController?.PlayBriefing("Gaia");
        }

        public void FocusOnSohoDscovr()
        {
            Transform t = SolarSystemExpansion.Instance?.SohoDscovr ?? FindChildRecursive(stage1SolarSystem, "SOHO_DSCOVR_L1");
            FocusOnTarget("SOHO & DSCOVR Solar Observatories (L1)", t != null ? t.position : Vector3.zero, defaultDist: 2.0f, minDist: 0.6f, maxDist: 30.0f, t);
            targetPitch = 22.0f;
            audioController?.PlayBriefing("SOHO/DSCOVR");
        }

        public void FocusOnOverview()
        {
            FocusOnTarget("Solar System Overview", Vector3.zero, defaultDist: 225.0f, minDist: 6.0f, maxDist: 450.0f, null);
        }

        public void FocusOnSgrA()
        {
            FocusOnTarget("Sagittarius A* (Supermassive Core)", Vector3.zero, defaultDist: 14.0f, minDist: 4.0f, maxDist: 80.0f, null);
        }

        public void FocusOnOrionSpur()
        {
            Transform t = SolarBeacon;
            FocusOnTarget("Our Sun / Orion Spur / about 26,000 light-years from the center", t != null ? t.position : Vector3.zero, 65f, 3f, 220f, t);
            targetPitch = 70;
        }

        public void FocusOnMilkyWay()
        {
            FocusOnTarget("Milky Way Disk", Vector3.zero, defaultDist: 235.0f, minDist: 6.0f, maxDist: 400.0f, null);
            targetPitch = 70;
        }

        public void FocusOnAndromeda()
        {
            Transform t = FindChildRecursive(stage3LocalGroup, "Andromeda");
            FocusOnTarget("Andromeda Galaxy (M31)", t != null ? t.position : Vector3.zero, 95f, 7f, 250f, t);
        }

        public void FocusOnLocalGroup()
        {
            FocusOnTarget("Local Group / three major spirals / schematic spacing", Vector3.zero, defaultDist: 220.0f, minDist: 7.0f, maxDist: 400.0f, null);
            targetPitch = 60;
        }

        public void FocusOnTriangulum()
        {
            Transform t = Triangulum;
            FocusOnTarget("Triangulum Galaxy (M33) / about 3 million light-years away", t != null ? t.position : Vector3.zero, 85, 7, 250, t);
            targetPitch = 70;
        }

        public void FocusOnLocalMilkyWay()
        {
            Transform t = LocalMilkyWay;
            FocusOnTarget("Milky Way / our home galaxy", t != null ? t.position : Vector3.zero, 110, 7, 250, t);
            targetPitch = 70;
        }

        public void FocusOnCosmicFilaments()
        {
            FocusOnTarget("Cosmic Web Filaments", Vector3.zero, defaultDist: 240.0f, minDist: 8.0f, maxDist: 500.0f, null);
        }

        public void FocusOnCMB()
        {
            FocusOnTarget("CMB Horizon Sphere", Vector3.zero, defaultDist: 360.0f, minDist: 140.0f, maxDist: 600.0f, null);
        }

        private Transform FindChildRecursive(GameObject parent, string partialName)
        {
            if (parent == null) return null;
            string lower = partialName.ToLower();
            Transform[] children = parent.GetComponentsInChildren<Transform>(true);
            // Orbit_Earth_1AU precedes Earth in the hierarchy. Resolve actual bodies
            // first instead of locking to the first substring match at the origin.
            foreach (Transform t in children)
                if (string.Equals(t.name, partialName, System.StringComparison.OrdinalIgnoreCase)) return t;
            foreach (Transform t in children)
            {
                string name = t.name.ToLower();
                if (name.Contains(lower) && !name.Contains("orbit") && !name.Contains("ring") && !name.Contains("glow")) return t;
            }
            return null;
        }

        public void JumpToStage(int stageNumber, bool fromTour = false)
        {
            sunPointerDown = false;
            if (!fromTour && isTourActive)
            {
                StopTour();
            }

            CelestialMessierCatalog.Instance?.LeaveObservatoryImmediately();
            lightPulseEmitter?.CancelPulse();
            stageNumber = Mathf.Clamp(stageNumber, 1, 4);
            activeStageIndex = stageNumber;
            currentZoom = stageNumber;

            // Activate current stage root, deactivate others
            if (stage1SolarSystem != null) stage1SolarSystem.SetActive(stageNumber == 1);
            if (stage2MilkyWay != null) stage2MilkyWay.SetActive(stageNumber == 2);
            if (stage3LocalGroup != null) stage3LocalGroup.SetActive(stageNumber == 3);
            if (stage4CosmicWeb != null) stage4CosmicWeb.SetActive(stageNumber == 4);

            // Default focus and distance for stage
            switch (stageNumber)
            {
                case 1:
                    FocusOnOverview();
                    break;
                case 2:
                    FocusOnMilkyWay();
                    break;
                case 3:
                    FocusOnLocalGroup();
                    break;
                case 4:
                    FocusOnCosmicFilaments();
                    break;
            }

            if (audioController != null)
            {
                audioController.PlaySoftChime();
                audioController.PlayStageNarration(stageNumber);
            }

        }

        public void SetZoomDirect(float zoomVal)
        {
            if (isTourActive) StopTour();
            int newStage = Mathf.RoundToInt(zoomVal);
            if (newStage != activeStageIndex)
            {
                JumpToStage(newStage);
            }
        }

        public void FirePulse()
        {
            if (CelestialMessierCatalog.Instance != null && CelestialMessierCatalog.Instance.isStarryNightActive) return;
            if (lightPulseEmitter != null)
            {
                Vector3 origin = currentTargetPosition;
                double spanKm = TravelTimeCalculator.GetSpanKmFromZoom(activeStageIndex);
                float radius = activeStageIndex switch
                {
                    1 => 90f,
                    2 => 140f,
                    3 => 100f,
                    4 => 200f,
                    _ => 150f
                };
                lightPulseEmitter.FireLightPulse(origin, radius, spanKm);
                if (audioController != null) audioController.PlayLightPulseVoice();
            }
        }

        public void ResetCamera()
        {
            if (CelestialMessierCatalog.Instance != null && CelestialMessierCatalog.Instance.isStarryNightActive)
            {
                CelestialMessierCatalog.Instance.ResetSkyView();
                return;
            }
            targetPitch = 24.0f;
            targetYaw = 0.0f;
            JumpToStage(activeStageIndex);
        }

        public void ToggleTour()
        {
            if (isTourActive) StopTour();
            else StartTour();
        }

        public void StartTour()
        {
            if (isTourActive) return;
            isTourActive = true;
            tourCurrentStage = activeStageIndex;
            if (tourCoroutine != null) StopCoroutine(tourCoroutine);
            tourCoroutine = StartCoroutine(TourSequenceRoutine());
        }

        public void StopTour()
        {
            isTourActive = false;
            if (tourCoroutine != null)
            {
                StopCoroutine(tourCoroutine);
                tourCoroutine = null;
            }
        }

        private IEnumerator TourSequenceRoutine()
        {
            while (isTourActive)
            {
                int stage = tourCurrentStage;
                JumpToStage(stage, true);

                yield return new WaitForSeconds(1.0f);

                if (audioController != null)
                {
                    while (audioController.IsNarrationPlaying)
                    {
                        if (!isTourActive) yield break;
                        yield return null;
                    }
                }
                else
                {
                    yield return new WaitForSeconds(8.0f);
                }

                yield return new WaitForSeconds(2.5f);
                if (!isTourActive) yield break;

                tourCurrentStage = (tourCurrentStage % 4) + 1;
            }
        }

        public void ApplyZoom(float z)
        {
            SetZoomDirect(z);
        }
    }
}
