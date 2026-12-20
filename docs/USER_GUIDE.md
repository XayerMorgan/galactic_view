# Astronautica user guide

The complete illustrated field guide is included in every Windows release.
Press **F1** in the app, choose **Settings → Help & field guide**, or use the
**Astronautica Field Guide** Start menu shortcut. It opens locally in your
default browser and works offline.

When working from source, open
[`Assets/StreamingAssets/Help/index.html`](../unity_cosmic_engine/Assets/StreamingAssets/Help/index.html)
from your cloned project in a browser. GitHub displays HTML as source; download
or clone the repository, or install a release, to view the rendered guide.

## First flight

1. Launch Astronautica and choose a target in Navigation (or enable **Settings → Start view: Earth orbit** to launch directly into Earth & its satellites).
2. Drag the open scene to orbit; use the wheel to zoom; **click any 3D planet, Sun, Moon, Ceres, or Pluto** directly in space to glide right to it. **R** resets your view.
3. **1–4** select Solar System, Milky Way, Local Group, and Cosmic Web. **T** starts
   or stops the narrated tour; **Space** launches an illustrative light pulse with live cosmic milestones; **P** cycles orbital time (`1x` → `5x` → `Paused`).
4. Direct shortcuts in Stage 1: **E** jumps to **Earth Orbit & Satellites** (ISS, SpaceX Starlink, Hubble, Polar LEO, GPS, Geostationary Belt, Moon), **I** locks onto the **ISS**, **L** opens the **Sun–Earth L2 Lagrange Hub**, **J** focuses on **James Webb (JWST)**, **X** tracks the **SpaceX Tesla Roadster ("Starman")**, and **V** flies to **Voyager 1** in interstellar space.
5. Clicking any Lagrange telescope (JWST, Nancy Grace Roman, ESA Euclid, ESA Gaia, SOHO/DSCOVR), Earth Orbit, Tesla Roadster, or Voyager plays a spoken ElevenLabs mission briefing and opens an on-screen **Mission Briefing & Discussion Card** with replay/stop controls and 1-click gallery access.
6. **S** opens the observatory. Set **Sky → Change observer location** before
   interpreting local altitude and azimuth. The initial preset is Mauna Kea,
   not your detected location. **San Marcos, TX** is available in the preset list;
   select it to update the local horizon and altitude/azimuth for that city.
7. **G** opens the offline gallery (**110 Messier objects**, **12 deep-sky highlights**, and **20 Space Telescope science images** from JWST, Roman, Euclid, Gaia, and SOHO/DSCOVR). Press **`/`** to search, or switch to **Space Telescopes** to open external NASA/ESA releases and official mission archives.

**H** cycles interface visibility; **U** cycles units; **M** toggles instant global mute; **?** opens the in-app Keyboard & Navigation Shortcuts overlay. **Escape** closes an
overlay, leaves the observatory, or opens the Exit confirmation dialog. Flight
shortcuts pause while modal controls are open. **F1** remains available.

## Your sky

Observer coordinates use decimal degrees: north/east positive, south/west
negative. Latitude ranges from −90 to +90; longitude from −180 to +180.
Time starts at the computer's current UTC clock; use the **−6h / −1h / Now / +1h / +6h** time-travel buttons in the Sky panel to preview how the 1,800-star spectral dome, 11 constellations (including Orion, Scorpius, Sagittarius, and Crux), and Messier objects rise or set at any hour.

Altitude is height above the horizon (0° horizon, +90° overhead); a negative
value is below it. Azimuth is clockwise from north: N 0°, E 90°, S 180°, W 270°.
Use cardinal buttons or **R** to reorient. The All targets filter includes
below-horizon objects for reading; the ground hides them from the sky view.

Positions are approximate J2000/sidereal-time calculations without precession
or atmospheric refraction. The star backdrop and landscape are decorative.
This is an orientation aid, not precision telescope guidance. Daylight, weather
and physical obstructions are not modeled.

## Gallery and sound

The gallery contains all **110 Messier objects**, **12 curated deep-sky highlights**, and **20 official Space Telescope science images** from **JWST**, **Nancy Grace Roman**, **ESA Euclid**, **ESA Gaia**, and **SOHO/DSCOVR**, each bundled offline with credits and external release/archive links. Press **`/`** to search by name, catalog ID, mission, constellation abbreviation, or type. Filter by Messier, Highlights, Space Telescopes (with per-mission pills), or Above horizon. Some photos show a detail or wider field. M102 uses the traditional, disputed NGC 5866 identification.

