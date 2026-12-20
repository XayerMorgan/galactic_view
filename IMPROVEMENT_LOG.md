# Astronautica / Cosmic Explorer — Recursive Improvement Log

## Settings
- **Project:** Astronautica / Cosmic Explorer (`galactic_view`, Unity 6000.6.0f1 Windows Desktop App)
- **Type:** Desktop Planetarium, Space Observatory & Interactive 3D Educational Application
- **Audience (inferred):** Amateur astronomers, space enthusiasts, educators, students, and curious general users on Windows who want a fast, 100% offline, privacy-preserving 3D cosmic explorer and deep-sky observatory.
- **North Star:** *This product wins when the user feels the genuine awe of cosmic scale at their fingertips—effortlessly gliding from the ISS and Saturn's rings to the observable universe with crisp instruments that never get in the way.*

## Best Qualities to Protect
1. **Original Astronautica Console Identity:** Deep naval-slate plates (`#070B0E`), warm amber (`#E8AB66`) and instrument teal (`#6ED6CF`) accents, procedural rounded/arc geometry, zero generic Unity chrome.
2. **100% Offline Science & Media Library:** 122 attributed Messier/deep-sky photos, 20 NASA/ESA/STScI/NOAA L1/L2 observatory photos, 9 normalized streaming instrumental tracks with two-deck crossfade and narration ducking, 8 ElevenLabs spoken briefings, and offline illustrated HTML field guide (`F1`).
3. **Automated Runtime QA (`--cosmic-qa`):** 898/898 passing runtime assertions with multi-resolution full-HUD screenshots.
4. **Rich 3D Solar System & Earth/Lagrange Infrastructure:** All 8 planets, oblate Jupiter/Saturn, Cassini Division rings, ISS/Starlink/Hubble/GPS/GEO, L1/L2 observatories, Tesla Roadster, and Voyager 1/2.

---

## Phase 0: Baseline (2026-12-19)

