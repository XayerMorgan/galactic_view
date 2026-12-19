using System;
using System.Collections.Generic;
using UnityEngine;

namespace CosmicZoom
{
    /// <summary>
    /// Enriches Stage 1 (Solar System) with all 8 planets, Pluto, the Main Asteroid Belt,
    /// Kuiper Belt, Halley's Comet, major moons, Earth's complete orbital infrastructure
    /// (ISS, SpaceX Starlink, Hubble, Polar LEO, GPS MEO, Geostationary Belt, Moon),
    /// and live offline-tracked deep-space missions (SpaceX Tesla Roadster, Voyager 1 & 2).
    /// </summary>
    public class SolarSystemExpansion : MonoBehaviour
    {
        public static SolarSystemExpansion Instance { get; private set; }

        // Named focus targets exposed to CosmicZoomEngine & CosmicHUD
        public Transform Mercury { get; private set; }
        public Transform Venus { get; private set; }
        public Transform EarthTransform { get; private set; }
        public Transform Mars { get; private set; }
        public Transform Ceres { get; private set; }
        public Transform JupiterTransform { get; private set; }
        public Transform SaturnTransform { get; private set; }
        public Transform Uranus { get; private set; }
        public Transform NeptuneTransform { get; private set; }
        public Transform Pluto { get; private set; }
        public Transform HalleyComet { get; private set; }

        // Earth Orbit System
        public Transform EarthOrbitShell { get; private set; }
        public Transform Moon { get; private set; }
        public Transform ISS { get; private set; }
        public Transform StarlinkLead { get; private set; }
        public Transform Hubble { get; private set; }
        public Transform GPSLead { get; private set; }
        public Transform GEOLead { get; private set; }

        // Deep Space Missions & Sun-Earth Lagrange Observatories (L1 & L2)
        public Transform TeslaRoadster { get; private set; }
        public Transform Voyager1 { get; private set; }
        public Transform Voyager2 { get; private set; }
        public Transform LagrangeL2Hub { get; private set; }
        public Transform LagrangeL1Hub { get; private set; }
        public Transform JWST { get; private set; }
        public Transform Roman { get; private set; }
        public Transform Euclid { get; private set; }
        public Transform Gaia { get; private set; }
        public Transform SohoDscovr { get; private set; }

        // Internal animation references
        private Transform sunTransform;
        private Transform asteroidBeltRoot;
        private Transform kuiperBeltRoot;
        private Transform cometTail;
        private float cometMeanAnomaly = 0.65f;
        private float teslaMeanAnomaly;
        private float lagrangeHaloAngle;
        private readonly List<OrbitingSatellite> earthSatellites = new List<OrbitingSatellite>();
        private readonly List<OrbitingSatellite> outerMoons = new List<OrbitingSatellite>();
        private bool built;

        private struct OrbitingSatellite
        {
            public Transform transform;
            public Transform center;
            public float radius;
            public float speedDegPerSec;
            public float angleDeg;
            public Quaternion planeRotation;
            public bool faceVelocity;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            EnsureBuilt();
        }

        public void EnsureBuilt()
        {
            if (built) return;
            built = true;

            sunTransform = FindChildByName("Sun_Photosphere") ?? transform;
            EarthTransform = FindChildByName("Earth");
            JupiterTransform = FindChildByName("Jupiter");
            SaturnTransform = FindChildByName("Saturn");
            NeptuneTransform = FindChildByName("Neptune");

            BuildMissingPlanets();
            BuildAsteroidBelt();
            BuildKuiperBeltAndPluto();
            BuildHalleyComet();
            BuildOuterMoons();
            BuildEarthOrbitalInfrastructure();
            BuildLagrangeObservatories();
            BuildTeslaRoadster();
            BuildVoyagerMissions();
        }

