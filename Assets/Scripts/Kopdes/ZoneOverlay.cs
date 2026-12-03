using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class ZoneOverlay : MonoBehaviour
{
    [Tooltip("The zones only exist in this scene. In any other scene this object removes itself.")]
    public string onlyInScene = "MapPlacement";

    public Transform cityCenter;
    [Tooltip("Used only if City Center is not wired. X/Z are world coordinates after MapSetup centers the terrain.")]
    public Vector2 fallbackCenterXZ = new Vector2(330f, 300f);

    public float mainRoadRadius = 140f; // must match PlacementController's value
    public float midRangeRadius = 400f; // must match PlacementController's value
    public float outerRadius = 756f;    // visual extent of the green "Remote" zone

    public Material redZoneMaterial;
    public Material yellowZoneMaterial;
    public Material greenZoneMaterial;

    [Header("Terrain-hugging overlay")]
    [Tooltip("Leave empty to use Terrain.activeTerrain; MapPlacement normally has one.")]
    public Terrain terrain;
    [Tooltip("Small lift above the sampled ground height, so the zones read like a terrain texture.")]
    public float heightOffset = 0.08f;
    public int segments = 96;     // vertices around each circle
    public int radialSteps = 8;   // rows across each ring, so it follows hills

    GameObject redZone, yellowZone, greenZone;
    readonly List<Material> runtimeMaterials = new();
    readonly List<Mesh> runtimeMeshes = new();
    Vector2 centerXZ;

    void Start()
    {
        if (SceneManager.GetActiveScene().name != onlyInScene)
        {
            Destroy(gameObject);
            return;
        }

        if (terrain == null) terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("ZoneOverlay: no Terrain found, cannot build the zone overlay.", this);
            return;
        }

        // Rings use the single authoritative centre, never a scene transform that could be stale.
        centerXZ = MapLayout.Center;
        Debug.Log($"[ZoneOverlay] Rings centred at {centerXZ} with radii {mainRoadRadius}/{midRangeRadius}/{outerRadius}");

        // Keep the rings inside the terrain so height sampling never falls off the edge.
        Vector3 size = terrain.terrainData.size;
        Vector3 origin = terrain.transform.position;
        float maxRadius = Mathf.Min(
            Mathf.Min(centerXZ.x - origin.x, origin.x + size.x - centerXZ.x),
            Mathf.Min(centerXZ.y - origin.z, origin.z + size.z - centerXZ.y)) - 1f;
        maxRadius = Mathf.Max(0f, maxRadius);

        float outer = Mathf.Min(outerRadius, maxRadius);
        float mid = Mathf.Min(midRangeRadius, outer);
        float main = Mathf.Min(mainRoadRadius, mid);

        // Non-overlapping rings: each colour occupies its own band, so nothing blends into mud
        // and no flat cylinder can slice through the hills any more.
        greenZone = CreateZone("GreenZone (Remote)", mid, outer, greenZoneMaterial, heightOffset);
        yellowZone = CreateZone("YellowZone (Midrange)", main, mid, yellowZoneMaterial, heightOffset + 0.02f);
        redZone = CreateZone("RedZone (MainRoad)", 0f, main, redZoneMaterial, heightOffset + 0.04f);
    }

    GameObject CreateZone(string name, float inner, float outer, Material source, float lift)
    {
        // Do NOT parent under this transform: in MapPlacement this script sits on CityCenter,
        // and the mesh vertices below are already in world space. A parent would translate them twice.
        var go = new GameObject(name);

        Mesh mesh = BuildRingMesh(inner, outer, lift);
        runtimeMeshes.Add(mesh);

        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = PrepareMaterial(source);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go;
    }

    // Samples the terrain at every vertex, so the ring drapes over hills and dips instead of
    // being a flat disc at a single Y. Winding is set so the surface faces upward.
    Mesh BuildRingMesh(float inner, float outer, float lift)
    {
        int seg = Mathf.Max(8, segments);
        int rows = Mathf.Max(2, radialSteps + 1);
        var verts = new Vector3[seg * rows];
        var tris = new List<int>(seg * (rows - 1) * 6);

        for (int r = 0; r < rows; r++)
        {
            float radius = Mathf.Lerp(inner, outer, (float)r / (rows - 1));
            for (int s = 0; s < seg; s++)
            {
                float angle = (float)s / seg * Mathf.PI * 2f;
                float x = centerXZ.x + Mathf.Cos(angle) * radius;
                float z = centerXZ.y + Mathf.Sin(angle) * radius;
                float y = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;

                // The tiny per-row lift stops adjacent rows z-fighting on near-flat ground.
                verts[r * seg + s] = new Vector3(x, y + lift + r * 0.001f, z);
            }
        }

        for (int r = 0; r < rows - 1; r++)
        {
            for (int s = 0; s < seg; s++)
            {
                int next = (s + 1) % seg;
                int a = r * seg + s;       // inner ring, this angle
                int b = r * seg + next;    // inner ring, next angle
                int c = (r + 1) * seg + s; // outer ring, this angle
                int d = (r + 1) * seg + next;

                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }

        var mesh = new Mesh { name = "ZoneOverlayRing" };
        mesh.vertices = verts;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Clone the authored material and force transparent overlay settings at runtime, so the
    // source material asset is never modified and the zones never write depth over the terrain.
    Material PrepareMaterial(Material source)
    {
        Material m;
        bool urp = source != null && source.shader != null &&
                   (source.shader.name.Contains("Universal Render Pipeline") || source.shader.name.Contains("URP"));

        if (urp)
        {
            m = new Material(source); // keep any authored URP texture/colour
        }
        else
        {
            // Built-in shaders have no _Surface/_BaseColor, so transparent settings would do nothing.
            // Rebuild the overlay with URP Unlit and copy the authored colour over.
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            m = new Material(shader);
            Color c = source != null && source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor")
                    : (source != null ? source.color : Color.white);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else m.color = c;
        }

        ForceTransparent(m);
        runtimeMaterials.Add(m);
        return m;
    }

    static void ForceTransparent(Material m)
    {
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    public void SetVisible(bool visible)
    {
        if (redZone != null) redZone.SetActive(visible);
        if (yellowZone != null) yellowZone.SetActive(visible);
        if (greenZone != null) greenZone.SetActive(visible);
    }

    void OnDestroy()
    {
        foreach (Material m in runtimeMaterials) if (m != null) Destroy(m);
        foreach (Mesh m in runtimeMeshes) if (m != null) Destroy(m);
    }
}