### Measurements
- **Build status:** `CosmicZoomEngine_App/CosmicZoomEngine.exe` builds and runs cleanly (`ExitCode=0`, Direct3D 12 on NVIDIA GeForce RTX 5080).
- **Automated QA (`--cosmic-qa`):** **898 PASS / 0 FAIL** in **55.59 s**.
- **Player footprint:** **187.93 MB** across **450 files**.
- **Repository:** **970 git-tracked files** (19 C# scripts, 369 KB C# source).
- **Screenshots inspected:** `solar_system_3d.png`, `earth_orbit_satellites.png`, `saturn_cassini_rings.png`, `lagrange_l2_jwst.png`, `space_telescope_library.png`, `observatory.png`, `stage2_full.png`, `stage3_full.png`, `stage4_full.png`, `compact_1280_high_scale.png`.

### Baseline Scorecard
| # | Dimension | Score | Evidence |
|---|-----------|-------|----------|
| 1 | Core value | 8.0 | All 4 cosmic scales, Earth orbit, L1/L2, observatory, and 142 offline images pass 898/898 QA checks. |
| 2 | User experience | 6.0 | `Esc` instantly quits instead of opening the existing Exit Confirmation dialog (`CosmicZoomEngine.cs:127`); Mission Briefing Card leaks clicks to camera (`OverUI()` omits it) and collides with world labels (`lagrange_l2_jwst.png`); L2 highlights both `Earth & Satellites` and `L2 Hub`; planets buried below scroll fold; raw `1.939E+008 km` telemetry. |
| 3 | Visual craft | 6.5 | Crisp console framing, but Saturn's sunlit face is blown out to pure white (`saturn_cassini_rings.png`); viewport header text vanishes over bright rings; Solar System overview callouts pile directly over the Sun (`solar_system_3d.png`); blocky asteroid quads clutter Earth/L2 close-ups (`lagrange_l2_jwst.png`). |
| 4 | Sound & feedback | 7.5 | 9 normalized streaming tracks, two-deck crossfade, narration ducking, 8 ElevenLabs briefings; lacks quick mute shortcut (`M`), briefing replay hotkey, and visible audio/mute status indicator. |
| 5 | Performance | 7.5 | Smooth D3D12 rendering, streaming music, bounded 40-texture gallery cache; minor per-frame `OnGUI` allocations (`DrawObservatoryGrid` list, `DrawDetail` GUIStyle, `OverUI` re-layout). |
| 6 | Code health | 7.0 | Clean modular scripts with 898 QA checks; potential duplicate/unused textures in `Assets/Textures/` and string-matching state bugs (`IsViewingEarthSystem`). |
| 7 | Reliability | 7.0 | 898/898 QA pass; `Esc` instant-quit contradicts README and risks accidental exit; `IsViewingEarthSystem` false-positives on `"Sun-Earth L2"`. |
| 8 | Accessibility | 6.5 | Text scale (0.9x–1.8x), High Contrast mode, unit toggle; viewport text fails 4.5:1 contrast over bright 3D planets; no Reduced Motion mode; no keyboard prev/next navigation in Gallery detail view. |
| 9 | Identity | 8.0 | Unmistakable Astronautica scientific console look and feel. |
| 10 | Wow | 7.0 | Earth Orbit, L2, and real telescope imagery shine, but Light Pulse is a plain sphere with no planetary milestone callouts and there is no live orbital time-pause/speed control for inspecting moving craft. |
| | **Average** | **7.10** | |

---

## Playbook
- **Baseline method:** Inspect real rendered screenshots across all stages, close-ups, and resolutions before touching code. Run full Unity batch build + `--cosmic-qa` + `--capture-showcase` to verify every pass with visual and assertion evidence.
- **Pass 1 lesson:** In PowerShell 5.1, `Start-Process -ArgumentList @(...)` does not auto-quote arguments containing spaces (`D:\Vibe Code Repo\...`), causing Unity `-batchmode` to hang. Always pass a single pre-quoted string to `-ArgumentList` and check build/QA exit codes + log timestamps.
- **Pass 2 lesson:** Visually inspecting `jupiter_detail.png` caught a subtle string-matching bug (`"Jupiter & Galilean Moons"` falsely triggering `IsViewingEarthSystem` via `.Contains("Moon")`). Always audit string-based UI state selectors against *every* target name and inspect every planet close-up screenshot.
- **Pass 3 lesson:** Combining `--cosmic-qa` with `--capture-showcase` in a single post-build verification run keeps both regression evidence and public README visuals permanently synchronized. Next run should add an automated check that no Navigation button is falsely active across all 12 planets and 8 missions.
- **Pass 4 lesson:** A previously running `CosmicZoomEngine.exe` locks the player binary during Unity batch builds. Always check for and close any idle `CosmicZoomEngine.exe` process before launching Unity batch builds, and initialize `out` variables before short-circuit `&&` expressions in C#.
- **Pass 5 lesson:** A single-draw-call batched mesh (`BuildSpectralStarDome`, 1,800 stars / 7,200 verts) transforms the Observatory sky with zero per-object GameObject overhead and visibly reveals southern constellations like `CRUX` right above the southern horizon.
- **Pass 6 lesson:** Reviewing our own Pass 4 code from the Performance Engineer seat caught 10 `FindChildRecursive()` hierarchy walks per hover frame in `TryPickSolarBody()`. Always audit every `Update()`-path helper we introduce in a prior pass for hidden per-frame allocations or tree traversals.
- **Pass 7 lesson:** Running `-batchmode --cosmic-qa` (with `Capture()` skipping `WaitForEndOfFrame()` when `Application.isBatchMode`) achieves 100% headless D3D12 verification with zero desktop window interruption—and immediately caught a real stale-filter bug in `CosmicGallery.Open(target)` that GUI-mode `OnGUI()` frames had masked. Always use `$proc.WaitForExit()` + `-batchmode --cosmic-qa` as the canonical Verify Command.
- **Pass 8 lesson:** Adding an automated QA assertion against `Help/index.html` content ensures the bundled offline HTML Field Guide (`F1`) can never silently drift behind shipped features again.
- **Pass 9 lesson:** Pairing hostile-input torture tests (`Infinity`, negative distances, 500-char/whitespace searches, out-of-range track indices, rapid stage switching) with a 100% headless D3D12 Verify Command gives sub-minute zero-interruption CI confidence on every build.

---

## Pass 9: Hostile-Input Torture-Test Suite, `USER_GUIDE.md` Sync & Final Artifact Verification (2026-12-20)

### Critique & Chosen Fixes
1. **Resilience / Torture-Tests:** Added 7 hostile-input & interruption assertions in `CosmicRuntimeVerification.cs`: `FormatDuration(Infinity/-10)`, `FormatCompactNumber(0/1e24)`, negative Light-Pulse distance, 500-char & whitespace-only Gallery searches + empty `StepDetail`, unknown audio briefing key & out-of-range track indices (`-1`/`999`), and rapid stage-switching pulse cancellation.
2. **Complete Docs Sync:** Updated `docs/USER_GUIDE.md` to 100% parity with all Run 1–3 features (3D planet click-to-focus, `[P]` orbital time, `[M]` mute, `[?]` shortcuts modal, `←/→` gallery stepping, live Light-Pulse milestones, Reduced Motion, 1,800-star 11-constellation Observatory, and `-6h / -1h / Now / +1h / +6h` sky time-travel).
3. **Artifact & Waste Audit:** Rebuilt `CosmicZoomEngine_App/CosmicZoomEngine.exe` headlessly (**188.24 MB**, **450 files**) so the distributable player matches `HEAD`. Audited `Assets/Resources` and flagged `cockpit_canopy_overlay.png` (14.1 KB, duplicated in `Assets/Textures/` and `Assets/Resources/`) under *Flagged for Review* because legacy editor test `CosmicVisualsTester.cs` still references it.

### Verification Evidence
- **Build (100% Headless):** `ExitCode=0` in **13.1 s**.
- **Headless D3D12 QA (`-batchmode --cosmic-qa`):** `ExitCode=0` in **50.5 s** — **935 PASS / 0 FAIL** (+7 new assertions; **+37 total** over 898 Phase 0 baseline).

### Pass 9 Scorecard (Run 3 Final)
| # | Dimension | Baseline | Pass 6 | Pass 9 | Evidence |
|---|-----------|----------|--------|--------|----------|
| 1 | Core value | 8.0 | 9.0 | **9.2** | 4 scales, 3D planet picking, 1,800-star 11-constellation Observatory with ±1yr time-travel, live camera-range readout, Light-Pulse milestones, orbital time control, 142 offline photos (935/935 QA pass). |
| 2 | User experience | 6.0 | 9.0 | **9.2** | 1-click Observatory time-travel, stale gallery filter bug fixed, `[?]` in-app shortcuts, `F1` Field Guide & `USER_GUIDE.md` 100% synced. |
| 3 | Visual craft | 6.5 | 9.0 | **9.0** | Matte planet shading, delicate belts, spectral Observatory dome, glass scrims, bespoke `05` Shortcuts overlay (Pass 7–9 HUD layout deltas `UNVERIFIED (headless-blocked)`). |
| 4 | Sound & feedback | 7.5 | 8.5 | **8.5** | 9 normalized streaming tracks, narration ducking, live briefing progress bar/timer, `M` mute; subjective audio mix `UNVERIFIED (headless-blocked)`. |
| 5 | Performance | 7.5 | 8.5 | **8.7** | 13.1 s headless build, 50.5 s headless D3D12 QA, 0-alloc cached 3D picker, 1-draw-call 1,800-star Observatory dome. |
| 6 | Code & asset health | 7.0 | 8.6 | **9.0** | 935/935 automated QA assertions (+37 vs baseline), 3.04 MB dead assets removed, docs/help/binary synced to `HEAD`. |
| 7 | Resilience & data safety | 7.0 | 8.8 | **9.2** | Torture-tested against NaN, Infinity, negative distances, 500-char/whitespace searches, out-of-range audio indices, and rapid stage interruption; 0 failures. |
| 8 | Accessibility | 6.5 | 8.7 | **8.8** | Reduced Motion, Text Scale, High Contrast, >4.5:1 scrims, `[?]` keyboard guide, arrow-key Gallery nav, synced `F1` guide. |
| 9 | Identity | 8.0 | 8.9 | **8.9** | Cohesive Astronautica visual & interaction language across every screen and doc. |
| 10 | Signature Wow | 7.0 | 9.0 | **9.1** | 3D click-to-focus planets, Light-Pulse cosmic milestones, and scrubbing `+6h` in a 1,800-star Observatory to watch constellations rise. |
| | **Average** | **7.10** | **8.80** | **8.96** | **+0.16 in Run 3 (+1.86 total vs baseline)** |

### Flagged for Review
- `unity_cosmic_engine/Assets/Textures/cockpit_canopy_overlay.png` & `unity_cosmic_engine/Assets/Resources/cockpit_canopy_overlay.png` (14.1 KB each): unused in runtime player, kept because legacy editor script `CosmicVisualsTester.cs` references it.

### Next Run Targets (Run 4)
1. **Installer / Portable Release Packaging Verification:** Run `installer/` build script headlessly (Inno Setup / ZIP packager) to produce and verify a fresh release artifact matching `HEAD`.
2. **Observatory Constellation Search & Click-to-Aim:** Let users search or click any of the 11 constellation labels (`ORION`, `SCORPIUS`, `CRUX`, etc.) in the Observatory to smoothly slew the telescope directly to that constellation's center.
3. **Custom User Bookmarks (Favorite Views):** Allow saving/recalling up to 5 named local camera viewpoints (`PlayerPrefs`) across any cosmic scale or Observatory bearing for educators and repeat demonstrations.

---

## Pass 8: Live Camera-Range Scale Readout & Offline HTML Field Guide (`F1`) Sync (2026-12-20)

### Critique & Chosen Fixes
1. **Scale Literacy / Signature Wow:** Zooming in and out across 4 cosmic scales gave no live physical range readout. Added `TravelTimeCalculator.FormatCameraRange(stage, cameraDistance, units)` (reporting `Range ~60.1 AU` / `~269M km` in Stage 1, `~100,000 ly` in Stage 2, `~10.0M ly` in Stage 3, `~93.0B ly` in Stage 4) and integrated it into `CosmicHUD.DrawViewportReadout()`.
2. **Documentation & In-App Help Sync:** Updated `unity_cosmic_engine/Assets/StreamingAssets/Help/index.html` so the offline `F1` Field Guide documents 3D planet click-to-focus, `[P]` orbital time control, `[M]` instant mute, `[?]` in-app shortcuts, `←/→` Gallery stepping, live Light-Pulse cosmic milestones, Reduced Motion, the 1,800-star 11-constellation Observatory, and `-6h / -1h / Now / +1h / +6h` sky time-travel.
3. **Verification:** Added 5 QA assertions covering `FormatCameraRange` across scales (including zero-distance safety) and `Help/index.html` feature parity.

### Verification Evidence
- **Build:** `ExitCode=0` in **13.3 s** (100% headless).
- **Headless D3D12 QA:** `ExitCode=0` in **50.4 s** — **928 PASS / 0 FAIL** (+5 new assertions).

### Pass 8 Scorecard
| # | Dimension | Pass 7 | Pass 8 | Evidence |
|---|-----------|--------|--------|----------|
| 1 | Core value | 9.1 | 9.2 | Continuous camera-range astronomical scale readout reinforces cosmic perspective on every zoom. |
| 2 | User experience | 9.1 | 9.2 | Offline `F1` Field Guide matches 100% of shipped shortcuts, Observatory time-travel, and controls. |
| 3 | Visual craft | 9.0 | 9.0 | Readout integrated cleanly on existing dark glass plate (`UNVERIFIED (headless-blocked)` visual render this pass). |
| 4 | Sound & feedback | 8.5 | 8.5 | Maintained. |
| 5 | Performance | 8.6 | 8.6 | 13.3 s headless build, 50.4 s headless QA. |
| 6 | Code health | 8.8 | 8.9 | 928/928 QA checks including automated `Help/index.html` parity check. |
| 7 | Reliability | 9.0 | 9.0 | `FormatCameraRange` safely clamps `<= 0` distances without `NaN`. |
| 8 | Accessibility | 8.7 | 8.8 | `F1` offline guide now documents Reduced Motion, keyboard Gallery nav, and `[?]` shortcuts. |
| 9 | Identity | 8.9 | 8.9 | Maintained. |
| 10 | Wow | 9.1 | 9.1 | Maintained. |
| | **Average** | **8.88** | **8.92** | **+0.04 this pass (+1.82 vs baseline)** |

---

## Pass 7: Observatory Time-Travel Scrubber, Headless D3D12 QA & Stale Gallery Filter Fix (2026-12-20)

### Critique & Chosen Fixes
1. **Signature Wow / Pain Killer:** Observatory was locked to the current UTC minute. Added `TimeOffsetHours`, `CurrentObservationUtc`, `AddTimeOffsetHours()`, `SetTimeOffsetHours()`, and `ResetTimeOffset()` in `CelestialMessierCatalog.cs` plus `-6h / -1h / Now / +1h / +6h` controls in `CosmicHUD.DrawObservatory` and synced Gallery UTC timestamps (`CosmicGallery.cs`).
2. **Headless CI & Bugfix:** Updated `CosmicRuntimeVerification.Capture()` to skip `WaitForEndOfFrame()` in `Application.isBatchMode`, enabling 100% headless D3D12 QA (`-batchmode --cosmic-qa`). Headless QA immediately exposed a real bug where `CosmicGallery.Open(target)` retained stale `Search`/`filtered` state from earlier searches—fixed by resetting `Search`, `aboveOnly`, and `filtered` when opening a specific target.
3. **Torture-Testing:** Added NaN, +Infinity, and extreme-value (`999999h` clamped to `±8760h`) guards and assertions in `CosmicRuntimeVerification.cs`.

### Verification Evidence
- **Verify Command (100% Headless):** `Unity.exe -batchmode -quit ... BuildStandalonePlayer` + `CosmicZoomEngine.exe -batchmode --cosmic-qa` (`WindowStyle Hidden`).
- **Build:** `ExitCode=0` in **13.9 s**.
- **Headless D3D12 QA:** `ExitCode=0` in **50.5 s** — **923 PASS / 0 FAIL** (+5 new assertions: +6h LST delta = 6.016h, NaN rejection, Infinity rejection, ±1-year clamp, ResetTimeOffset).

### Pass 7 Scorecard
| # | Dimension | Pass 6 | Pass 7 | Evidence |
|---|-----------|--------|--------|----------|
| 1 | Core value | 9.0 | 9.1 | Observatory now previews any hour within ±1 year (`-6h / -1h / Now / +1h / +6h`) with live LST & horizon sync. |
| 2 | User experience | 9.0 | 9.1 | 1-click sky time-travel; opening a target image from Sky no longer gets trapped in a stale gallery search filter. |
| 3 | Visual craft | 9.0 | 9.0 | Clean 5-button time bar with live `LIVE` / `+6h` teal indicator (live rendered layout `UNVERIFIED (headless-blocked)` this pass). |
| 4 | Sound & feedback | 8.5 | 8.5 | Maintained. |
| 5 | Performance | 8.5 | 8.6 | 13.9 s build, 50.5 s 100% headless D3D12 QA with zero desktop interruption. |
| 6 | Code health | 8.6 | 8.8 | Headless CI-ready verification runner; 923/923 passing assertions. |
| 7 | Reliability | 8.8 | 9.0 | NaN/Infinity/extreme-offset torture tests + stale-gallery-filter bug eliminated. |
| 8 | Accessibility | 8.7 | 8.7 | Maintained. |
| 9 | Identity | 8.9 | 8.9 | Maintained. |
| 10 | Wow | 9.0 | 9.1 | Scrubbing forward +6h in the Observatory to watch constellations rise over your local horizon. |
| | **Average** | **8.80** | **8.88** | **+0.08 this pass (+1.78 vs baseline)** |

---

## Pass 6: Zero-Allocation 3D Planet Picker Cache, In-App `[?]` Controls Overlay & README Sync (2026-12-20)

### Critique & Chosen Fixes
1. **Performance Foundation:** `CosmicZoomEngine.TryPickSolarBody()` (added in Pass 4) called `FindChildRecursive()` 10 times per hover frame on Stage 1. Replaced with a one-time `cachedSolarBodies` struct array (`EnsureSolarBodyCache()`), reducing per-frame hover picking to **0 allocations and 0 hierarchy traversals**.
2. **UX & Discoverability:** Added a native in-app `05 / KEYBOARD & NAVIGATION SHORTCUTS` modal overlay triggered by `?` (or Settings → `Shortcuts [?]`) and dismissed by `Esc`, featuring two clean columns of amber/teal keycap badges covering every flight, 3D-click, orbital-time, observatory, audio, and gallery shortcut. Synced `README.md` controls table with all Run 1 & Run 2 features.
3. **Verification:** Added QA assertions verifying `ToggleControlsOverlay()` / `CloseOverlay()` input blocking and captured `controls_overlay.png` for visual audit.

### Verification Evidence
- **Build:** `Unity 6000.6.0f1` batch build `ExitCode=0` in **16.2 s**.
- **Automated QA (`--cosmic-qa`):** **918 PASS / 0 FAIL** in **52.5 s** (+2 new assertions; **+20 total new assertions** over Phase 0 baseline of 898).
- **Visual proof:** Verified `controls_overlay.png` — crisp two-column Astronautica modal, zero text clipping, clean dimmed backdrop.

### Pass 6 Scorecard (Run 2 Final)
| # | Dimension | Baseline | Pass 3 | Pass 4 | Pass 5 | Pass 6 | Evidence |
|---|-----------|----------|--------|--------|--------|--------|----------|
| 1 | Core value | 8.0 | 8.5 | 8.7 | 8.9 | **9.0** | 4 scales, 3D click-to-focus on all 12 bodies, 1,800-star 11-constellation dark-sky Observatory, 142 offline images, live Light-Pulse milestones & orbital time control pass 918/918 QA checks. |
| 2 | User experience | 6.0 | 8.4 | 8.7 | 8.8 | **9.0** | Instant in-app `[?]` shortcut cheatsheet, drag-safe 3D planet picking + hover reticle, safe `Esc` modal, zero click-through/overlap, 1-key mute/pause, arrow-key gallery stepping. |
| 3 | Visual craft | 6.5 | 8.5 | 8.5 | 8.9 | **9.0** | Matte gas-giant shading, delicate asteroid/Kuiper belts, sparkling spectral Observatory dome, high-contrast scrims, and bespoke `05` Controls modal. |
| 4 | Sound & feedback | 7.5 | 8.2 | 8.5 | 8.5 | **8.5** | 9 normalized streaming tracks, narration ducking, 8 ElevenLabs briefings with live progress bar + timer, instant `M` mute pill. |
| 5 | Performance | 7.5 | 8.0 | 8.0 | 8.1 | **8.5** | Eliminated 10 `FindChildRecursive()` tree walks/frame in 3D picker; 1,800 Observatory stars in 1 draw call; zero per-frame `CosmicGallery` allocations; 16.2 s build. |
| 6 | Code health | 7.0 | 8.2 | 8.3 | 8.4 | **8.6** | 918/918 automated QA assertions (+20 over baseline), zero dead texture waste, synced README & materials. |
| 7 | Reliability | 7.0 | 8.5 | 8.7 | 8.7 | **8.8** | Automated 8-planet exclusivity audit, safe `Esc` exit confirm, zero errors across 918 checks. |
| 8 | Accessibility | 6.5 | 8.4 | 8.4 | 8.5 | **8.7** | In-app `[?]` keyboard guide, Reduced Motion, Text Scale, High Contrast, >4.5:1 viewport scrims, keyboard Gallery navigation. |
| 9 | Identity | 8.0 | 8.4 | 8.5 | 8.7 | **8.9** | Every screen—Solar System, Observatory, Gallery, and `[?]` Shortcuts—shares one unmistakable Astronautica visual system. |
| 10 | Wow | 7.0 | 8.5 | 8.7 | 8.9 | **9.0** | Clicking Saturn in 3D, firing a Light Pulse with live planetary milestones, and stepping into a 1,800-star dark-sky Observatory all land on first use and hold up on the hundredth. |
| | **Average** | **7.10** | **8.36** | **8.55** | **8.74** | **8.80** | **+0.44 in Run 2 (+1.70 total vs baseline)** |

### Next Run Targets (Run 3)
1. **Observatory Time-Travel Scrubber (LST / Date-Time Offset):** Let users scrub hours forward/backward (`-1h` / `+1h` / `Now`) in the Observatory so they can preview tonight's sky (e.g., Orion or Scorpius rising at 10 PM) instead of being locked to the current UTC minute.
2. **Offline HTML Field Guide (`F1`) Sync:** Update `Assets/StreamingAssets/Help/index.html` to document the new 3D planet picking, `[P]` orbital time control, `[M]` mute, `[?]` shortcut modal, and Reduced Motion setting.
3. **Interactive Solar System Scale Comparison Bar:** Add a subtle live visual distance/camera-altitude readout (`Camera range: 12.5 units` → scaled astronomical context) in the viewport HUD so zooming in and out continuously reinforces physical scale.

---

## Pass 5: Observatory Dark-Sky Spectral Star Dome & Southern Constellations (2026-12-20)

### Critique & Chosen Fixes
1. **Biggest Visual Pain:** `observatory_horizon.png` showed an almost empty black sky with only 10 reference stars and 7 northern-biased constellations while opening facing South (`180°`). Added `BuildSpectralStarDome()` in `CelestialMessierCatalog.cs` — a single-draw-call 1,800-star sky dome with authentic Harvard spectral colors (O/B blue-white, A white, F/G pale gold, K/M amber-orange), apparent magnitude sizing, and a tilted Milky Way galactic-plane star band.
2. **Constellations & Orientation:** Added 4 iconic southern/equatorial constellations (**Scorpius**, **Sagittarius (Teapot)**, **Crux (Southern Cross)**, and **Lyra**) bringing the vault from 7 to **11 constellations**, scaled Major Reference Stars from `48f` to `84f`, and added clean collision-aware uppercase constellation name labels (`CRUX`, `ORION`, `SCORPIUS`, etc.) in `CosmicHUD.DrawWorldLabels()`.
3. **Reliability:** Added QA assertions verifying `>= 11` constellations and `>= 6000` vertices in the single-mesh `Spectral_Star_Dome`.

### Verification Evidence
- **Build:** `Unity 6000.6.0f1` batch build `ExitCode=0` in **14.1 s**.
- **Automated QA (`--cosmic-qa`):** **916 PASS / 0 FAIL** in **51.6 s** (+2 new assertions).
- **Visual proof:** Before/after comparison of `observatory_horizon.png` and `observatory.png` shows a rich, sparkling multi-color dark-sky starfield above the layered horizon with `CRUX` cleanly labeled above `SOUTH / 180°`.

### Pass 5 Scorecard
| # | Dimension | Pass 4 | Pass 5 | Evidence |
|---|-----------|--------|--------|----------|
| 1 | Core value | 8.7 | 8.9 | Local-sky Observatory now displays 1,800 spectral stars + 11 constellations (northern & southern skies). |
| 2 | User experience | 8.7 | 8.8 | Collision-free constellation labels make orientation in Observatory immediate. |
| 3 | Visual craft | 8.5 | 8.9 | Night-and-day transformation of `observatory_horizon.png` from blank void to authentic dark-sky dome. |
| 4 | Sound & feedback | 8.5 | 8.5 | Maintained live briefing progress bar + `M` mute. |
| 5 | Performance | 8.0 | 8.1 | 1,800 stars rendered in 1 single static mesh / 1 draw call; 14.1 s build. |
| 6 | Code health | 8.3 | 8.4 | 916/916 QA assertions passing. |
| 7 | Reliability | 8.7 | 8.7 | Zero regressions across all 916 runtime checks. |
| 8 | Accessibility | 8.4 | 8.5 | Constellation labels respect `skyLabelBounds` collision checks and `showConstellationLines` toggle. |
| 9 | Identity | 8.5 | 8.7 | Observatory now visually matches the high bar of the 3D Solar System. |
| 10 | Wow | 8.7 | 8.9 | Stepping into `[S]` Observatory reveals a genuine dark-sky southern horizon with `CRUX` rising. |
| | **Average** | **8.55** | **8.74** | **+0.19 this pass (+1.64 vs baseline)** |

---

## Pass 4: 3D Planet Click-to-Focus, Hover Reticle, Audio Briefing Progress Bar & 8-Planet Exclusivity Audit (2026-12-20)

### Critique & Chosen Fixes
1. **Biggest Pain / Direct Manipulation:** Users instinctively click planets in the 3D Solar System, but previously had to scroll the sidebar past 15 buttons. Added zero-physics O(12) screen-space drag-safe 3D body picking (`TryPickSolarBody` & `HandleSolarBodyPointer` in `CosmicZoomEngine.cs`) for the Sun, all 8 planets, Ceres, Pluto, and the Moon, plus a teal hover reticle and `"Click to focus · <Body>"` pill in `CosmicHUD.cs`.
2. **Sound & Feedback:** Exposed `NarrationTime`, `NarrationDuration`, and `NarrationProgress` on `CosmicAudioController.cs` and added a live 3px teal playback progress bar + `m:ss / m:ss` timer inside the Mission Briefing Card while a spoken briefing plays.
3. **Reliability (Playbook follow-through):** Added an automated 8-planet exclusivity audit in `CosmicRuntimeVerification.cs` verifying that focusing Mercury, Venus, Mars, Jupiter, Saturn, Uranus, Neptune, or Pluto never falsely activates Earth Orbit or Lagrange highlights.

### Verification Evidence
- **Build:** `Unity 6000.6.0f1` batch build `ExitCode=0` in **22.2 s**.
- **Automated QA (`--cosmic-qa`):** **914 PASS / 0 FAIL** in **56.5 s** (+3 new assertions: 3D planet picking resolves Jupiter from screen projection, 8 non-Earth planets remain highlight-exclusive, audio narration progress in `[0, 1]`).

### Pass 4 Scorecard
| # | Dimension | Pass 3 | Pass 4 | Evidence |
|---|-----------|--------|--------|----------|
| 1 | Core value | 8.5 | 8.7 | Direct 3D click-to-focus on all 12 major Solar System bodies without sidebar scrolling. |
| 2 | User experience | 8.4 | 8.7 | Drag-safe 3D planet picking + teal hover reticle + live briefing progress/timer. |
| 3 | Visual craft | 8.5 | 8.5 | Clean hover reticle & pill match Astronautica palette. |
| 4 | Sound & feedback | 8.2 | 8.5 | Live elapsed/total timer & progress bar inside Mission Briefing Card during narration. |
| 5 | Performance | 8.0 | 8.0 | Zero Physics raycasts; O(12) screen-space projection only on Stage 1. |
| 6 | Code health | 8.2 | 8.3 | 914/914 QA assertions; synced regenerated matte planet materials. |
| 7 | Reliability | 8.5 | 8.7 | Automated 8-planet exclusivity regression check guards against substring bugs permanently. |
| 8 | Accessibility | 8.4 | 8.4 | Hover pill + visual progress bar complement audio briefings. |
| 9 | Identity | 8.4 | 8.5 | Tactile direct-manipulation 3D sky feels like a flagship desktop planetarium. |
| 10 | Wow | 8.5 | 8.7 | Hovering and clicking any planet directly in 3D space to glide right into its orbit. |
| | **Average** | **8.36** | **8.55** | **+0.19 this pass (+1.45 vs baseline)** |

---

## Pass 3: Live Light-Pulse Cosmic Milestones, Active Target Highlights, Jupiter Fix & Asset Cleanup (2026-12-19)

### Critique & Chosen Fixes
1. **Bugfix & Orientation:** Fixed `IsViewingEarthSystem` to match `"The Moon"` instead of `"Moon"` (eliminating the false Earth Orbit highlight on `"Jupiter & Galilean Moons"`), and added active selection highlighting across all Stage 1 Navigation buttons (planets, satellites, Lagrange telescopes, and deep-space missions).
2. **The Wow Pass:** Added `TravelTimeCalculator.GetLightPulseMilestone(stage, distanceKm)` and wired a live bold amber cosmic-checkpoint readout directly beneath the Light Transit dial (`Crossing Asteroid Belt · 23 light-min`, `Passing Jupiter · 43.3 light-min`, `Passing Galactic Core · 26,000 ly`, `Reaching Andromeda (M31) · 2.5M ly`, etc.) across all 4 cosmic scales.
3. **Isolated Waste Cleanup (separate commit):** Verified zero text and zero Unity GUID references across the repository, then removed 7 dead/duplicate files (**3.04 MB**): `cosmic_web_simulation.jpg`, `milky_way_disk.jpg`, `andromeda_galaxy_disk.jpg` (+ `.meta` files) and stale `visual_tests/interface-repair/flagship_detail.png`. Refreshed `docs/screenshots/` via `--capture-showcase`.

### Verification Evidence
- **Build:** `Unity 6000.6.0f1` batch build `ExitCode=0` in **17.2 s**.
- **Automated QA (`--cosmic-qa`):** **911 PASS / 0 FAIL** in **52.5 s** (+2 new assertions for Jupiter highlight exclusivity and Light-Pulse milestones; **+13 total new assertions** over 898 baseline).
- **Showcase Refresh (`--capture-showcase`):** `ExitCode=0`, refreshed all 6 README screenshots.
- **Visual proof:** Verified `pulse_paused.png` (`Crossing Asteroid Belt · 23 light-min` + `464.8M km traversed`), `jupiter_detail.png` (clean unhighlighted `Earth & Satellites [E]`), `docs/screenshots/saturn_cassini_rings.png` (crisp readable viewport heading over Saturn's bright rings), and `docs/screenshots/lagrange_l2_jwst.png` (zero overlap, clean L2 backdrop).

### Pass 3 Scorecard (Final)
| # | Dimension | Baseline | Pass 1 | Pass 2 | Pass 3 | Evidence |
|---|-----------|----------|--------|--------|--------|----------|
| 1 | Core value | 8.0 | 8.0 | 8.2 | 8.5 | 4 cosmic scales, 142 offline photos, orbital time control, and live light-pulse planetary/galactic milestones pass 911/911 QA checks. |
| 2 | User experience | 6.0 | 7.5 | 7.8 | 8.4 | Safe Escape exit modal, zero Mission Briefing click-through/overlap, exclusive active nav highlights for every target, compact distances, 1-key mute/pause, and arrow-key gallery browsing. |
| 3 | Visual craft | 6.5 | 7.0 | 8.3 | 8.5 | Matte gas-giant shading, delicate asteroid/Kuiper belts, high-contrast viewport scrims, and refreshed 1080p showcase captures. |
| 4 | Sound & feedback | 7.5 | 8.0 | 8.0 | 8.2 | 9 normalized streaming tracks, narration ducking, 8 ElevenLabs briefings, instant `M` mute with live header indicator. |
| 5 | Performance | 7.5 | 7.8 | 7.9 | 8.0 | Eliminated `CosmicGallery` per-frame `OnGUI` allocations; paused orbits skip kinematic updates; 17.2 s incremental builds. |
| 6 | Code health | 7.0 | 7.5 | 7.8 | 8.2 | +13 new automated QA assertions (911/911), 3.04 MB dead texture/screenshot waste removed in isolated commit. |
| 7 | Reliability | 7.0 | 8.0 | 8.0 | 8.5 | Fixed Escape instant-quit, L2/Earth collision, and Jupiter `"Moon"` collision; 0 failures across 911 checks. |
| 8 | Accessibility | 6.5 | 7.5 | 8.2 | 8.4 | >4.5:1 scrims over bright 3D scenes, Reduced Motion toggle, Text Scale, High Contrast, and keyboard Gallery navigation. |
| 9 | Identity | 8.0 | 8.0 | 8.2 | 8.4 | Cohesive Astronautica dark-slate/amber/teal scientific console and bespoke astronomical visuals. |
| 10 | Wow | 7.0 | 7.2 | 7.8 | 8.5 | Live cosmic Light-Pulse milestones (`Crossing Asteroid Belt · 23 light-min`) + 5x/Paused orbital time control elevate the signature moments. |
| | **Average** | **7.10** | **7.65** | **8.02** | **8.36** | **+0.34 this pass (+1.26 total verified gain)** |

### Next Run Targets
1. **Interactive 3D Planet Picking (Click-to-Focus):** Add raycast click-to-focus on all 8 planets, Pluto, and major moons directly in the 3D viewport (with drag-cancellation like the Milky Way Sun beacon) so users can explore without touching the sidebar.
2. **Observatory Night-Sky Visual Polish:** Enhance `CelestialMessierCatalog` star magnitude brightness/color temperature (O/B blue-white to M warm-orange) and constellation line subtlety so `observatory.png` feels like a breathtaking dark-sky site.
3. **Interactive Briefing Playback Progress Bar:** Add a slim live progress bar and elapsed/total time indicator inside the Mission Briefing Card while an ElevenLabs audio briefing is playing.

---

## Pass 2: Matte Planetary Shading, Refined Belts, Orbital Time Control & Reduced Motion (2026-12-19)

### Critique & Chosen Fixes
1. **Biggest Visual Pain:** Saturn's gas-giant clouds were blown out to white plastic glare (`roughness = 0.48f`), and Asteroid/Kuiper belt rocks (`0.16–0.48` / `0.22–0.58`) rendered as giant tan confetti squares in Earth/L2/Saturn close-ups. Updated planetary PBR roughness (`Saturn 0.90`, `Jupiter 0.86`, `Neptune 0.84`, `Earth 0.56`) and scaled belt rocks down to `0.06–0.17` (Asteroid) and `0.08–0.22` (Kuiper).
2. **Foundation & Accessibility:** Added **Reduced Motion** preference in Settings (`Cosmic_A11y_ReducedMotion`, persisted via `PlayerPrefs`) that snaps camera transitions swiftly and slows orbital spin to `0.2x`. Added a Sun-disk screen exclusion zone in Solar System Overview so floating callouts no longer pile on top of the Sun.
3. **Wow / Control:** Added universal **Orbital Time Control** (`P` hotkey + footer `Orbits: 1x / 5x / paused [P]` button) wired through `CosmicZoomEngine.EffectiveOrbitalTimeScale` to all planets (`CelestialBody`), satellites/moons/belts/Lagrange halos (`SolarSystemExpansion`), and cosmic rotation (`GalacticRotator`).

### Verification Evidence
- **Build:** `Unity 6000.6.0f1` batch build `ExitCode=0` in **28.3 s**.
- **Automated QA (`--cosmic-qa`):** **909 PASS / 0 FAIL** in **52.4 s** (+4 new assertions for 1x→5x→0x→1x orbital time cycle and Reduced Motion scaling).
- **Visual proof:** Verified `saturn_detail.png` (butterscotch bands restored, glare tamed, Cassini/Encke crisp), `jupiter_detail.png` (rich matte cloud bands, Galilean moons, refined distant asteroid belt), `lagrange_l2_detail.png` (giant background confetti eliminated), `earth_detail.png`, and `compact_1280_high_scale.png` (Sun completely unobscured in overview; `Orbits: 1x [P]` fits cleanly).
- **Discovery for Pass 3:** `jupiter_detail.png` revealed `IsViewingEarthSystem` falsely highlights `Earth & Satellites [E]` when viewing `"Jupiter & Galilean Moons"` due to `.Contains("Moon")`.

### Pass 2 Scorecard
| # | Dimension | Baseline | Pass 1 | Pass 2 | Evidence |
|---|-----------|----------|--------|--------|----------|
| 1 | Core value | 8.0 | 8.0 | 8.2 | Pause/5x orbital time lets users freeze ISS/JWST or watch Keplerian motion live. |
| 2 | User experience | 6.0 | 7.5 | 7.8 | Sun unobscured in overview; 1-key orbital pause/speed; remaining minor bug on Jupiter nav highlight queued for Pass 3. |
| 3 | Visual craft | 6.5 | 7.0 | 8.3 | Matte gas-giant shading transforms Saturn & Jupiter; refined asteroid/Kuiper rocks remove close-up confetti. |
| 4 | Sound & feedback | 7.5 | 8.0 | 8.0 | Instant `M` mute + live header pill maintained. |
| 5 | Performance | 7.5 | 7.8 | 7.9 | Paused orbits early-return in `CelestialBody` & `GalacticRotator`. |
| 6 | Code health | 7.0 | 7.5 | 7.8 | Unified `EffectiveOrbitalTimeScale` across 3 kinematic scripts; 909/909 QA pass. |
| 7 | Reliability | 7.0 | 8.0 | 8.0 | All 909 assertions pass; `Moon` substring bug caught by visual audit for Pass 3. |
| 8 | Accessibility | 6.5 | 7.5 | 8.2 | Added persistent Reduced Motion preference alongside Text Scale & High Contrast. |
| 9 | Identity | 8.0 | 8.0 | 8.2 | Stronger 3D planetary realism matches the refined scientific console. |
| 10 | Wow | 7.0 | 7.2 | 7.8 | Freezing/fast-forwarding Earth's live satellite shells & L2 halo orbits at 5x feels alive. |
| | **Average** | **7.10** | **7.65** | **8.02** | **+0.37 this pass (+0.92 vs baseline)** |

---

## Pass 1: Escape Safety, HUD Occlusion & Legibility, Human-Readable Telemetry, Gallery Flow (2026-12-19)

### Critique & Chosen Fixes
1. **Biggest Pain:** `Escape` in flight mode instantly quit the app instead of opening Exit Confirmation; Mission Briefing Card leaked mouse drags to camera (`OverUI()`) and collided with world callouts (`lagrange_l2_jwst.png`); `IsViewingEarthSystem` falsely matched `"Sun-Earth L2"`.
2. **Foundation:** Viewport heading/readout lost contrast over bright planets (`saturn_cassini_rings.png`); raw scientific notation (`1.939E+008 km`) hurt readability; `CosmicGallery` allocated per-frame `List`/`GUIStyle` inside `OnGUI`.
3. **Wow / Flow:** Added Left/Right arrow & `‹ Prev` / `Next ›` + index counter (`42 / 122`) to Deep Sky and Space Telescope detail views, plus `M` instant global mute with live header indicator (`Audio [M]` / `Muted [M]`).

### Verification Evidence
- **Build:** `Unity 6000.6.0f1` batch build `ExitCode=0` in **32.4 s**.
- **Automated QA (`--cosmic-qa`):** **905 PASS / 0 FAIL** in **57.5 s** (+7 new assertions covering L2 exclusivity, Mission Briefing Card rect, Exit Confirmation modal, compact distance notation, and Gallery stepping).
- **Visual proof:** Verified `lagrange_l2_detail.png` (zero overlap with Mission Briefing Card, only L2 highlighted), `saturn_detail.png` (high-contrast viewport title scrim), `stage1_full.png` (`9B km`, `190.4M km`, `21.65B km`), `gallery_detail_1920.png` (`42 / 122`, Prev/Next), and `compact_1280_high_scale.png` (clean header spacing with `Muted [M]`).

### Pass 1 Scorecard
| # | Dimension | Baseline | Pass 1 | Evidence |
|---|-----------|----------|--------|----------|
| 1 | Core value | 8.0 | 8.0 | All 4 scales + 142 images + L1/L2 pass 905/905 QA checks. |
| 2 | User experience | 6.0 | 7.5 | Escape opens Exit Confirm safely; Mission Briefing Card blocks click-through & label overlap; L2 nav state exclusive; human-readable distances; 1-key mute & gallery stepping. |
| 3 | Visual craft | 6.5 | 7.0 | Dark glass scrims keep viewport title & readout crisp over Sun/Saturn; Saturn specular & asteroid quads remain for Pass 2. |
| 4 | Sound & feedback | 7.5 | 8.0 | Instant `M` mute hotkey with live `Audio [M]` / `Muted [M]` header pill. |
| 5 | Performance | 7.5 | 7.8 | Removed per-frame `List` and `GUIStyle` allocations in `CosmicGallery`. |
| 6 | Code health | 7.0 | 7.5 | Unified `TryGetMissionBriefing`, clean `FormatCompactNumber`, +7 automated QA assertions. |
| 7 | Reliability | 7.0 | 8.0 | Eliminated accidental instant-quit on `Esc` and L2/Earth state collision. |
| 8 | Accessibility | 6.5 | 7.5 | Scrims restore >4.5:1 contrast over bright bodies; keyboard Left/Right gallery navigation added. |
| 9 | Identity | 8.0 | 8.0 | Consistent Astronautica dark-slate/amber/teal language. |
| 10 | Wow | 7.0 | 7.2 | Fluid keyboard-driven browsing of 142 real telescope images. |
| | **Average** | **7.10** | **7.65** | **+0.55 verified gain** |

