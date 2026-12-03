using UnityEngine;

// Owns the terrain centering and the CityCenter marker in MapPlacement. Everything here is
// driven from MapLayout.Center, never from the marker's serialized transform, so a stale scene
// cannot put it at the old terrain-relative coordinates.
public class MapSetup : MonoBehaviour
{
    public Terrain terrain;
    public Transform cityCenter;

    void Awake() => Apply();

    // Re-apply once more after Awake, in case anything else touched the marker between phases.
    void Start() => Apply();

    void Apply()
    {
        if (terrain == null)
        {
            Debug.LogError("[MapSetup] Terrain reference is missing.", this);
            return;
        }

        Vector3 size = terrain.terrainData.size;
        terrain.transform.position = new Vector3(-size.x / 2f, 0f, -size.z / 2f);

        // Now that the terrain is centred, derive the town centre from its real bounds.
        MapLayout.SetCenterFromTerrain(terrain);

        if (cityCenter == null)
        {
            Debug.LogError("[MapSetup] CityCenter reference is missing.", this);
            return;
        }

        // A stale scene may still have the marker parented under the terrain; that turns a world
        // position of 330/300 into a local position of 880/800. Remove the parent unconditionally.
        if (cityCenter.parent != null)
            cityCenter.SetParent(null, true);

        cityCenter.position = MapLayout.WorldPosition(terrain);

        Debug.Log($"[MapSetup] centre={MapLayout.Center}, parent={(cityCenter.parent != null ? cityCenter.parent.name : "none")}, " +
                  $"local={cityCenter.localPosition}, world={cityCenter.position}");
    }
}
