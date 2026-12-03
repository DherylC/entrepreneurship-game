using UnityEngine;

// The one and only town-centre definition. It is derived from the terrain's real bounds after
// MapSetup has centred the terrain, so the city sits in the middle of the map even if the terrain
// size changes. Only MapSetup writes it; every other script reads Center.
public static class MapLayout
{
    static Vector2 center = Vector2.zero;

    public static Vector2 Center => center;

    // Called by MapSetup once, immediately after the terrain has been moved to the origin.
    public static void SetCenterFromTerrain(Terrain terrain)
    {
        if (terrain == null)
        {
            center = Vector2.zero;
            return;
        }

        Vector3 size = terrain.terrainData.size;
        Vector3 origin = terrain.transform.position;
        center = new Vector2(origin.x + size.x * 0.5f, origin.z + size.z * 0.5f);
    }

    // World position of the centre on the terrain, including the terrain object's own Y offset.
    public static Vector3 WorldPosition(Terrain terrain)
    {
        float y = terrain != null
            ? terrain.SampleHeight(new Vector3(center.x, 0f, center.y)) + terrain.transform.position.y
            : 0f;
        return new Vector3(center.x, y, center.y);
    }
}
