using UnityEngine;

public class MapSetup : MonoBehaviour
{
    public Terrain terrain;
    public Transform cityCenter;

    [Header("City center placement")]
    [Tooltip("On = use the exact X/Z below and sample Y from the terrain. Off = use the old quadrant logic.")]
    public bool useFixedCityCenter = true;
    public Vector2 fixedCityCenterXZ = new Vector2(330f, 300f); // world X/Z AFTER the terrain is centered at the origin

    public enum Quadrant { NorthEast, NorthWest, SouthEast, SouthWest }
    public Quadrant cityQuadrant = Quadrant.NorthEast; // only used when useFixedCityCenter is off

    void Awake()
    {
        CenterTerrainAtOrigin();
        PositionCityCenter();
    }

    void CenterTerrainAtOrigin()
    {
        Vector3 size = terrain.terrainData.size;
        terrain.transform.position = new Vector3(-size.x / 2f, 0f, -size.z / 2f);
        // World (0,0) is now the terrain's exact center - it spans from (-sizeX/2, -sizeZ/2) to (+sizeX/2, +sizeZ/2).
    }

    void PositionCityCenter()
    {
        // Always use the shared constant. The old toggle/quadrant fields are kept in the scene
        // only for serialization compatibility and are deliberately ignored here.
        if (cityCenter == null)
        {
            Debug.LogError("MapSetup: City Center reference is missing.", this);
            return;
        }

        Vector3 size = terrain.terrainData.size;
        Vector3 origin = terrain.transform.position;
        float x = MapLayout.CityCenterX;
        float z = MapLayout.CityCenterZ;

        if (x < origin.x || x > origin.x + size.x || z < origin.z || z > origin.z + size.z)
            Debug.LogWarning($"CityCenter ({x}, {z}) is outside the terrain bounds. SampleHeight will return 0 there.", this);

        cityCenter.position = MapLayout.CityCenterAtHeight(MapLayout.CityCenterGroundHeight(terrain));
    }
}