        private void Update()
        {
            if (!built) return;
            float dt = Time.deltaTime * CosmicZoomEngine.EffectiveOrbitalTimeScale;

            // Keep Earth's orbital shell centered on Earth without inheriting Earth's axial spin
            if (EarthOrbitShell != null && EarthTransform != null)
            {
                EarthOrbitShell.position = EarthTransform.position;
            }

            // Keep Sun-Earth L1 and L2 Lagrange hubs aligned along the Sun -> Earth radial line
            if (EarthTransform != null && sunTransform != null && (LagrangeL2Hub != null || LagrangeL1Hub != null))
            {
                Vector3 sunToEarth = (EarthTransform.position - sunTransform.position).normalized;
                if (sunToEarth.sqrMagnitude > 0.001f)
                {
                    Quaternion radialRot = Quaternion.LookRotation(sunToEarth, Vector3.up);
                    lagrangeHaloAngle = (lagrangeHaloAngle + 14.0f * dt) % 360f;
                    if (LagrangeL2Hub != null)
                    {
                        LagrangeL2Hub.position = EarthTransform.position + sunToEarth * 6.0f;
                        LagrangeL2Hub.rotation = radialRot;
                        PositionOnHalo(JWST, 1.15f, lagrangeHaloAngle);
                        PositionOnHalo(Roman, 1.48f, lagrangeHaloAngle + 90f);
                        PositionOnHalo(Euclid, 1.32f, lagrangeHaloAngle + 180f);
                        PositionOnHalo(Gaia, 1.66f, lagrangeHaloAngle + 270f);
                    }
                    if (LagrangeL1Hub != null)
                    {
                        LagrangeL1Hub.position = EarthTransform.position - sunToEarth * 5.2f;
                        LagrangeL1Hub.rotation = radialRot;
                        PositionOnHalo(SohoDscovr, 0.92f, -lagrangeHaloAngle * 1.2f);
                    }
                }
            }

            // Animate Earth satellites & Moon
            for (int i = 0; i < earthSatellites.Count; i++)
            {
                var sat = earthSatellites[i];
                if (sat.transform == null) continue;
                sat.angleDeg = (sat.angleDeg + sat.speedDegPerSec * dt) % 360f;
                float rad = sat.angleDeg * Mathf.Deg2Rad;
                Vector3 localPos = sat.planeRotation * new Vector3(Mathf.Cos(rad) * sat.radius, 0f, Mathf.Sin(rad) * sat.radius);
                sat.transform.localPosition = localPos;
                if (sat.faceVelocity)
                {
                    Vector3 tangent = sat.planeRotation * new Vector3(-Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                    if (tangent.sqrMagnitude > 0.001f) sat.transform.localRotation = Quaternion.LookRotation(tangent, localPos.normalized);
                }
                earthSatellites[i] = sat;
            }

            // Animate Jupiter & Saturn moons
            for (int i = 0; i < outerMoons.Count; i++)
            {
                var moon = outerMoons[i];
                if (moon.transform == null || moon.center == null) continue;
                moon.angleDeg = (moon.angleDeg + moon.speedDegPerSec * dt) % 360f;
                float rad = moon.angleDeg * Mathf.Deg2Rad;
                Vector3 offset = moon.planeRotation * new Vector3(Mathf.Cos(rad) * moon.radius, 0f, Mathf.Sin(rad) * moon.radius);
                moon.transform.position = moon.center.position + offset;
                outerMoons[i] = moon;
            }

            // Slowly revolve Asteroid Belt & Kuiper Belt
            if (asteroidBeltRoot != null) asteroidBeltRoot.Rotate(Vector3.up, 1.4f * dt, Space.World);
            if (kuiperBeltRoot != null) kuiperBeltRoot.Rotate(Vector3.up, 0.35f * dt, Space.World);

            // Animate Tesla Roadster along its heliocentric elliptical orbit (slow graceful motion)
            if (TeslaRoadster != null)
            {
                teslaMeanAnomaly = (teslaMeanAnomaly + 0.085f * dt) % (Mathf.PI * 2f);
                Vector3 pos = EvaluateTeslaPosition(teslaMeanAnomaly);
                Vector3 nextPos = EvaluateTeslaPosition(teslaMeanAnomaly + 0.02f);
                TeslaRoadster.localPosition = pos;
                Vector3 dir = (nextPos - pos);
                if (dir.sqrMagnitude > 0.0001f) TeslaRoadster.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            // Animate Halley's Comet and keep its glowing ion/dust tail pointing away from the Sun
            if (HalleyComet != null)
            {
                cometMeanAnomaly = (cometMeanAnomaly + 0.055f * dt) % (Mathf.PI * 2f);
                Vector3 cPos = EvaluateCometPosition(cometMeanAnomaly);
                HalleyComet.localPosition = cPos;
                if (cometTail != null && cPos.sqrMagnitude > 0.1f)
                {
                    cometTail.rotation = Quaternion.LookRotation(cPos.normalized, Vector3.up);
                }
            }
        }

        // =========================================================================
        // 1. ALL 8 PLANETS (MERCURY, VENUS, MARS, URANUS) + PROCEDURAL TEXTURES
        // =========================================================================
        private void BuildMissingPlanets()
        {
            Mercury = CreatePlanet("Mercury", 9.0f, 35f, 0.72f, 24.0f, 12.0f, 0.03f,
                CreatePlanetTexture(new Color(0.54f, 0.52f, 0.50f), new Color(0.36f, 0.34f, 0.33f), new Color(0.68f, 0.66f, 0.62f), 11, banded: false));

            Venus = CreatePlanet("Venus", 13.0f, 155f, 1.24f, 15.0f, -6.0f, 177.4f,
                CreatePlanetTexture(new Color(0.90f, 0.76f, 0.50f), new Color(0.76f, 0.58f, 0.34f), new Color(0.96f, 0.87f, 0.68f), 22, banded: true));

            Mars = CreatePlanet("Mars", 24.0f, 295f, 1.04f, 7.8f, 32.0f, 25.2f,
                CreatePlanetTexture(new Color(0.76f, 0.34f, 0.20f), new Color(0.48f, 0.19f, 0.11f), new Color(0.90f, 0.62f, 0.44f), 33, banded: false, polarCaps: true));

            Uranus = CreatePlanet("Uranus", 69.0f, 115f, 2.55f, 2.4f, -22.0f, 97.8f,
                CreatePlanetTexture(new Color(0.55f, 0.85f, 0.90f), new Color(0.42f, 0.74f, 0.82f), new Color(0.72f, 0.93f, 0.96f), 44, banded: true));

            // Add Uranus's delicate tilted ring system
            if (Uranus != null)
            {
                BuildPlanetaryRing(Uranus, "Uranus_Ring", 1.55f, 1.82f, new Color(0.62f, 0.88f, 0.94f, 0.38f));
            }
        }

        private Transform CreatePlanet(string planetName, float orbitRadius, float startAngleDeg, float diameter, float orbitalSpeed, float rotationSpeed, float axialTilt, Texture2D tex)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = planetName;
            go.transform.SetParent(transform, false);
            float rad = startAngleDeg * Mathf.Deg2Rad;
            go.transform.localPosition = new Vector3(Mathf.Cos(rad) * orbitRadius, 0f, Mathf.Sin(rad) * orbitRadius);
            go.transform.localScale = Vector3.one * diameter;

            Material mat = new Material(Shader.Find("Standard") ?? Shader.Find("Diffuse"));
            mat.mainTexture = tex;
            mat.color = Color.white;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.18f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.04f);
            go.GetComponent<Renderer>().sharedMaterial = mat;

            var body = go.AddComponent<CelestialBody>();
            body.orbitCenter = sunTransform;
            body.orbitalSpeed = orbitalSpeed;
            body.rotationSpeed = rotationSpeed;
            body.axialTiltDegrees = axialTilt;

            return go.transform;
        }

        private void BuildPlanetaryRing(Transform parent, string ringName, float innerRadius, float outerRadius, Color color)
        {
            GameObject ring = new GameObject(ringName);
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localRotation = Quaternion.identity;

            MeshFilter mf = ring.AddComponent<MeshFilter>();
            MeshRenderer mr = ring.AddComponent<MeshRenderer>();

            int segs = 72;
            Vector3[] verts = new Vector3[(segs + 1) * 2];
            Vector2[] uvs = new Vector2[(segs + 1) * 2];
            int[] tris = new int[segs * 12];

            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * innerRadius, 0f, s * innerRadius);
                verts[i * 2 + 1] = new Vector3(c * outerRadius, 0f, s * outerRadius);
                uvs[i * 2] = new Vector2(0f, i / (float)segs);
                uvs[i * 2 + 1] = new Vector2(1f, i / (float)segs);
            }

            int t = 0;
            for (int i = 0; i < segs; i++)
            {
                int i0 = i * 2, i1 = i * 2 + 1, i2 = (i + 1) * 2, i3 = (i + 1) * 2 + 1;
                tris[t++] = i0; tris[t++] = i2; tris[t++] = i1;
                tris[t++] = i1; tris[t++] = i2; tris[t++] = i3;
                // Double-sided
                tris[t++] = i0; tris[t++] = i1; tris[t++] = i2;
                tris[t++] = i1; tris[t++] = i3; tris[t++] = i2;
            }

            Mesh m = new Mesh { name = ringName, vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals();
            mf.sharedMesh = m;

            Material mat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color")) { color = color };
            mr.sharedMaterial = mat;
        }

