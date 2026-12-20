using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CosmicZoom
{
    /// <summary>Opt-in standalone regression run. Captures the real rendered HUD after EndOfFrame.</summary>
    public sealed class CosmicRuntimeVerification : MonoBehaviour
    {
        private readonly List<string> results = new List<string>();
        private int failures;
        private string output;

        private bool showcaseOnly;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            bool qa = Array.IndexOf(args, "--cosmic-qa") >= 0;
            bool showcase = Array.IndexOf(args, "--capture-showcase") >= 0;
            if (!qa && !showcase) return;
            var runner = new GameObject("Runtime verification").AddComponent<CosmicRuntimeVerification>();
            runner.showcaseOnly = showcase && !qa;
        }

        private void Check(bool condition, string message)
        {
            results.Add((condition ? "PASS " : "FAIL ") + message);
            if (!condition) failures++;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            failures++;
            results.Add("ERROR " + condition);
        }

        private IEnumerator Capture(string name)
        {
            if (Application.isBatchMode) yield break;
            yield return new WaitForEndOfFrame();
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), frame.EncodeToPNG());
            Destroy(frame);
        }

        private static bool MusicIsPlaying(CosmicAudioController audio)
        {
            foreach (var source in audio.GetComponents<AudioSource>())
            {
                // Music pause deliberately leaves narration and one-shot UI sounds alone.
                var clip = source.clip;
                if (clip == null) continue;
                bool music = Array.IndexOf(audio.additionalMusic, clip) >= 0
                    || clip == audio.acousticMovement1 || clip == audio.acousticMovement2
                    || clip == audio.acousticMovement3 || clip == audio.soothingAcoustic;
                if (music && source.isPlaying) return true;
            }
            return false;
        }

        private IEnumerator RunShowcaseCaptures()
        {
            output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/screenshots"));
            Directory.CreateDirectory(output);
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSeconds(1.5f);

            var engine = FindAnyObjectByType<CosmicZoomEngine>();
            var hud = CosmicHUD.Instance;
            var audio = FindAnyObjectByType<CosmicAudioController>();
            if (audio != null && !audio.IsAudioMuted) audio.ToggleAudioMute();
            audio?.StopNarration();

            // 1. Full 3D Solar System Overview (all 8 planets, Asteroid & Kuiper Belts, Tesla & Voyager callouts)
            engine.JumpToStage(1);
            engine.FocusOnOverview();
            engine.targetDistance = 165f;
            yield return new WaitForSeconds(1.2f);
            yield return Capture("solar_system_3d");

            // 2. Earth Orbit & Satellites (ISS, Starlink, Hubble, GPS, GEO, Moon + Mission Briefing Card)
            engine.FocusOnEarthOrbit();
            engine.targetDistance = 8.2f;
            yield return new WaitForSeconds(1.2f);
            yield return Capture("earth_orbit_satellites");

            // 3. Jupiter with Great Red Spot ("Eye of Jupiter") & Galilean Moons
            engine.FocusOnJupiter();
            engine.targetDistance = 11.0f;
            yield return new WaitForSeconds(1.2f);
            yield return Capture("jupiter_great_red_spot");

            // 4. Saturn with Oblate Silhouette & Cassini Division Rings
            engine.FocusOnSaturn();
            engine.targetDistance = 12.5f;
            yield return new WaitForSeconds(1.2f);
            yield return Capture("saturn_cassini_rings");

            // 5. Sun-Earth L2 Lagrange Hub (JWST, Roman, Euclid, Gaia + Mission Briefing Card)
            engine.FocusOnLagrangeL2();
            engine.targetDistance = 5.2f;
            yield return new WaitForSeconds(1.2f);
            yield return Capture("lagrange_l2_jwst");

            // 6. Space Telescope Image Library (20 NASA/ESA/STScI/NOAA images)
            hud.OpenObservatoryGallery("All");
            yield return new WaitForSeconds(0.8f);
            yield return Capture("space_telescope_library");

            Application.Quit(0);
        }

        private IEnumerator Start()
        {
            if (showcaseOnly)
            {
                yield return RunShowcaseCaptures();
                yield break;
            }
            Application.logMessageReceived += OnLog;
            Application.runInBackground = true;
            output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../visual_tests/interface-repair"));
            Directory.CreateDirectory(output);
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSeconds(2);
            var engine = FindAnyObjectByType<CosmicZoomEngine>();
            var hud = CosmicHUD.Instance;
            var catalog = CelestialMessierCatalog.Instance;
            var audio = FindAnyObjectByType<CosmicAudioController>();
            Check(File.Exists(CosmicHUD.HelpPath), "The offline field guide is included in the player");
            Check(File.Exists(Path.Combine(Application.streamingAssetsPath, "Help/help.css")), "The offline guide stylesheet is included");
            Check(Application.version == File.ReadAllText(Path.Combine(Application.dataPath, "../VERSION")).Trim(), "The player reports the release version");
            if (audio != null && !audio.IsAudioMuted) audio.ToggleAudioMute();
            Check(audio != null && audio.TrackCount == 9, "Nine soundtrack selections are available");
            Check(audio.currentTrackIndex == 0 && MusicIsPlaying(audio), "The first streamed track starts without being skipped while loading");
            Check(audio.additionalMusic.Length == 5, "Five generated instrumental tracks are assigned");
            foreach (var clip in audio.additionalMusic)
                Check(clip != null && clip.length > 179 && clip.length < 181 && clip.loadType == AudioClipLoadType.Streaming,
                    "Three-minute instrumental streams without loading the entire decoded track: " + (clip != null ? clip.name : "missing"));
            audio.StopNarration();
            bool originalShuffle = audio.ShuffleMusic;
            if (!originalShuffle) audio.ToggleShuffle();
            var heard = new HashSet<int> { audio.currentTrackIndex };
            for (int i = 1; i < audio.TrackCount; i++)
            {
                audio.NextTrack();
                heard.Add(audio.currentTrackIndex);
                Check(audio.AllSourcesMuted, "Skipping while muted keeps both music decks muted");
            }
            Check(heard.Count == audio.TrackCount, "Shuffle visits every track before repeating");
            audio.ToggleMusic();
            yield return new WaitForSeconds(0.2f);
            bool anyPlaying = MusicIsPlaying(audio);
            Check(!anyPlaying, "Music pause stops both decks during a transition");
            if (anyPlaying)
                foreach (var source in audio.GetComponents<AudioSource>())
                    results.Add("AUDIO DIAGNOSTIC " + (source.clip != null ? source.clip.name : "no clip") + " playing=" + source.isPlaying);
            audio.NextTrack();
            yield return null;
            anyPlaying = MusicIsPlaying(audio);
            Check(!anyPlaying, "Skipping while paused stays paused");
            audio.ToggleMusic();
            yield return new WaitForSeconds(0.3f);
            anyPlaying = MusicIsPlaying(audio);
            Check(anyPlaying && audio.AllSourcesMuted, "Music resumes while retaining the global mute");
            if (audio.ShuffleMusic != originalShuffle) audio.ToggleShuffle();
            for (int i = 0; i < audio.additionalMusic.Length; i++)
            {
                audio.CrossfadeToTrack(i);
                yield return new WaitForSeconds(2.8f);
                bool clipPlaying = false;
                foreach (var source in audio.GetComponents<AudioSource>())
                    if (source.clip == audio.additionalMusic[i] && source.isPlaying && source.time > 0.5f) clipPlaying = true;
                Check(audio.currentTrackIndex == i && clipPlaying, "Generated track decodes and advances through playback: " + audio.additionalMusic[i].name);
            }

            var ids = new HashSet<string>();
            int photoCount = 0, referenceStars = 0;
            CelestialObjectData galleryTarget = null;
            foreach (var obj in catalog.Catalog)
            {
                Check(ids.Add(obj.id), "Unique catalog ID: " + obj.id);
                if (obj.objectType == CelestialObjectType.MajorStar) referenceStars++;
                if (!obj.HasImage) continue;
                photoCount++;
                var full = hud.Gallery.ImageFor(obj, false);
                var thumb = hud.Gallery.ImageFor(obj, true);
                Check(full != null && full.width >= 100 && thumb != null && thumb.width >= 100,
                    "Bundled photograph and thumbnail decode: " + obj.id);
                Check(!string.IsNullOrWhiteSpace(obj.imageCredit) && !string.IsNullOrWhiteSpace(obj.imageLicense)
                    && Uri.TryCreate(obj.imageSourceUrl, UriKind.Absolute, out _) && Uri.TryCreate(obj.imageLicenseUrl, UriKind.Absolute, out _),
                    "Image attribution and source are present: " + obj.id);
                if (obj.id == "M42") galleryTarget = obj;
                if (photoCount % 10 == 0) yield return null;
            }
            Check(photoCount == 122 && referenceStars == 10, "Complete 122-image gallery plus ten reference stars");
            for (int n = 1; n <= 110; n++) Check(ids.Contains("M" + n), "Messier entry present: M" + n);
            var positionFixture = CelestialMessierCatalog.CalculateAltAzAtSiderealTime(0, 0, 0, 0);
            Check(Mathf.Abs(positionFixture.altitudeDeg - 90) < 0.01f, "Equatorial transit reaches the zenith");
            positionFixture = CelestialMessierCatalog.CalculateAltAzAtSiderealTime(0, 0, 0, 6);
            Check(Mathf.Abs(positionFixture.altitudeDeg) < 0.01f && Mathf.Abs(positionFixture.azimuthDeg - 270) < 0.01f, "Positive six-hour angle is on the western horizon");
            positionFixture = CelestialMessierCatalog.CalculateAltAzAtSiderealTime(0, 0, 0, 18);
            Check(Mathf.Abs(positionFixture.altitudeDeg) < 0.01f && Mathf.Abs(positionFixture.azimuthDeg - 90) < 0.01f, "Negative six-hour angle is on the eastern horizon");
            positionFixture = CelestialMessierCatalog.CalculateAltAzAtSiderealTime(0, 0, 45, 0);
            Check(Mathf.Abs(positionFixture.altitudeDeg - 45) < 0.01f && Mathf.Abs(positionFixture.azimuthDeg - 180) < 0.01f, "Northern observer sees equatorial transit due south");
            positionFixture = CelestialMessierCatalog.CalculateAltAzAtSiderealTime(0, 20, 90, 6);
            Check(Mathf.Abs(positionFixture.altitudeDeg - 20) < 0.01f && !float.IsNaN(positionFixture.azimuthDeg), "Polar observers receive finite horizon coordinates");
            hud.userScale = 1.15f;
            hud.activeUnitSystem = UnitSystem.Kilometers;
            Check(Math.Abs(TravelTimeCalculator.GetLightTransitSeconds(TravelTimeCalculator.STAGE_2_GALAXY_KM) / (365.25 * 86400) - 100000) < 0.01, "Light travel uses the physical year conversion");
            Check(TravelTimeCalculator.FormatVelocity(0.25, UnitSystem.Kilometers).Contains("0.25"), "Sub-kilometer craft speeds retain their precision");
            foreach (var glow in FindObjectsByType<AtmosphereGlow>())
            {
                var body = glow.GetComponent<Renderer>();
                var shell = glow.transform.Find(glow.name + "_AtmosphereGlow").GetComponent<Renderer>();
                float ratio = shell.bounds.size.magnitude / body.bounds.size.magnitude;
                Check(ratio > 1 && ratio < 1.15f, "Atmosphere fits its imported body: " + ratio.ToString("0.000"));
            }
            GameObject[] roots = { engine.stage1SolarSystem, engine.stage2MilkyWay, engine.stage3LocalGroup, engine.stage4CosmicWeb };
            bool foundShip = false;
            foreach (Transform child in engine.stage1SolarSystem.GetComponentsInChildren<Transform>(true))
                if (child.name.Contains("Flagship") || child.name.Contains("Scout")) foundShip = true;
            Check(!foundShip, "No survey ships remain in the solar-system scene");
            for (int stage = 1; stage <= 4; stage++)
            {
                engine.JumpToStage(stage);
                yield return new WaitForSeconds(1.5f);
                for (int i = 0; i < roots.Length; i++) Check(roots[i].activeSelf == (i == stage - 1), "Stage " + stage + " visibility of root " + (i + 1));
                foreach (var renderer in roots[stage - 1].GetComponentsInChildren<Renderer>())
                    foreach (var material in renderer.sharedMaterials)
                        Check(material != null && material.shader != null && material.shader.isSupported && material.shader.name != "Hidden/InternalErrorShader", "Supported material on " + renderer.name);
                yield return Capture("stage" + stage + "_full");
            }
            engine.JumpToStage(1);
            engine.FocusOnEarth();
            yield return new WaitForSeconds(1.5f);
            Check(engine.currentTargetTransform != null && engine.currentTargetTransform.name == "Earth", "Earth focus resolves a nested FBX body");
            yield return Capture("earth_detail");
            Vector3 rootPosition = engine.transform.position;
            engine.FirePulse();
            yield return new WaitForSeconds(0.5f);
            Check(engine.transform.position == rootPosition, "Pulse never moves the engine root or celestial vault");
            Check(engine.lightPulseEmitter.IsPulseActive, "Pulse starts");
            engine.lightPulseEmitter.TogglePause();
            float progress = engine.lightPulseEmitter.ProgressNormalized;
            yield return new WaitForSeconds(0.3f);
            Check(engine.lightPulseEmitter.IsPaused && Mathf.Approximately(progress, engine.lightPulseEmitter.ProgressNormalized), "Paused pulse holds its progress");
            yield return Capture("pulse_paused");
            engine.JumpToStage(2);
            Check(!engine.lightPulseEmitter.IsPulseActive, "Changing scale cancels the previous pulse");
            engine.FocusOnOrionSpur();
            Check(engine.currentTargetTransform != null && engine.currentTargetTransform.name.Contains("Beacon"), "Solar beacon focuses the actual Orion Spur marker");
            engine.FocusOnMilkyWay();
            yield return new WaitForSeconds(1.5f);
            var sun = engine.SolarBeacon;
            // Independent fixture from the annotated NASA image: marked Sun is at 49.96%, 69.18%.
            Check(sun != null && Mathf.Abs(sun.localPosition.x + .054f) < .02f && Mathf.Abs(sun.localPosition.z + 28.768f) < .03f,
                "Sun beacon coincides with NASA map's Orion Spur circle");
            Vector2 sunScreen = engine.mainCamera.WorldToScreenPoint(sun.position);
            Check(engine.IsSunHit(sunScreen), "The rendered solar beacon is selectable");
            engine.HandleMapPointer(sunScreen, true, true, false, false);
            engine.HandleMapPointer(sunScreen + Vector2.right * 40, false, true, false, false);
            engine.HandleMapPointer(sunScreen, false, false, true, false);
            Check(engine.activeStageIndex == 2, "Dragging away from the Sun and back does not navigate");
            engine.HandleMapPointer(sunScreen, true, true, false, true);
            engine.HandleMapPointer(sunScreen, false, false, true, false);
            Check(engine.activeStageIndex == 2, "A gesture beginning over the console cannot select the Sun");
            hud.OpenGallery();
            engine.HandleMapPointer(sunScreen, true, true, false, false);
            engine.HandleMapPointer(sunScreen, false, false, true, false);
            Check(engine.activeStageIndex == 2, "Gallery prevents Sun click-through");
            hud.CloseOverlay();
            engine.FirePulse();
            engine.HandleMapPointer(sunScreen, true, true, false, false);
            engine.HandleMapPointer(sunScreen, false, false, true, false);
            Check(engine.activeStageIndex == 1 && roots[0].activeSelf && !roots[1].activeSelf && engine.currentTargetName == "Solar System Overview",
                "Clicking our Sun returns to the solar-system overview");
            Check(!engine.lightPulseEmitter.IsPulseActive, "Returning home clears the galactic light pulse");
            engine.JumpToStage(3);
            Check(engine.LocalMilkyWay != null && engine.Andromeda != null && engine.Triangulum != null,
                "Local Group contains all three major spiral galaxies");
            Check(roots[2].GetComponentsInChildren<MeshRenderer>().Length == 3, "Local Group coverage agrees with its three-galaxy description");
            Check(engine.Triangulum.GetComponent<Renderer>().sharedMaterial.mainTexture.name == "triangulum_dss",
                "M33 uses its own full-galaxy telescope photograph");
            engine.FocusOnTriangulum();
            yield return new WaitForSeconds(1.5f);
            Check(engine.currentTargetTransform == engine.Triangulum && Vector3.Distance(engine.currentTargetPosition, engine.Triangulum.position) < .01f,
                "Triangulum focus centers the actual M33 galaxy");
            yield return Capture("triangulum_detail");
            engine.FocusOnLocalGroup();
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            yield return new WaitForSeconds(1.5f);
            Check(hud.TryGetGalaxyLabelBounds(engine.LocalMilkyWay, out _) && hud.TryGetGalaxyLabelBounds(engine.Andromeda, out _)
                && hud.TryGetGalaxyLabelBounds(engine.Triangulum, out _), "All three galaxy labels remain visible at 1280x720");
            yield return Capture("local_group_1280");
            engine.JumpToStage(2);
            yield return new WaitForSeconds(1.5f);
            Check(hud.TryGetGalaxyLabelBounds(engine.SolarBeacon, out Rect sunLabel), "Sun navigation label remains visible at 1280x720");
            Vector2 labelPoint = sunLabel.center * hud.InterfaceScale;
            labelPoint.y = Screen.height - labelPoint.y;
            Check(hud.SunLabelContains(labelPoint), "Sun label hit area follows the responsive layout");
            yield return Capture("milky_way_1280");
            engine.HandleMapPointer(labelPoint, true, true, false, false);
            engine.HandleMapPointer(labelPoint, false, false, true, false);
            Check(engine.activeStageIndex == 1, "Clicking the Sun label returns home at 1280x720");
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            engine.JumpToStage(3);
            engine.FocusOnAndromeda();
            Check(engine.currentTargetTransform != null && engine.currentTargetTransform.name.Contains("Andromeda"), "Andromeda focus tracks the actual galaxy");
            hud.ToggleStarryNight();
            yield return new WaitForSeconds(1.6f);
            Check(catalog.isStarryNightActive && catalog.vault3DRoot.activeSelf, "Observatory enters with an active celestial vault");
            foreach (var root in roots) Check(!root.activeSelf, "Observatory isolates sky from " + root.name);
            Check(Camera.main.transform.position.sqrMagnitude < 0.01f, "Sky camera is centered on celestial coordinates");
            Check(Mathf.Approximately(catalog.ViewFieldOfView, 75) && Mathf.Approximately(catalog.ViewAltitude, 12), "Observatory opens with the wide horizon overview");
            var ground = catalog.vault3DRoot.transform.Find("Observer_Horizon_Ring").GetComponent<Renderer>();
            Check(ground != null && ground.sharedMaterial.shader.name == "Cosmic/ObserverHorizon" && ground.sharedMaterial.shader.isSupported, "Ground has a supported depth-occluding horizon shader");
            foreach (var obj in catalog.Catalog)
            {
                var position = catalog.CalculateAltAz(obj.raHours, obj.decDegrees);
                Check(Vector3.Angle(obj.GetUnitSpherePosition(), catalog.HorizonDirection(position.azimuthDeg, position.altitudeDeg)) < 0.1f, "Horizon coordinates agree with equatorial coordinates: " + obj.id);
            }
            for (int azimuth = 0; azimuth < 360; azimuth += 90)
            {
                catalog.LookToward(azimuth);
                Check(Vector3.Angle(Camera.main.transform.forward, catalog.HorizonDirection(azimuth, 12)) < 0.1f && Mathf.Abs(Vector3.Dot(Camera.main.transform.right, catalog.GetObserverZenithUnitVector())) < 0.001f, "Cardinal view stays level at " + azimuth + " degrees");
            }
            catalog.ZoomView(-500);
            Check(Mathf.Approximately(catalog.ViewFieldOfView, 10), "Telescope zoom has a usable lower limit");
            catalog.ZoomView(500);
            Check(Mathf.Approximately(catalog.ViewFieldOfView, 90), "Telescope zoom has a usable wide-angle limit");
            catalog.LookToward(75, 100);
            Check(catalog.ViewAltitude < 90, "Looking up never crosses the zenith or flips the camera");
            engine.ResetCamera();
            Check(catalog.isStarryNightActive && Mathf.Approximately(catalog.ViewAzimuth, 180) && Mathf.Approximately(catalog.ViewFieldOfView, 75), "Reset restores the horizon without leaving the observatory");
            yield return Capture("observatory_horizon");
            foreach (var obj in catalog.Catalog)
            {
                var position = catalog.CalculateAltAz(obj.raHours, obj.decDegrees);
                if (position.altitudeDeg < 10 || position.altitudeDeg > 75) continue;
                catalog.LockTelescopeOnTarget(obj);
                yield return new WaitForSeconds(1.4f);
                Check(Vector3.Angle(Camera.main.transform.forward, obj.GetUnitSpherePosition()) < 0.1f, "Target aiming centers an above-horizon catalog object");
                yield return Capture("observatory_target");
                break;
            }
            catalog.ResetSkyView();
            catalog.showConstellationLines = false;
            catalog.showMessierMarkers = false;
            catalog.showLocalHorizonPlane = false;
            yield return null;
            Check(!catalog.vault3DRoot.transform.Find("Constellations").gameObject.activeSelf && !catalog.vault3DRoot.transform.Find("Messier_Nodes").gameObject.activeSelf && !catalog.vault3DRoot.transform.Find("Observer_Horizon_Ring").gameObject.activeSelf, "Sky filters change rendered objects");
            catalog.showConstellationLines = catalog.showMessierMarkers = catalog.showLocalHorizonPlane = true;
            yield return Capture("observatory");
            hud.OpenGallery();
            Check(hud.BlocksSceneInput && hud.Gallery.Filter(catalog) == 122, "Gallery opens with all images and captures scene input");
            hud.Gallery.Search = "M 31";
            Check(hud.Gallery.Filter(catalog) == 1, "Messier search accepts a spaced identifier");
            hud.Gallery.Search = "NGC 224";
            Check(hud.Gallery.Filter(catalog) == 1, "NGC search accepts a spaced identifier without catalog padding");
            hud.Gallery.Search = "no-such-object";
            Check(hud.Gallery.Filter(catalog) == 0, "Unknown search returns an empty result");
            yield return Capture("gallery_empty");
            hud.Gallery.Search = "Swan Nebula";
            Check(hud.Gallery.Filter(catalog) == 1, "Alternate common names are searchable");
            hud.Gallery.Search = "";
            yield return Capture("gallery_1920");
            hud.OpenGallery(galleryTarget);
            yield return Capture("gallery_detail_1920");
            Check(hud.CloseOverlay() && !hud.Gallery.IsOpen && catalog.isStarryNightActive, "Escape closes the gallery and preserves the sky session");
            hud.ToggleStarryNight();
            yield return new WaitForSeconds(1.5f);
            Check(!catalog.isStarryNightActive && roots[2].activeSelf && Mathf.Approximately(Camera.main.fieldOfView, 45), "Observatory returns to the previous sector and lens");
            hud.ToggleStarryNight();
            engine.JumpToStage(1);
            yield return null;
            Check(!catalog.isStarryNightActive && !catalog.vault3DRoot.activeSelf && roots[0].activeSelf, "Sector jump cancels an in-progress telescope slew");
            engine.FocusOnSun();
            yield return new WaitForSeconds(1.4f);
            Check(engine.currentTargetTransform != null && engine.currentTargetTransform.name.Contains("Sun_Photosphere"), "Sun focus resolves the nested FBX body");
            yield return Capture("sun_detail");
            engine.FocusOnSaturn();
            yield return new WaitForSeconds(1.4f);
            Check(engine.currentTargetTransform != null && engine.currentTargetTransform.name == "Saturn", "Saturn focus resolves the body rather than an orbit or ring");
            yield return Capture("saturn_detail");
            engine.FocusOnJupiter();
            yield return new WaitForSeconds(1.4f);
            Check(engine.currentTargetTransform != null && engine.currentTargetTransform.name == "Jupiter", "Jupiter focus resolves the body rather than an orbit");
            Check(!engine.IsViewingEarthSystem && !engine.IsViewingLagrangeSystem, "Jupiter & Galilean Moons does not falsely highlight Earth Orbit");
            string milestoneEarth = TravelTimeCalculator.GetLightPulseMilestone(1, TravelTimeCalculator.AU_KM * 1.1);
            string milestoneGalactic = TravelTimeCalculator.GetLightPulseMilestone(2, TravelTimeCalculator.LY_KM * 30000);
            Check(milestoneEarth.Contains("Earth") && milestoneGalactic.Contains("Galactic Core"), "Light-pulse milestones report accurate cosmic checkpoints");
            yield return Capture("jupiter_detail");

            // Pass 1 assertions: L2 state exclusivity, mission briefing rect, exit confirm modal, human-readable distances, gallery stepping
            engine.FocusOnLagrangeL2();
            yield return new WaitForSeconds(0.6f);
            Check(engine.IsViewingLagrangeSystem && !engine.IsViewingEarthSystem, "L2 Lagrange focus does not falsely highlight Earth Orbit");
            Check(hud.ActiveMissionBriefingRect.width >= 280f, "Mission Briefing Card rect is computed and registered for occlusion");
            yield return Capture("lagrange_l2_detail");
            hud.OpenExitConfirm();
            Check(hud.IsExitConfirmOpen && hud.BlocksSceneInput, "Exit confirmation opens cleanly and blocks scene input");
            Check(hud.CloseOverlay() && !hud.IsExitConfirmOpen, "CloseOverlay dismisses exit confirmation");
            string humanDist = TravelTimeCalculator.FormatRawDistance(1.939e8, UnitSystem.Kilometers);
            Check(humanDist.Contains("M km") && !humanDist.Contains("E+"), "Large distances use human-readable compact notation: " + humanDist);
            hud.OpenGallery(galleryTarget);
            var firstDetail = hud.Gallery.Selected;
            Check(hud.Gallery.StepDetail(1, catalog) && hud.Gallery.Selected != firstDetail, "Gallery detail view steps forward to next object");
            Check(hud.Gallery.StepDetail(-1, catalog) && hud.Gallery.Selected == firstDetail, "Gallery detail view steps back to original object");
            hud.CloseOverlay();

            // Pass 2 assertions: Orbital time control (1x -> 5x -> paused -> 1x) & Reduced Motion
            float origTimeScale = engine.orbitalTimeScale;
            bool origReduced = engine.reducedMotion;
            engine.SetOrbitalTimeScale(1f);
            engine.CycleOrbitalTimeScale();
            Check(Mathf.Approximately(engine.orbitalTimeScale, 5f), "Orbital time cycle advances from 1x to 5x");
            engine.CycleOrbitalTimeScale();
            Check(Mathf.Approximately(engine.orbitalTimeScale, 0f) && Mathf.Approximately(CosmicZoomEngine.EffectiveOrbitalTimeScale, 0f), "Orbital time cycle pauses all orbital motion");
            engine.CycleOrbitalTimeScale();
            Check(Mathf.Approximately(engine.orbitalTimeScale, 1f), "Orbital time cycle resumes to 1x");
            engine.SetReducedMotion(true);
            Check(engine.reducedMotion && CosmicZoomEngine.EffectiveOrbitalTimeScale < 0.25f, "Reduced motion gently slows orbital animation");
            engine.SetReducedMotion(origReduced);
            engine.SetOrbitalTimeScale(origTimeScale);

            // Pass 4 assertions: 3D planet picking & comprehensive nav highlight exclusivity across all outer/inner planets
            engine.JumpToStage(1);
            engine.FocusOnOverview();
            yield return new WaitForSeconds(0.4f);
            Transform jupTr = engine.stage1SolarSystem != null ? engine.stage1SolarSystem.transform.Find("solar_system_bodies/Jupiter") : null;
            if (jupTr == null)
            {
                engine.FocusOnJupiter();
                jupTr = engine.currentTargetTransform;
                engine.FocusOnOverview();
                yield return new WaitForSeconds(0.4f);
            }
            if (jupTr != null && Camera.main != null)
            {
                Vector3 jsp = Camera.main.WorldToScreenPoint(jupTr.position);
                string pickedName = null;
                System.Action pickedAct = null;
                bool picked = jsp.z > 0 && engine.TryPickSolarBody(new Vector2(jsp.x, jsp.y), out pickedName, out pickedAct, out _);
                Check(picked && pickedAct != null && !string.IsNullOrEmpty(pickedName) && pickedName.Contains("Jupiter"), "3D planet picker resolves Jupiter from screen projection");
            }
            System.Action[] nonEarthPlanets = { engine.FocusOnMercury, engine.FocusOnVenus, engine.FocusOnMars, engine.FocusOnJupiter, engine.FocusOnSaturn, engine.FocusOnUranus, engine.FocusOnNeptune, engine.FocusOnPluto };
            bool allExclusive = true;
            foreach (var focusAct in nonEarthPlanets)
            {
                focusAct();
                if (engine.IsViewingEarthSystem || engine.IsViewingLagrangeSystem) allExclusive = false;
            }
            Check(allExclusive, "None of the 8 non-Earth planets falsely activate Earth Orbit or Lagrange highlights");
            Check(audio.NarrationProgress >= 0f && audio.NarrationProgress <= 1f, "Audio narration progress stays within [0, 1]");

            // Pass 5 assertions: Spectral dark-sky star dome & 11-constellation Observatory vault
            Check(catalog.Constellations.Count >= 11, "Observatory vault includes 11+ constellations including southern anchors: " + catalog.Constellations.Count);
            Transform starDome = catalog.vault3DRoot != null ? catalog.vault3DRoot.transform.Find("Spectral_Star_Dome") : null;
            MeshFilter domeMf = starDome != null ? starDome.GetComponent<MeshFilter>() : null;
            Check(domeMf != null && domeMf.sharedMesh != null && domeMf.sharedMesh.vertexCount >= 6000, "Spectral dark-sky star dome batches 1,500+ stars in a single mesh");

            // Pass 6 assertions: In-app [?] Keyboard & Controls overlay opens, blocks scene input, and closes cleanly
            hud.ToggleControlsOverlay();
            Check(hud.IsControlsOverlayOpen && hud.BlocksSceneInput, "In-app [?] Controls overlay opens and blocks scene input");
            yield return Capture("controls_overlay");
            Check(hud.CloseOverlay() && !hud.IsControlsOverlayOpen, "CloseOverlay dismisses in-app [?] Controls overlay");

            // Pass 7 assertions: Observatory time-travel scrubber & hostile input torture tests
            double lstNow = catalog.GetLocalSiderealTimeHours();
            catalog.AddTimeOffsetHours(6.0);
            double lstPlus6 = catalog.GetLocalSiderealTimeHours();
            double deltaLst = (lstPlus6 - lstNow + 24.0) % 24.0;
            Check(Math.Abs(deltaLst - 6.0164) < 0.05, "Observatory +6h time offset advances LST by ~6.016 sidereal hours: " + deltaLst.ToString("0.000"));
            catalog.SetTimeOffsetHours(double.NaN);
            Check(!double.IsNaN(catalog.TimeOffsetHours), "Time offset rejects NaN input safely");
            catalog.SetTimeOffsetHours(double.PositiveInfinity);
            Check(!double.IsInfinity(catalog.TimeOffsetHours), "Time offset rejects Infinity input safely");
            catalog.SetTimeOffsetHours(999999.0);
            Check(catalog.TimeOffsetHours <= 8760.0, "Time offset clamps extreme values to +/-1 year");
            catalog.ResetTimeOffset();
            Check(Math.Abs(catalog.TimeOffsetHours) < 0.0001, "ResetTimeOffset restores live UTC observation");

            // Pass 8 assertions: Camera range readout across all 4 scales & offline HTML Field Guide sync
            Check(TravelTimeCalculator.FormatCameraRange(1, 225f, UnitSystem.Kilometers).Contains("AU"), "Stage 1 camera range reports AU at overview distance");
            Check(TravelTimeCalculator.FormatCameraRange(1, 0f, UnitSystem.Kilometers).Contains("km"), "Camera range handles zero distance safely without NaN");
            Check(TravelTimeCalculator.FormatCameraRange(2, 235f, UnitSystem.Kilometers).Contains("ly"), "Stage 2 camera range reports light-years");
            Check(TravelTimeCalculator.FormatCameraRange(4, 240f, UnitSystem.Kilometers).Contains("B ly"), "Stage 4 camera range reports billion light-years");
            string helpHtml = File.ReadAllText(CosmicHUD.HelpPath);
            Check(helpHtml.Contains("Reduced motion") && helpHtml.Contains("orbital time speed") && helpHtml.Contains("time-travel"), "Offline HTML Field Guide documents Pass 1-7 features");

            // Pass 9 torture-tests: hostile inputs, rapid state transitions, empty/huge gallery searches, invalid audio keys
            Check(TravelTimeCalculator.FormatDuration(double.PositiveInfinity) == "N/A" && TravelTimeCalculator.FormatDuration(-10) == "N/A", "FormatDuration handles Infinity and negative values safely");
            Check(!TravelTimeCalculator.FormatCompactNumber(1e24).Contains("NaN") && TravelTimeCalculator.FormatCompactNumber(0) == "0", "FormatCompactNumber handles zero and extreme magnitudes safely");
            Check(!string.IsNullOrEmpty(TravelTimeCalculator.GetLightPulseMilestone(1, -50)), "Light-pulse milestone handles negative distance safely");
            hud.OpenGallery();
            hud.Gallery.Search = new string('Z', 500);
            Check(hud.Gallery.Filter(catalog) == 0 && !hud.Gallery.StepDetail(1, catalog), "Gallery handles 500-char non-matching search and empty StepDetail safely");
            hud.Gallery.Search = "   ";
            Check(hud.Gallery.Filter(catalog) == 122, "Gallery treats whitespace-only search as unfiltered");
            hud.Gallery.Search = "";
            hud.CloseOverlay();
            audio.PlayBriefing("nonexistent_mission_key", force: true);
            int beforeTrack = audio.currentTrackIndex;
            audio.CrossfadeToTrack(-1);
            audio.CrossfadeToTrack(999);
            Check(audio.currentTrackIndex == beforeTrack, "Audio controller ignores out-of-range track indices and unknown briefing keys");
            for (int s = 1; s <= 4; s++) { engine.JumpToStage(s); engine.FirePulse(); }
            engine.JumpToStage(1);
            Check(!engine.lightPulseEmitter.IsPulseActive, "Rapid stage switching cancels in-flight light pulses cleanly");

            engine.JumpToStage(1);
            hud.SelectInstrument(1);
            hud.activeUnitSystem = UnitSystem.Dual;
            yield return new WaitForSeconds(1.5f);
            yield return Capture("benchmarks_dual");
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            hud.userScale = 1.8f;
            yield return new WaitForSeconds(1);
            yield return Capture("compact_1280_high_scale");
            hud.ToggleStarryNight();
            yield return new WaitForSeconds(0.2f);
            yield return Capture("observatory_1280");
            hud.OpenGallery();
            yield return Capture("gallery_1280");
            hud.OpenGallery(galleryTarget);
            yield return Capture("gallery_detail_1280");
            hud.CloseOverlay();
            hud.ToggleStarryNight();
            yield return new WaitForSeconds(1.5f);
            hud.CycleHUDMode();
            Check(hud.currentHUDMode == CosmicHUD.HUDViewMode.Minimal, "Full to minimal mode");
            yield return Capture("minimal_1280");
            hud.CycleHUDMode();
            yield return Capture("cinematic_1280");
            hud.CycleHUDMode();
            Check(hud.currentHUDMode == CosmicHUD.HUDViewMode.Full, "HUD cycle restores full mode");
            hud.isLeftPanelCollapsed = hud.isRightPanelCollapsed = true;
            yield return Capture("collapsed_1280");
            hud.isLeftPanelCollapsed = hud.isRightPanelCollapsed = false;
            Screen.SetResolution(2560, 1080, FullScreenMode.Windowed);
            hud.userScale = 1.15f;
            hud.SelectInstrument(0);
            yield return new WaitForSeconds(1);
            yield return Capture("ultrawide_2560");
            results.Add("Failures: " + failures);
            File.WriteAllLines(Path.Combine(output, "verification.txt"), results);
            Application.logMessageReceived -= OnLog;
            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
