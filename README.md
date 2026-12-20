# Astronautica / Cosmic Explorer

> **Open-Source Public-Service Desktop Planetarium & Space Observatory** — MIT-licensed, 100% offline-ready, privacy-preserving Windows application.

A native Windows Unity 6 application for exploring four cosmic scales—from **Earth Orbit & Lagrange Point Space Telescopes** to the **full Solar System**, **Milky Way**, **Local Group**, and **Cosmic Web**—complete with spoken audio briefings, live offline mission tracking, a 122-object Messier/deep-sky gallery, and a 20-image NASA/ESA Space Telescope library.

**[Download the Windows installer or portable ZIP](https://github.com/XayerMorgan/galactic_view/releases/latest)** · **[Offline Field Guide](unity_cosmic_engine/Assets/StreamingAssets/Help/index.html)** · **[User guide](docs/USER_GUIDE.md)** · **[Build from source](docs/BUILDING.md)**

Windows 10 (21H1+) / 11, x64, with DirectX 11-capable graphics. All **122 deep-sky photographs**, **20 NASA/ESA/STScI/NOAA space telescope images**, **8 ElevenLabs spoken mission briefings**, **nine-track soundtrack**, and the **illustrated offline Help guide (`F1`)** are bundled for offline use. The installer works per-user without administrator access and includes Start menu shortcuts and an uninstaller.

Original code and documentation are **MIT licensed**; [third-party notices](THIRD_PARTY_NOTICES.md) cover telescope imagery, catalog data, planetary maps, generated audio, artwork and Unity separately.

## Quick Start for Your Collection

1. **Install or Extract:** Download the latest release installer (`Astronautica-*-Setup.exe`) or portable ZIP from [GitHub Releases](https://github.com/XayerMorgan/galactic_view/releases/latest), or build locally from source.
2. **Launch:** Run **Astronautica** from the Start menu, double-click `CosmicZoomEngine.lnk`, or run `START_COSMIC_ZOOM.bat`.
3. **Prefer starting at Earth Orbit?** Open **Settings (`03 PREFERENCES`) → `Start view: Earth orbit`** to launch directly into Earth, the ISS, Starlink, Hubble, GPS, and the Geostationary Belt.
4. **Offline Help Anytime:** Press **`F1`** (or **Settings → Help & field guide**) to open the full offline field guide in your browser.

![Astronautica 3D Solar System — All 8 Planets, Asteroid & Kuiper Belts, Halley's Comet, Tesla Roadster, L2 Telescopes & Voyager](docs/screenshots/solar_system_3d.png)

### Visual Highlights

| Earth Orbit: ISS, Starlink, Hubble, GPS & GEO | Saturn: Oblate Silhouette & Cassini Division Rings |
| :---: | :---: |
| ![Earth Orbit & Satellites](docs/screenshots/earth_orbit_satellites.png) | ![Saturn & Cassini Division Rings](docs/screenshots/saturn_cassini_rings.png) |

| Sun–Earth L2 Lagrange Hub (JWST, Roman, Euclid, Gaia) | Offline Space Telescope Image Library (NASA / ESA) |
| :---: | :---: |
| ![Sun-Earth L2 Lagrange Hub](docs/screenshots/lagrange_l2_jwst.png) | ![Space Telescope Library](docs/screenshots/space_telescope_library.png) |

## Run

Install the release and launch **Astronautica** from the Start menu, or extract the complete portable ZIP and run `CosmicZoomEngine.exe`. Press **F1** or choose **Settings → Help & field guide** for the offline illustrated guide. No Unity editor is required to run a release.

Double-click `START_COSMIC_ZOOM.bat` (or `RUN_APP.bat`). The launcher opens `CosmicZoomEngine_App/CosmicZoomEngine.exe`. The build is local and is not committed to Git.

This repository currently contains a **Unity desktop app**, not the browser/WebGL app described in earlier revisions of this README. There is no `index.html` to serve.

## Explore

| Control | Action |
| --- | --- |
| 1–4 / navigation sectors | Select Solar System, Milky Way, Local Group, or Cosmic Web |
| **E** / **I** | Jump to **Earth Orbit & Satellites** (ISS, Starlink, Hubble, GPS, GEO, Moon) / lock onto **ISS** |
| **L** / **J** | Jump to **Sun–Earth L2 Lagrange Hub** / lock onto **James Webb Space Telescope (JWST)** |
| **X** / **V** | Track **SpaceX Tesla Roadster ("Starman")** / **Voyager 1** in interstellar space |
| Left or right drag in the viewport | Orbit a target; look around in the observatory |
| Click any 3D planet / body | Directly focus Sun, Mercury–Neptune, Pluto, Ceres, or Moon in 3D |
| Mouse wheel in the viewport | Inspect closer/farther; adjust telescope field of view |
| Arrow keys | Orbit / look around (or step Prev/Next inside Gallery detail view) |
| Target buttons in Navigation | Track any planet, belt, satellite, Lagrange telescope, or deep-space probe |
| **P** | Cycle orbital time speed (`1x` → `5x` → `Paused`) |
| **M** | Instant global audio mute / unmute |
| **?** | Open / close the in-app Keyboard & Navigation Shortcuts overlay |
| R | Reset the current sector, or restore the sky horizon overview |
| Space | Emit / restart an illustrative light pulse with live cosmic milestones |
| T | Start / stop the narrated tour |
| S | Enter / leave the local-sky observatory |
| G / Gallery | Open the offline **Deep Sky Gallery** & **Space Telescopes (L1/L2)** image library |
| F1 / Settings → Help & field guide | Open the offline illustrated field guide in your browser |
| H | Cycle full, quiet, and cinematic (hidden) HUD views |
| U | Cycle metric (km), miles, and dual units |
| Escape | Close overlays, return from observatory, or open Exit confirmation |

Settings contains text scale, contrast, units, narration, and a nine-track music player with pause, next, shuffle, volume, and global mute. Five new three-minute space instrumentals join the original four acoustic tracks. The new suite is normalized to approximately -20 LUFS with protected peaks; music streams from disk, crossfades between tracks, and ducks beneath narration. Side instruments can collapse. Both docks scroll when their contents exceed the available height. Scrolling or dragging a dock does not move the camera.

The Sky tab lets you browse without entering the observatory. **Observatory [S]** opens a wide southern horizon with a layered landscape, atmospheric rim and compass directions. Drag or use arrow keys to look around; the camera stays level with the local horizon. Use cardinal-direction buttons, zoom controls, or **Horizon overview [R]** to reorient. Selecting an above-horizon catalog row aims immediately. The catalog can show above-horizon targets or all targets; below-horizon targets remain available for information. Pick an observer preset for altitude/azimuth at the current UTC time. The ground occludes objects below the horizon. Constellations, horizon, object markers, and star labels can be toggled independently.

## What the visualization represents

**Gallery:** all 110 Messier objects and 12 selected deep-sky highlights, each with a locally bundled telescope photograph, thumbnail, credit, original source and usage link. Search by name, Messier/NGC identifier, constellation or type; filter to Messier, highlights, or objects above the horizon. Open an image for its altitude/azimuth and **Locate in the sky**. Altitude is measured from the horizon, azimuth clockwise from north. Observer presets and custom latitude/longitude are available under **Sky → Change observer location**; north/east coordinates are positive. Positions update for the current UTC time using approximate J2000 coordinates without precession or refraction; they are suitable for orientation, not precision telescope guidance.

The highlights are the North America, Helix, Carina, Western Veil, Bubble, Rosette and Tarantula nebulae, NGC 2392, 47 Tucanae, Omega Centauri, Centaurus A and NGC 869 in the Double Cluster. Telescope photographs can show a detail or surrounding field. M102 uses the traditional, historically disputed NGC 5866 identification. The image collection is separate from the schematic 3D Local Group.

- **Solar system (all 8 planets + belts + missions):** Sun, Mercury, Venus (retrograde spin), Earth (+ Moon), Mars (with polar caps), Main Asteroid Belt (1,600 3D rocky asteroids + Ceres), oblate Jupiter (with its authentic 2K equirectangular Great Red Spot / "Eye of Jupiter" + Galilean moons Io, Europa, Ganymede, Callisto), oblate Saturn (with its own pale golden-butterscotch bands, Titan, and radial alpha rings featuring the Cassini Division and Encke Gap), Uranus (`97.8°` axial tilt + vertical ring), Neptune (deep cobalt bands + Great Dark Spot), Kuiper Belt (1,400 icy objects + inclined Pluto), and Halley's Comet with a sun-pointing ion tail.
- **Earth Orbit (`[E]`):** Live orbital shell around Earth featuring the **International Space Station (ISS, 408 km, 51.6°)**, **SpaceX Starlink** inclined LEO shells & satellite train, **Hubble Space Telescope**, polar weather satellites, **GPS MEO constellation (20,200 km)**, **Geostationary Belt (35,786 km)**, and **The Moon**.
- **Sun–Earth Lagrange Observatories (`[L]`, `[J]`):** Halo-orbiting 3D models at **L2** (**James Webb Space Telescope**, **Nancy Grace Roman**, **ESA Euclid**, **ESA Gaia**) and **L1** (**SOHO & DSCOVR**), each paired with a spoken ElevenLabs mission briefing, discussion card, offline science image library (20 NASA/ESA/STScI/NOAA images), and external links to official mission archives.
- **Deep-Space Landmarks (`[X]`, `[V]`):** **SpaceX Tesla Roadster ("Starman")** on its real heliocentric elliptical orbit (`0.99–1.66 AU`, 557-day period from Feb 6, 2018) and **Voyager 1 & Voyager 2** on their northern/southern interstellar escape trajectories beyond the heliopause, with live offline distance & light-hour calculations and spoken audio briefings.
- **Milky Way:** NASA/JPL’s annotated artist map with our Sun anchored to the Orion Spur, between Sagittarius and Perseus, about 26,000 light-years from the center. Click the gold Sun beacon or its label to return to the solar system. The transit benchmark is 100,000 light-years.
- **Local group:** the three major spirals—Milky Way, Andromeda (M31) and Triangulum (M33)—with labels and focus controls. M33 uses its own ESO/Digitized Sky Survey 2 image. **Dwarf galaxies are not modeled**; sizes, spacing and orientations are schematic. The 10-million-light-year transit benchmark is independent of the diagram.
- **Cosmic web:** an illustrative textured filament disk and transparent particle-horizon boundary; a 93-billion-light-year benchmark span.
- **Observatory:** a curated celestial catalog, constellation lines, and local horizon. Catalog coordinates are tied to the observer and time; the background star field and landscape are decorative. Daylight, weather and atmospheric refraction are not modeled. This is a coordinate/targeting view, not a photographic telescope image.

Travel times use distance / speed in the observer's frame, without acceleration, relativistic proper-time correction, or cosmic expansion. The light pulse illustrates progress over ten playback seconds at 1x; its numerical transit time is shown separately. Cosmic-scale results are static-distance comparisons, not predictions of an achievable journey.

## Develop and build

Image sources: [NASA's Hubble Messier catalog](https://science.nasa.gov/mission/hubble/science/explore-the-night-sky/hubble-messier-catalog/) and Caldwell pages, supplemented by [NOIRLab](https://noirlab.edu/public/images/). Per-image credits and terms are retained in the app and `Assets/StreamingAssets/Gallery/CREDITS.txt`. NASA/Hubble usage guidelines and NOIRLab's CC BY 4.0 terms apply per image; these are not blanket claims that every NASA-hosted image is public domain. Coordinates and classifications are an adapted [OpenNGC](https://github.com/mattiaverga/OpenNGC) subset, CC BY-SA 4.0; its license is bundled with the gallery. Generated instrumental provenance and prompts are recorded in `asset_pipeline/`.

Rebuild the gallery with `python asset_pipeline/build_deep_sky_gallery.py` (requests, beautifulsoup4, Pillow). OpenNGC is pinned to a revision; downloaded responses are cached locally. Explicit source overrides identify the supplemental images. `python asset_pipeline/normalize_music.py` reproduces the audio leveling using imageio-ffmpeg and preserves originals in the ignored cache.

- Unity **6000.6.0f1** (see `unity_cosmic_engine/ProjectSettings/ProjectVersion.txt`).
- `launch_unity.bat` opens the Unity project using the installed editor.
- `Assets/Scripts/Editor/CosmicSceneBuilder.cs` assembles the scene and materials from the imported FBX assets. It is the source of truth for scene generation; changes made only to the generated scene can be overwritten on rebuild.
- `Assets/Scripts/CosmicHUD.cs` owns HUD layout and input regions; `CosmicConsoleDrawing.cs` draws instruments.
- `CosmicZoomEngine.cs` owns flight input and sector selection; `CelestialMessierCatalog.cs` owns telescope movement.
- `Assets/Resources/CosmicRim.shader` and `CosmicAdditive.shader` are included in player builds for atmospheric rims and transparent luminous artwork.

Build from PowerShell (adjust the Unity executable path if needed):

```powershell
& 'C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe' `
  -batchmode -quit -projectPath "$PWD/unity_cosmic_engine" `
  -executeMethod CosmicZoom.Editor.CosmicSceneBuilder.BuildStandalonePlayer `
  -logFile "$PWD/unity_cosmic_engine/interface-build.log"
```

## Verify the actual player

```powershell
& './CosmicZoomEngine_App/CosmicZoomEngine.exe' --cosmic-qa `
  -logFile "$PWD/unity_cosmic_engine/runtime-verification.log"
```

The opt-in runner exercises stage visibility, nested target tracking, atmosphere bounds, supported shaders, pulse pause/cancellation, observatory entry/return, sky filters, horizon coordinate agreement, independent altitude/azimuth fixtures, compass orientation, aim accuracy, zoom limits, and reset behavior. It also verifies every Messier ID, all 122 image/thumbnail pairs and credits, gallery search/modal behavior, all nine music tracks, streaming, shuffle, pause/resume and mute during skipping. It captures the full rendered HUD and gallery at 1920×1080, 1280×720 with enlarged text, and 2560×1080. Results and PNGs go to `visual_tests/interface-repair/`; a nonzero exit code means a failed assertion or runtime error. The runner never executes during ordinary app use.

The older editor menu **Capture Scene-Only Reference Screenshots** writes camera-only images to `visual_tests/scene-only/`. Those images do not exercise runtime scripts or include the HUD and cannot validate the interface.

## Art direction still to develop

The repaired console provides the functional foundation. The two survey ships are removed from the app. The Milky Way uses a credited NASA/JPL arm map and M33 uses a telescope image; the original Andromeda and planet art remain. Galaxy surfaces and the cosmic web are illustrative layers. A future art pass can replace these with richer spatial assets and develop the console's original visual language without copying a franchise interface.

Galaxy map assembly is defined in `Assets/Scripts/Editor/CosmicGalaxyBuilder.cs` within the Unity project. The older Blender Milky Way/Local Group layouts are legacy workbench assets and are not loaded by the application. Image sources, Sun anchor coordinates and reuse terms are recorded in `asset_pipeline/galaxy_sources.json`.