        // =========================================================================
        // 2. MAIN ASTEROID BELT (BETWEEN MARS & JUPITER) + CERES
        // =========================================================================
        private void BuildAsteroidBelt()
        {
            GameObject belt = new GameObject("Main_Asteroid_Belt");
            belt.transform.SetParent(transform, false);
            asteroidBeltRoot = belt.transform;

            BuildParticleBelt(belt, 1800, 28.2f, 34.4f, 1.15f,
                new Color(0.54f, 0.49f, 0.43f, 0.85f),
                new Color(0.38f, 0.36f, 0.34f, 0.72f),
                0.06f, 0.17f, 101);

            // Dwarf planet Ceres inside the Main Asteroid Belt
            Ceres = CreatePlanet("Ceres", 31.2f, 210f, 0.55f, 6.2f, 36.0f, 4.0f,
                CreatePlanetTexture(new Color(0.55f, 0.54f, 0.52f), new Color(0.38f, 0.37f, 0.36f), new Color(0.75f, 0.75f, 0.74f), 55, banded: false));
        }

        // =========================================================================
        // 3. KUIPER BELT & PLUTO + HALLEY'S COMET
        // =========================================================================
        private void BuildKuiperBeltAndPluto()
        {
            GameObject kb = new GameObject("Kuiper_Belt");
            kb.transform.SetParent(transform, false);
            kuiperBeltRoot = kb.transform;

            BuildParticleBelt(kb, 1400, 93.0f, 108.0f, 3.8f,
                new Color(0.56f, 0.72f, 0.86f, 0.65f),
                new Color(0.38f, 0.52f, 0.68f, 0.48f),
                0.08f, 0.22f, 202);

            Pluto = CreatePlanet("Pluto", 98.0f, 42f, 0.68f, 1.1f, -15.0f, 122.5f,
                CreatePlanetTexture(new Color(0.74f, 0.66f, 0.58f), new Color(0.46f, 0.38f, 0.34f), new Color(0.88f, 0.85f, 0.80f), 66, banded: false));
            if (Pluto != null)
            {
                Pluto.localPosition += Vector3.up * 6.5f; // Inclined 17.1° orbit height
            }
        }

