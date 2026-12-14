using UnityEngine;

namespace CosmicZoom
{
    /// <summary>
    /// Renders luminous, high-contrast scientific orbital trajectory tracks for Earth,
    /// Jupiter, Saturn, and Neptune around the Sun.
    /// </summary>
    [ExecuteAlways]
    public class SolarSystemOrbits : MonoBehaviour
    {
        private void OnEnable()
        {
            if (transform.childCount == 0)
            {
                BuildAllOrbits();
            }
        }

        private void Start()
        {
            if (transform.childCount == 0)
            {
                BuildAllOrbits();
            }
        }

        private void BuildAllOrbits()
        {
            CreateOrbitTrack("Orbit_Mercury_0.39AU", 9.0f, new Color(0.68f, 0.66f, 0.64f, 0.28f), 0.06f);
            CreateOrbitTrack("Orbit_Venus_0.72AU", 13.0f, new Color(0.92f, 0.78f, 0.50f, 0.30f), 0.07f);
            CreateOrbitTrack("Orbit_Earth_1AU", 18.0f, new Color(0.22f, 0.65f, 0.98f, 0.42f), 0.09f);
            CreateOrbitTrack("Orbit_Mars_1.52AU", 24.0f, new Color(0.86f, 0.42f, 0.28f, 0.32f), 0.08f);
            CreateOrbitTrack("Orbit_Jupiter_5AU", 38.0f, new Color(0.95f, 0.80f, 0.35f, 0.35f), 0.10f);
            CreateOrbitTrack("Orbit_Saturn_9AU", 54.0f, new Color(0.90f, 0.75f, 0.50f, 0.35f), 0.12f);
            CreateOrbitTrack("Orbit_Uranus_19AU", 69.0f, new Color(0.50f, 0.85f, 0.92f, 0.32f), 0.12f);
            CreateOrbitTrack("Orbit_Neptune_30AU", 88.0f, new Color(0.24f, 0.56f, 0.96f, 0.35f), 0.14f);
            CreateOrbitTrack("Orbit_Pluto_39AU", 98.0f, new Color(0.72f, 0.66f, 0.60f, 0.22f), 0.10f, 6.5f);
        }

        private void CreateOrbitTrack(string name, float radius, Color color, float width, float yTiltAmplitude = 0f)
        {
            GameObject trackObj = new GameObject(name);
            trackObj.transform.SetParent(transform);
            trackObj.transform.localPosition = Vector3.zero;

            LineRenderer line = trackObj.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            int segments = 128;
            line.positionCount = segments;

            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            // Vertex colors already supply opacity. Tinting the material again squares
            // the alpha and makes the orbit paths almost invisible.
            Material mat = new Material(shader) { color = Color.white };
            line.sharedMaterial = mat;
            line.startColor = color;
            line.endColor = color;

            line.startWidth = width;
            line.endWidth = width;

            Vector3[] positions = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2.0f;
                float y = yTiltAmplitude > 0f ? Mathf.Sin(angle) * yTiltAmplitude : 0f;
                positions[i] = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            }
            line.SetPositions(positions);
        }
    }
}