Settings provides text scale, true high contrast, **Reduced motion**, units, **Start view: Solar system / Earth orbit**, **Shortcuts [?]**, narration, music volume, Pause/Play, Next and Shuffle. **Mute all audio (`M`)** also mutes narration and effects. The nine-track soundtrack streams locally and crossfades; spoken mission briefings (with a live progress bar & timer in Mission Cards) and stage narration smoothly duck the music volume. Text scale, contrast, reduced motion, units, start view, observer, music volume and shuffle persist locally. A 1280×720 window or larger is recommended.

## Scientific scope

The Local Group shows its three major spirals: Milky Way, Andromeda and
Triangulum (M33). Each has a label and a focus control. Dwarf galaxies are not
modeled, and spacing, sizes and orientations are schematic.

The Milky Way uses NASA/JPL’s annotated artist map. Our Sun sits in the Orion
Spur, between Sagittarius and Perseus, about 26,000 light-years from the center.
Select **Orion Spur** to inspect the neighborhood. Click the gold Sun beacon
or its label to return to the solar-system overview. Dragging still orbits.
The map remains still so its arm labels stay readable.

The 3D solar system includes all **8 planets** (Mercury, Venus, Earth + Moon, Mars, oblate Jupiter with its Great Red Spot & Galilean moons, oblate Saturn with its Cassini Division rings & Titan, tilted Uranus + ring, Neptune with its Great Dark Spot), inclined Pluto, the **Main Asteroid Belt** (1,600 3D asteroids + Ceres), **Kuiper Belt** (1,400 icy objects), and **Halley's Comet** with a sun-pointing ion tail, plus **Earth Orbit** (ISS, SpaceX Starlink shells & train, Hubble, Polar LEO, GPS MEO, GEO), **Sun–Earth L1 & L2 Lagrange Telescopes** (JWST, Nancy Grace Roman, ESA Euclid, ESA Gaia, SOHO/DSCOVR), **SpaceX Tesla Roadster ("Starman")**, and **Voyager 1 & 2** in interstellar space. Body sizes and orbital spacing are schematic. Travel times use distance ÷ speed without acceleration, relativistic traveler time or cosmic expansion. Pulses compress travel into ten playback seconds at 1×; the displayed transit time is separate.

## Installing, updating and troubleshooting

- [Download a release](https://github.com/XayerMorgan/galactic_view/releases/latest).
  The installer defaults to `%LOCALAPPDATA%\Programs\Astronautica` and needs no
  administrator rights. The release is unsigned; verify its SHA256 checksum
  against `SHA256SUMS.txt` if checking download integrity.
- Portable users must extract the entire ZIP and keep the EXE, data folders
  and DLLs together. The EXE alone is insufficient.
- Close the app before updating. Install over the same location, or extract a
  portable update into a new folder. There is no automatic updater.
- Uninstall via Windows Settings → Apps or the Start menu entry. Local
  preferences and diagnostic logs are retained.
- Missing images/help: reinstall the complete package. No sound: check Settings
  and the Windows volume mixer. Lost view: close overlays, press R, then H if
  instruments are hidden. Wrong altitude/azimuth: verify observer and time.
- [Report issues](https://github.com/XayerMorgan/galactic_view/issues) with release
  version, reproduction steps and screenshots. Unity's player log is under
  `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Astronautica - Cosmic Explorer`.
  Review it for machine details before sharing.

## Privacy and licenses

The app works offline, requires no login and has no application analytics,
advertising or location service. Coordinates/preferences remain local. External
source and support links open your browser; Unity can write diagnostic files.

Code/docs are [MIT licensed](../LICENSE). Images, OpenNGC data, generated music,
art textures and the Unity runtime have [separate terms](../THIRD_PARTY_NOTICES.md).
The gallery displays individual image credits. Created in collaboration with
ElevenLabs. Astronautica was made with Unity®. Unity is a trademark or registered
trademark of Unity Technologies. Copyright © 2005-2026 Unity Technologies.
All rights reserved.
