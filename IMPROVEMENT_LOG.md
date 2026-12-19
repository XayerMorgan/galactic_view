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

