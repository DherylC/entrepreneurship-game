using UnityEngine;

// Single source of truth for the town centre in MapPlacement. Every system that needs the
// centre reads these values, so a stale transform or a mis-dragged Inspector reference can
// never put the zone rings or the proximity math back at the old quadrant position.
public static class MapLayout
{
    public const float CityCenterX = 330f;
    public const float CityCenterZ = 300f;

    public static Vector2 CityCenterXZ => new Vector2(CityCenterX, CityCenterZ);

    public static Vector3 CityCenterAtHeight(float y) => new Vector3(CityCenterX, y, CityCenterZ);

    // Samples the shared terrain at the centre. Include the terrain's own Y so this stays
    // correct even if the terrain object is ever moved vertically.
    public static float CityCenterGroundHeight(Terrain terrain)
    {
        if (terrain == null) return 0f;
        return terrain.SampleHeight(new Vector3(CityCenterX, 0f, CityCenterZ)) + terrain.transform.position.y;
    }
}