        private void BuildHalleyComet()
        {
            GameObject comet = new GameObject("Halley_Comet");
            comet.transform.SetParent(transform, false);
            HalleyComet = comet.transform;

            // Icy glowing coma
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Comet_Nucleus";
            core.transform.SetParent(comet.transform, false);
            core.transform.localScale = Vector3.one * 0.55f;
            Destroy(core.GetComponent<Collider>());
            Material coreMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.82f, 0.96f, 1.0f, 1.0f) };
            core.GetComponent<Renderer>().sharedMaterial = coreMat;

            // Glowing ion/dust tail pointing away from Sun
            GameObject tailRoot = new GameObject("Comet_Tail");
            tailRoot.transform.SetParent(comet.transform, false);
            cometTail = tailRoot.transform;

            LineRenderer tailLine = tailRoot.AddComponent<LineRenderer>();
            tailLine.useWorldSpace = false;
            tailLine.positionCount = 2;
            tailLine.SetPosition(0, Vector3.zero);
            tailLine.SetPosition(1, Vector3.forward * 7.5f);
            tailLine.startWidth = 0.75f;
            tailLine.endWidth = 0.02f;
            tailLine.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = Color.white };
            tailLine.startColor = new Color(0.55f, 0.92f, 1.0f, 0.85f);
            tailLine.endColor = new Color(0.25f, 0.65f, 1.0f, 0.0f);

            // Subtle comet elliptical orbit track
            CreateEllipticalTrack("Orbit_Halley_Comet", EvaluateCometPosition, 128, new Color(0.45f, 0.85f, 0.95f, 0.22f), 0.07f);
            HalleyComet.localPosition = EvaluateCometPosition(cometMeanAnomaly);
        }

        private Vector3 EvaluateCometPosition(float angleRad)
        {
            // Eccentric orbit sweeping from inside Earth's orbit out past Saturn/Uranus
            float a = 42.0f;
            float b = 17.0f;
            float c = 31.0f; // Focus offset toward Sun
            float x = Mathf.Cos(angleRad) * a - c;
            float z = Mathf.Sin(angleRad) * b;
            float y = Mathf.Sin(angleRad) * 6.0f;
            return Quaternion.Euler(0f, 38f, 0f) * new Vector3(x, y, z);
        }

        // =========================================================================
        // 4. JUPITER GALILEAN MOONS & SATURN'S TITAN
        // =========================================================================
        private void BuildOuterMoons()
        {
            if (JupiterTransform != null)
            {
                AddOuterMoon("Io", JupiterTransform, 3.8f, 0.24f, 48f, 20f, new Color(0.95f, 0.85f, 0.42f));
                AddOuterMoon("Europa", JupiterTransform, 4.6f, 0.22f, 32f, 110f, new Color(0.86f, 0.88f, 0.92f));
                AddOuterMoon("Ganymede", JupiterTransform, 5.5f, 0.30f, 21f, 210f, new Color(0.72f, 0.68f, 0.64f));
                AddOuterMoon("Callisto", JupiterTransform, 6.5f, 0.28f, 13f, 315f, new Color(0.54f, 0.50f, 0.46f));
            }
            if (SaturnTransform != null)
            {
                AddOuterMoon("Titan", SaturnTransform, 6.2f, 0.34f, 18f, 65f, new Color(0.92f, 0.72f, 0.38f));
            }
        }

        private void AddOuterMoon(string moonName, Transform center, float radius, float size, float speed, float startAngle, Color col)
        {
            GameObject m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m.name = moonName;
            m.transform.SetParent(transform, false);
            m.transform.localScale = Vector3.one * size;
            Destroy(m.GetComponent<Collider>());
            Material mat = new Material(Shader.Find("Standard") ?? Shader.Find("Diffuse")) { color = col };
            m.GetComponent<Renderer>().sharedMaterial = mat;
            outerMoons.Add(new OrbitingSatellite
            {
                transform = m.transform,
                center = center,
                radius = radius,
                speedDegPerSec = speed,
                angleDeg = startAngle,
                planeRotation = Quaternion.Euler(2f, 0f, 0f)
            });
        }

        // =========================================================================
        // 5. EARTH ORBITAL INFRASTRUCTURE: MOON, ISS, STARLINK, HUBBLE, LEO, GPS, GEO
        // =========================================================================
        private void BuildEarthOrbitalInfrastructure()
        {
            if (EarthTransform == null) return;

            GameObject shell = new GameObject("Earth_Orbital_Shell");
            shell.transform.SetParent(transform, false);
            shell.transform.position = EarthTransform.position;
            EarthOrbitShell = shell.transform;

            // --- A. THE MOON ---
            Quaternion moonPlane = Quaternion.Euler(5.1f, 18f, 0f);
            CreateLocalOrbitRing(shell.transform, "Orbit_Moon", 4.35f, moonPlane, new Color(0.72f, 0.78f, 0.84f, 0.30f), 0.022f);
            GameObject moonObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moonObj.name = "Moon";
            moonObj.transform.SetParent(shell.transform, false);
            moonObj.transform.localScale = Vector3.one * 0.42f;
            Material moonMat = new Material(Shader.Find("Standard") ?? Shader.Find("Diffuse"));
            moonMat.mainTexture = CreatePlanetTexture(new Color(0.70f, 0.70f, 0.72f), new Color(0.46f, 0.46f, 0.48f), new Color(0.84f, 0.84f, 0.85f), 77, banded: false);
            moonObj.GetComponent<Renderer>().sharedMaterial = moonMat;
            Moon = moonObj.transform;
            earthSatellites.Add(new OrbitingSatellite { transform = Moon, radius = 4.35f, speedDegPerSec = 9.0f, angleDeg = 35f, planeRotation = moonPlane });

            // --- B. INTERNATIONAL SPACE STATION (ISS — LEO 408 km, 51.6° incl) ---
            Quaternion issPlane = Quaternion.Euler(51.6f, 25f, 0f);
            CreateLocalOrbitRing(shell.transform, "Orbit_ISS_LEO", 1.58f, issPlane, new Color(0.28f, 0.90f, 0.95f, 0.65f), 0.016f);
            ISS = BuildISSModel(shell.transform);
            earthSatellites.Add(new OrbitingSatellite { transform = ISS, radius = 1.58f, speedDegPerSec = 42.0f, angleDeg = 20f, planeRotation = issPlane, faceVelocity = true });

            // --- C. SPACEX STARLINK CONSTELLATION (LEO 550 km, 53° incl shells + train) ---
            Material starlinkMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.72f, 0.96f, 1.0f, 1.0f) };
            for (int planeIdx = 0; planeIdx < 3; planeIdx++)
            {
                Quaternion slPlane = Quaternion.Euler(53.0f, planeIdx * 120f + 15f, 0f);
                float r = 1.72f + planeIdx * 0.03f;
                CreateLocalOrbitRing(shell.transform, $"Orbit_Starlink_Shell{planeIdx + 1}", r, slPlane, new Color(0.35f, 0.78f, 0.96f, 0.24f), 0.008f);

                int count = planeIdx == 0 ? 18 : 12;
                for (int s = 0; s < count; s++)
                {
                    // First plane includes a dense "Starlink train" of 8 closely spaced satellites
                    float angle = (planeIdx == 0 && s < 8) ? (125f + s * 4.2f) : (s * (360f / count) + planeIdx * 23f);
                    GameObject sat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sat.name = (planeIdx == 0 && s == 0) ? "Starlink_Constellation" : $"Starlink_{planeIdx}_{s}";
                    sat.transform.SetParent(shell.transform, false);
                    sat.transform.localScale = new Vector3(0.055f, 0.014f, 0.032f);
                    Destroy(sat.GetComponent<Collider>());
                    sat.GetComponent<Renderer>().sharedMaterial = starlinkMat;
                    if (planeIdx == 0 && s == 0) StarlinkLead = sat.transform;
                    earthSatellites.Add(new OrbitingSatellite { transform = sat.transform, radius = r, speedDegPerSec = 36.0f, angleDeg = angle, planeRotation = slPlane, faceVelocity = true });
                }
            }

            // --- D. HUBBLE SPACE TELESCOPE (LEO 540 km, 28.5° incl) ---
            Quaternion hubblePlane = Quaternion.Euler(28.5f, 145f, 0f);
            CreateLocalOrbitRing(shell.transform, "Orbit_Hubble_LEO", 1.88f, hubblePlane, new Color(0.32f, 0.85f, 0.72f, 0.45f), 0.012f);
            Hubble = BuildSimpleSatelliteModel(shell.transform, "Hubble_Space_Telescope", new Color(0.86f, 0.90f, 0.94f), new Color(0.20f, 0.58f, 0.92f), 0.09f);
            earthSatellites.Add(new OrbitingSatellite { transform = Hubble, radius = 1.88f, speedDegPerSec = 33.0f, angleDeg = 210f, planeRotation = hubblePlane, faceVelocity = true });

            // --- E. POLAR LEO EARTH-OBSERVATION / WEATHER SATELLITES (97.4° SSO) ---
            Quaternion polarPlane = Quaternion.Euler(97.4f, 70f, 0f);
            CreateLocalOrbitRing(shell.transform, "Orbit_LEO_Polar_SSO", 2.02f, polarPlane, new Color(0.55f, 0.75f, 0.90f, 0.25f), 0.009f);
            Material polarMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.84f, 0.92f, 1.0f) };
            for (int i = 0; i < 6; i++)
            {
                GameObject sat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sat.name = $"LEO_Weather_Sat_{i}";
                sat.transform.SetParent(shell.transform, false);
                sat.transform.localScale = Vector3.one * 0.045f;
                Destroy(sat.GetComponent<Collider>());
                sat.GetComponent<Renderer>().sharedMaterial = polarMat;
                earthSatellites.Add(new OrbitingSatellite { transform = sat.transform, radius = 2.02f, speedDegPerSec = 29.0f, angleDeg = i * 60f, planeRotation = polarPlane, faceVelocity = true });
            }

            // --- F. GPS CONSTELLATION (MEO 20,200 km, 55° incl) ---
            Material gpsMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.95f, 0.76f, 0.36f) };
            for (int p = 0; p < 3; p++)
            {
                Quaternion gpsPlane = Quaternion.Euler(55.0f, p * 120f + 50f, 0f);
                CreateLocalOrbitRing(shell.transform, $"Orbit_GPS_MEO_{p + 1}", 2.65f, gpsPlane, new Color(0.92f, 0.72f, 0.36f, 0.20f), 0.010f);
                for (int s = 0; s < 4; s++)
                {
                    GameObject sat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sat.name = (p == 0 && s == 0) ? "GPS_Constellation_MEO" : $"GPS_Sat_{p}_{s}";
                    sat.transform.SetParent(shell.transform, false);
                    sat.transform.localScale = new Vector3(0.08f, 0.03f, 0.04f);
                    Destroy(sat.GetComponent<Collider>());
                    sat.GetComponent<Renderer>().sharedMaterial = gpsMat;
                    if (p == 0 && s == 0) GPSLead = sat.transform;
                    earthSatellites.Add(new OrbitingSatellite { transform = sat.transform, radius = 2.65f, speedDegPerSec = 18.0f, angleDeg = s * 90f + p * 30f, planeRotation = gpsPlane, faceVelocity = true });
                }
            }

            // --- G. GEOSTATIONARY BELT (GEO 35,786 km, 0° Equatorial) ---
            Quaternion geoPlane = Quaternion.identity;
            CreateLocalOrbitRing(shell.transform, "Orbit_GEO_Belt", 3.35f, geoPlane, new Color(0.94f, 0.68f, 0.40f, 0.30f), 0.012f);
            Material geoMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(1.0f, 0.80f, 0.45f) };
            for (int i = 0; i < 14; i++)
            {
                GameObject sat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sat.name = i == 0 ? "GEO_Comms_Belt" : $"GEO_Sat_{i}";
                sat.transform.SetParent(shell.transform, false);
                sat.transform.localScale = new Vector3(0.09f, 0.035f, 0.045f);
                Destroy(sat.GetComponent<Collider>());
                sat.GetComponent<Renderer>().sharedMaterial = geoMat;
                if (i == 0) GEOLead = sat.transform;
                earthSatellites.Add(new OrbitingSatellite { transform = sat.transform, radius = 3.35f, speedDegPerSec = 12.0f, angleDeg = i * (360f / 14f), planeRotation = geoPlane, faceVelocity = true });
            }
        }

        private Transform BuildISSModel(Transform parent)
        {
            GameObject iss = new GameObject("International_Space_Station");
            iss.transform.SetParent(parent, false);

            Material hullMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.92f, 0.95f, 0.98f) };
            Material solarMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.92f, 0.65f, 0.25f) };

            // Main integrated truss
            CreatePart(iss.transform, "Truss", PrimitiveType.Cube, Vector3.zero, new Vector3(0.32f, 0.022f, 0.022f), hullMat);
            // Pressurized habitable modules
            CreatePart(iss.transform, "Modules", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.045f, 0.08f, 0.045f), hullMat, Quaternion.Euler(90f, 0f, 0f));
            // 4 double solar array wings
            CreatePart(iss.transform, "Solar_L1", PrimitiveType.Cube, new Vector3(-0.12f, 0f, 0.075f), new Vector3(0.042f, 0.008f, 0.11f), solarMat);
            CreatePart(iss.transform, "Solar_L2", PrimitiveType.Cube, new Vector3(-0.12f, 0f, -0.075f), new Vector3(0.042f, 0.008f, 0.11f), solarMat);
            CreatePart(iss.transform, "Solar_R1", PrimitiveType.Cube, new Vector3(0.12f, 0f, 0.075f), new Vector3(0.042f, 0.008f, 0.11f), solarMat);
            CreatePart(iss.transform, "Solar_R2", PrimitiveType.Cube, new Vector3(0.12f, 0f, -0.075f), new Vector3(0.042f, 0.008f, 0.11f), solarMat);

            return iss.transform;
        }

        private Transform BuildSimpleSatelliteModel(Transform parent, string name, Color bodyCol, Color panelCol, float scale)
        {
            GameObject sat = new GameObject(name);
            sat.transform.SetParent(parent, false);
            Material bodyMat = new Material(Shader.Find("Unlit/Color")) { color = bodyCol };
            Material panelMat = new Material(Shader.Find("Unlit/Color")) { color = panelCol };

            CreatePart(sat.transform, "Body", PrimitiveType.Cylinder, Vector3.zero, new Vector3(scale * 0.45f, scale * 0.6f, scale * 0.45f), bodyMat, Quaternion.Euler(90f, 0f, 0f));
            CreatePart(sat.transform, "Panels", PrimitiveType.Cube, Vector3.zero, new Vector3(scale * 2.1f, scale * 0.08f, scale * 0.42f), panelMat);
            return sat.transform;
        }

        // =========================================================================
        // 5B. SUN-EARTH LAGRANGE POINTS (L1 & L2): JWST, ROMAN, EUCLID, GAIA, SOHO
        // =========================================================================
        private void PositionOnHalo(Transform t, float radius, float angleDeg)
        {
            if (t == null) return;
            float rad = angleDeg * Mathf.Deg2Rad;
            // Halo ring lies in the local XY plane perpendicular to the Sun-Earth Z axis
            t.localPosition = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius * 0.72f, 0f);
            t.localRotation = Quaternion.identity;
        }

        private void BuildLagrangeObservatories()
        {
            if (EarthTransform == null) return;

            // --- SUN-EARTH L2 HUB (1.5M km anti-sunward) ---
            GameObject l2 = new GameObject("Sun_Earth_L2_Hub");
            l2.transform.SetParent(transform, false);
            LagrangeL2Hub = l2.transform;

            // Luminous vertical halo ring perpendicular to Sun-Earth line
            CreateLocalOrbitRing(l2.transform, "L2_Halo_Orbit", 1.42f, Quaternion.Euler(90f, 0f, 0f), new Color(0.95f, 0.74f, 0.36f, 0.45f), 0.018f);
            Material l2MarkerMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.96f, 0.76f, 0.38f, 0.9f) };
            CreatePart(l2.transform, "L2_Point_Marker", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.14f, l2MarkerMat);

            JWST = BuildJWSTModel(l2.transform);
            Roman = BuildRomanModel(l2.transform);
            Euclid = BuildEuclidModel(l2.transform);
            Gaia = BuildGaiaModel(l2.transform);

            // --- SUN-EARTH L1 HUB (1.5M km sunward) ---
            GameObject l1 = new GameObject("Sun_Earth_L1_Hub");
            l1.transform.SetParent(transform, false);
            LagrangeL1Hub = l1.transform;

            CreateLocalOrbitRing(l1.transform, "L1_Halo_Orbit", 0.92f, Quaternion.Euler(90f, 0f, 0f), new Color(0.38f, 0.88f, 0.92f, 0.45f), 0.016f);
            Material l1MarkerMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.42f, 0.90f, 0.94f, 0.9f) };
            CreatePart(l1.transform, "L1_Point_Marker", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.12f, l1MarkerMat);

            SohoDscovr = BuildSimpleSatelliteModel(l1.transform, "SOHO_DSCOVR_L1", new Color(0.90f, 0.92f, 0.95f), new Color(0.24f, 0.68f, 0.95f), 0.22f);
        }

        private Transform BuildJWSTModel(Transform parent)
        {
            GameObject root = new GameObject("James_Webb_Space_Telescope");
            root.transform.SetParent(parent, false);

            Material shieldMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.84f, 0.78f, 0.88f) };
            Material goldMirror = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.98f, 0.78f, 0.22f) };
            Material darkStrut = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.20f, 0.24f, 0.28f) };

            // Iconic 5-layer diamond kite sunshield (facing -Z toward Sun)
            CreatePart(root.transform, "Sunshield_Layer1", PrimitiveType.Cube, new Vector3(0f, 0f, -0.06f), new Vector3(0.42f, 0.56f, 0.015f), shieldMat, Quaternion.Euler(0f, 0f, 45f));
            CreatePart(root.transform, "Sunshield_Layer2", PrimitiveType.Cube, new Vector3(0f, 0f, -0.02f), new Vector3(0.38f, 0.52f, 0.015f), shieldMat, Quaternion.Euler(0f, 0f, 45f));
            // Golden segmented primary mirror (facing +Z deep space)
            CreatePart(root.transform, "Primary_Mirror_Gold", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0.12f), new Vector3(0.28f, 0.025f, 0.28f), goldMirror, Quaternion.Euler(90f, 0f, 0f));
            // Secondary mirror tripod & hub
            CreatePart(root.transform, "Secondary_Mirror", PrimitiveType.Sphere, new Vector3(0f, 0.04f, 0.30f), Vector3.one * 0.055f, goldMirror);
            CreatePart(root.transform, "Mirror_Boom", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.21f), new Vector3(0.02f, 0.02f, 0.18f), darkStrut);

            return root.transform;
        }

        private Transform BuildRomanModel(Transform parent)
        {
            GameObject root = new GameObject("Nancy_Grace_Roman_Telescope");
            root.transform.SetParent(parent, false);

            Material whiteBody = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.92f, 0.94f, 0.96f) };
            Material goldAccent = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.92f, 0.72f, 0.34f) };
            Material solarWall = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.18f, 0.44f, 0.78f) };

            // Wide-field telescope barrel + sunshield solar array wall
            CreatePart(root.transform, "Optical_Tube", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.08f), new Vector3(0.20f, 0.24f, 0.20f), whiteBody, Quaternion.Euler(90f, 0f, 0f));
            CreatePart(root.transform, "Aperture_Baffle", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.30f), new Vector3(0.22f, 0.06f, 0.22f), goldAccent, Quaternion.Euler(90f, 0f, 0f));
            CreatePart(root.transform, "Solar_Sunshield_Wall", PrimitiveType.Cube, new Vector3(0f, 0f, -0.10f), new Vector3(0.48f, 0.30f, 0.02f), solarWall);

            return root.transform;
        }

        private Transform BuildEuclidModel(Transform parent)
        {
            GameObject root = new GameObject("ESA_Euclid_Telescope");
            root.transform.SetParent(parent, false);

            Material goldBus = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.90f, 0.70f, 0.32f) };
            Material darkShield = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.22f, 0.28f, 0.36f) };
            Material whiteTube = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.88f, 0.92f, 0.95f) };

            // Tall Euclid sunshield + cylindrical Korsch telescope + golden service module
            CreatePart(root.transform, "Service_Module", PrimitiveType.Cylinder, new Vector3(0f, -0.10f, 0.04f), new Vector3(0.22f, 0.10f, 0.22f), goldBus);
            CreatePart(root.transform, "Telescope_Tube", PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0.08f), new Vector3(0.16f, 0.16f, 0.16f), whiteTube);
            CreatePart(root.transform, "Sunshield_Wall", PrimitiveType.Cube, new Vector3(0f, 0.04f, -0.10f), new Vector3(0.32f, 0.44f, 0.02f), darkShield);

            return root.transform;
        }

        private Transform BuildGaiaModel(Transform parent)
        {
            GameObject root = new GameObject("ESA_Gaia_Observatory");
            root.transform.SetParent(parent, false);

            Material discMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.76f, 0.80f, 0.84f) };
            Material tentMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.28f, 0.34f, 0.40f) };
            Material goldRing = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.94f, 0.74f, 0.36f) };

            // Iconic wide 10m circular sunshield hat + octagonal payload tent
            CreatePart(root.transform, "Sunshield_Disc", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.05f), new Vector3(0.46f, 0.02f, 0.46f), discMat, Quaternion.Euler(90f, 0f, 0f));
            CreatePart(root.transform, "Payload_Tent", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.08f), new Vector3(0.22f, 0.12f, 0.22f), tentMat, Quaternion.Euler(90f, 0f, 0f));
            CreatePart(root.transform, "Thermal_Ring", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.02f), new Vector3(0.26f, 0.03f, 0.26f), goldRing, Quaternion.Euler(90f, 0f, 0f));

            return root.transform;
        }

        // =========================================================================
        // 6. SPACEX TESLA ROADSTER ("STARMAN") — LIVE OFFLINE HELIOCENTRIC ORBIT
        // =========================================================================
        private void BuildTeslaRoadster()
        {
            // Real epoch: Feb 6, 2018 20:45 UTC; orbital period = 557.1 days
            double daysSinceLaunch = (DateTime.UtcNow - new DateTime(2018, 2, 6, 20, 45, 0, DateTimeKind.Utc)).TotalDays;
            teslaMeanAnomaly = (float)(((daysSinceLaunch / 557.1) % 1.0) * Mathf.PI * 2.0);

            // Draw elliptical heliocentric orbit track (0.986 AU perihelion to 1.664 AU aphelion)
            CreateEllipticalTrack("Orbit_Tesla_Roadster", EvaluateTeslaPosition, 128, new Color(0.95f, 0.32f, 0.30f, 0.55f), 0.11f);

            GameObject root = new GameObject("Tesla_Roadster_Starman");
            root.transform.SetParent(transform, false);
            TeslaRoadster = root.transform;

            Material cherryRed = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.95f, 0.16f, 0.16f) };
            Material whiteStage = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.92f, 0.94f, 0.96f) };
            Material darkGlass = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.15f, 0.22f, 0.28f) };

            // Sleek miniature Roadster + Falcon Heavy upper stage silhouette
            CreatePart(root.transform, "UpperStage", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.35f), new Vector3(0.24f, 0.30f, 0.24f), whiteStage, Quaternion.Euler(90f, 0f, 0f));
            CreatePart(root.transform, "RoadsterChassis", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.12f), new Vector3(0.26f, 0.12f, 0.52f), cherryRed);
            CreatePart(root.transform, "Windshield", PrimitiveType.Cube, new Vector3(0f, 0.10f, 0.15f), new Vector3(0.22f, 0.08f, 0.18f), darkGlass);
            CreatePart(root.transform, "StarmanHelmet", PrimitiveType.Sphere, new Vector3(0.05f, 0.14f, 0.06f), Vector3.one * 0.09f, whiteStage);

            root.transform.localPosition = EvaluateTeslaPosition(teslaMeanAnomaly);
        }

        private Vector3 EvaluateTeslaPosition(float meanAnomalyRad)
        {
            // Map 0.986 AU -> r = 17.8 (near Earth r=18), 1.664 AU -> r = 26.8 (just past Mars r=24)
            float rPeri = 17.8f;
            float rAph = 26.8f;
            float a = (rPeri + rAph) * 0.5f;
            float c = (rAph - rPeri) * 0.5f;
            float b = Mathf.Sqrt(a * a - c * c);
            // First-order eccentric anomaly approximation
            float e = c / a;
            float E = meanAnomalyRad + e * Mathf.Sin(meanAnomalyRad);
            float x = a * Mathf.Cos(E) - c;
            float z = b * Mathf.Sin(E);
            float y = Mathf.Sin(E) * 0.65f; // 1.08° inclination
            return Quaternion.Euler(0f, 138f, 0f) * new Vector3(x, y, z);
        }

        public static string GetTeslaRoadsterTelemetry(UnitSystem units)
        {
            double days = (DateTime.UtcNow - new DateTime(2018, 2, 6, 20, 45, 0, DateTimeKind.Utc)).TotalDays;
            double orbits = days / 557.1;
            double M = (orbits % 1.0) * Math.PI * 2.0;
            double e = 0.2557;
            double aAu = 1.3249;
            double E = M + e * Math.Sin(M);
            double rAu = aAu * (1.0 - e * Math.Cos(E));
            double rKm = rAu * TravelTimeCalculator.AU_KM;
            return $"{rAu:0.00} AU from Sun ({TravelTimeCalculator.FormatRawDistance(rKm, units)}) · Orbit #{Math.Floor(orbits) + 1:0}";
        }

        // =========================================================================
        // 7. VOYAGER 1 & VOYAGER 2 — INTERSTELLAR TRAJECTORIES & LIVE DISTANCE
        // =========================================================================
        private void BuildVoyagerMissions()
        {
            // Voyager 1: ~35° north of ecliptic, beyond the Heliopause & Kuiper Belt
            Vector3 v1Dir = Quaternion.Euler(-35f, 255f, 0f) * Vector3.forward;
            Vector3 v1Pos = v1Dir * 122f;
            Voyager1 = BuildVoyagerModel("Voyager_1", v1Pos, new Color(0.96f, 0.78f, 0.36f));
            CreateTrajectoryCurve("Trajectory_Voyager_1", new Vector3[]
            {
                new Vector3(18f, 0f, 0f),
                new Vector3(-16f, 1.5f, -34f),
                new Vector3(-44f, 8f, -26f),
                v1Pos * 0.72f,
                v1Pos
            }, new Color(0.95f, 0.72f, 0.32f, 0.55f), 0.14f);

            // Voyager 2: ~48° south of ecliptic after Grand Tour (Jupiter, Saturn, Uranus, Neptune)
            Vector3 v2Dir = Quaternion.Euler(48f, 305f, 0f) * Vector3.forward;
            Vector3 v2Pos = v2Dir * 114f;
            Voyager2 = BuildVoyagerModel("Voyager_2", v2Pos, new Color(0.45f, 0.88f, 0.85f));
            CreateTrajectoryCurve("Trajectory_Voyager_2", new Vector3[]
            {
                new Vector3(18f, 0f, 0f),
                new Vector3(24f, -1f, -30f),
                new Vector3(-20f, -4f, -50f),
                new Vector3(-54f, -16f, -44f),
                v2Pos
            }, new Color(0.42f, 0.84f, 0.82f, 0.48f), 0.12f);
        }

        private Transform BuildVoyagerModel(string probeName, Vector3 localPos, Color accent)
        {
            GameObject root = new GameObject(probeName);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = localPos;
            // Point high-gain dish back toward Sun/Earth
            root.transform.LookAt(transform.position);

            Material dishMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.95f, 0.96f, 0.98f) };
            Material goldMat = new Material(Shader.Find("Unlit/Color")) { color = accent };
            Material darkMat = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.26f, 0.30f, 0.34f) };

            // High-gain parabolic dish
            CreatePart(root.transform, "HighGainDish", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.1f, 0.08f, 1.1f), dishMat, Quaternion.Euler(90f, 0f, 0f));
            // 10-sided bus
            CreatePart(root.transform, "Bus", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.32f), new Vector3(0.55f, 0.28f, 0.55f), darkMat, Quaternion.Euler(90f, 0f, 0f));
            // RTG power boom
            CreatePart(root.transform, "RTG_Boom", PrimitiveType.Cube, new Vector3(-0.75f, -0.20f, -0.35f), new Vector3(1.2f, 0.08f, 0.08f), goldMat, Quaternion.Euler(0f, 0f, 15f));
            // Long magnetometer boom
            CreatePart(root.transform, "Magnetometer_Boom", PrimitiveType.Cube, new Vector3(1.15f, 0.18f, -0.30f), new Vector3(2.1f, 0.04f, 0.04f), dishMat, Quaternion.Euler(0f, 0f, 8f));
            // Golden Record emblem
            CreatePart(root.transform, "GoldenRecord", PrimitiveType.Cylinder, new Vector3(0.28f, 0f, -0.32f), new Vector3(0.18f, 0.02f, 0.18f), goldMat, Quaternion.Euler(0f, 0f, 90f));

            return root.transform;
        }

        public static string GetVoyager1Telemetry(UnitSystem units)
        {
            double yearsSinceRef = (DateTime.UtcNow - new DateTime(2024, 8, 1, 0, 0, 0, DateTimeKind.Utc)).TotalDays / 365.25;
            double au = 164.5 + yearsSinceRef * 3.57;
            double km = au * TravelTimeCalculator.AU_KM;
            double lightHours = km / TravelTimeCalculator.C_KM_S / 3600.0;
            return $"{au:0.0} AU ({TravelTimeCalculator.FormatRawDistance(km, units)}) · {lightHours:0.1} light-hrs · Interstellar";
        }

        public static string GetVoyager2Telemetry(UnitSystem units)
        {
            double yearsSinceRef = (DateTime.UtcNow - new DateTime(2024, 8, 1, 0, 0, 0, DateTimeKind.Utc)).TotalDays / 365.25;
            double au = 137.0 + yearsSinceRef * 3.24;
            double km = au * TravelTimeCalculator.AU_KM;
            double lightHours = km / TravelTimeCalculator.C_KM_S / 3600.0;
            return $"{au:0.0} AU ({TravelTimeCalculator.FormatRawDistance(km, units)}) · {lightHours:0.1} light-hrs · Interstellar";
        }

        // =========================================================================
        // SHARED PROCEDURAL HELPERS (PARTICLE BELTS, ORBITS, PLANET TEXTURES)
        // =========================================================================
        private void BuildParticleBelt(GameObject host, int count, float minR, float maxR, float verticalSpread, Color colA, Color colB, float minSize, float maxSize, int seed)
        {
            // Single-draw-call batched 3D faceted octahedron asteroid mesh (zero ParticleSystem module dependency)
            int maxRocks = Mathf.Min(count, 1600);
            Vector3[] verts = new Vector3[maxRocks * 6];
            Color[] colors = new Color[maxRocks * 6];
            int[] tris = new int[maxRocks * 24];

            Vector3[] baseVerts =
            {
                new Vector3(0f, 1f, 0f),
                new Vector3(0f, -1f, 0f),
                new Vector3(1f, 0f, 0f),
                new Vector3(-1f, 0f, 0f),
                new Vector3(0f, 0f, 1f),
                new Vector3(0f, 0f, -1f)
            };
            int[] baseTris =
            {
                0, 4, 2,  0, 2, 5,  0, 5, 3,  0, 3, 4,
                1, 2, 4,  1, 5, 2,  1, 3, 5,  1, 4, 3
            };

            var rng = new System.Random(seed);
            for (int i = 0; i < maxRocks; i++)
            {
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float t = (float)((rng.NextDouble() + rng.NextDouble()) * 0.5);
                float r = Mathf.Lerp(minR, maxR, t);
                float y = (float)((rng.NextDouble() * 2.0 - 1.0) * verticalSpread);
                Vector3 center = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);

                float sz = Mathf.Lerp(minSize, maxSize, (float)rng.NextDouble()) * 0.55f;
                Vector3 nonUniform = new Vector3(
                    sz * Mathf.Lerp(0.7f, 1.35f, (float)rng.NextDouble()),
                    sz * Mathf.Lerp(0.6f, 1.2f, (float)rng.NextDouble()),
                    sz * Mathf.Lerp(0.7f, 1.35f, (float)rng.NextDouble()));
                Quaternion rot = Quaternion.Euler(
                    (float)(rng.NextDouble() * 360.0),
                    (float)(rng.NextDouble() * 360.0),
                    (float)(rng.NextDouble() * 360.0));
                Color rockCol = Color.Lerp(colA, colB, (float)rng.NextDouble());

                int vBase = i * 6;
                for (int v = 0; v < 6; v++)
                {
                    verts[vBase + v] = center + rot * Vector3.Scale(baseVerts[v], nonUniform);
                    colors[vBase + v] = rockCol;
                }
                int tBase = i * 24;
                for (int k = 0; k < 24; k++)
                {
                    tris[tBase + k] = vBase + baseTris[k];
                }
            }

            Mesh mesh = new Mesh
            {
                name = host.name + "_Mesh",
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
                vertices = verts,
                colors = colors,
                triangles = tris
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            MeshFilter mf = host.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = host.AddComponent<MeshRenderer>();
            Material mat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color")) { color = Color.white };
            mr.sharedMaterial = mat;
        }

        private void CreateLocalOrbitRing(Transform parent, string name, float radius, Quaternion planeRot, Color color, float width)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            LineRenderer lr = obj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            int segs = 96;
            lr.positionCount = segs;
            lr.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = Color.white };
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = width;
            lr.endWidth = width;
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                lr.SetPosition(i, planeRot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }

        private void CreateEllipticalTrack(string name, Func<float, Vector3> evaluator, int segs, Color color, float width)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            LineRenderer lr = obj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = segs;
            lr.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = Color.white };
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = width;
            lr.endWidth = width;
            for (int i = 0; i < segs; i++)
            {
                lr.SetPosition(i, evaluator((i / (float)segs) * Mathf.PI * 2f));
            }
        }

        private void CreateTrajectoryCurve(string name, Vector3[] controlPoints, Color color, float width)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            LineRenderer lr = obj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = false;
            int samples = 48;
            lr.positionCount = samples;
            lr.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = Color.white };
            lr.startColor = new Color(color.r, color.g, color.b, color.a * 0.25f);
            lr.endColor = color;
            lr.startWidth = width * 0.6f;
            lr.endWidth = width;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                lr.SetPosition(i, EvaluateCatmullRom(controlPoints, t));
            }
        }

        private static Vector3 EvaluateCatmullRom(Vector3[] pts, float t)
        {
            int n = pts.Length - 1;
            float scaled = Mathf.Clamp01(t) * n;
            int seg = Mathf.Min(Mathf.FloorToInt(scaled), n - 1);
            float u = scaled - seg;
            Vector3 p0 = pts[Mathf.Max(seg - 1, 0)];
            Vector3 p1 = pts[seg];
            Vector3 p2 = pts[Mathf.Min(seg + 1, n)];
            Vector3 p3 = pts[Mathf.Min(seg + 2, n)];
            return 0.5f * ((2f * p1) + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (-p0 + 3f * p1 - 3f * p2 + p3) * u * u * u);
        }

        private static void CreatePart(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, Quaternion? localRot = null)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            if (localRot.HasValue) part.transform.localRotation = localRot.Value;
            Destroy(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Texture2D CreateSoftDotTexture()
        {
            int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2f - 1f;
                    float dy = (y + 0.5f) / s * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePlanetTexture(Color baseCol, Color darkCol, Color lightCol, int seed, bool banded, bool polarCaps = false)
        {
            int w = 256, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, true);
            float ox = seed * 17.3f;
            float oy = seed * 31.7f;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float lat = Mathf.Abs(v - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float angle = u * Mathf.PI * 2f;
                    float nx = Mathf.Cos(angle) * 2.2f + ox;
                    float nz = Mathf.Sin(angle) * 2.2f + oy;
                    float n1 = Mathf.PerlinNoise(nx, v * (banded ? 11f : 4.5f) + oy);
                    float n2 = Mathf.PerlinNoise(nx * 2.5f + 5f, v * (banded ? 22f : 9f) + ox);
                    float f = banded ? (n1 * 0.72f + n2 * 0.28f) : (n1 * 0.6f + n2 * 0.4f);
                    Color c = f < 0.5f ? Color.Lerp(darkCol, baseCol, f * 2f) : Color.Lerp(baseCol, lightCol, (f - 0.5f) * 2f);
                    if (polarCaps && lat > 0.84f)
                    {
                        c = Color.Lerp(c, new Color(0.92f, 0.93f, 0.95f), (lat - 0.84f) / 0.16f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        private Transform FindChildByName(string exactName)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(t.name, exactName, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }
    }
}
