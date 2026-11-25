using System.Collections.Generic;
using UnityEngine;

public static class TerrainTreeClearer
{
    // Prepares the ground under a freshly placed store. In one pass it removes terrain trees,
    // terrain details (grass AND mesh details such as painted rocks) inside `radius`, then levels
    // the heightmap to the store's own height inside `flattenRadius` with a soft edge so the
    // terrain cannot poke through the floor of the building.
    //
    // Every edit is made on a runtime clone of TerrainData, so the shared asset used by
    // MapPlacement is never modified and everything is restored when Play stops.
    //
    // Returns the number of tree instances removed. Detail cells and heightmap edits are not
    // included in that count.
    public static int Clear(Terrain terrain, Vector3 center, float radius, float flattenRadius = 0f)
    {
        if (terrain == null || radius <= 0f) return 0;

        UseRuntimeCopy(terrain);
        TerrainData data = terrain.terrainData;
        if (data == null) return 0;

        Vector3 size = data.size;
        Vector3 origin = terrain.transform.position;

        int treesRemoved = RemoveTrees(data, origin, size, center, radius);
        RemoveDetails(data, origin, size, center, radius);

        if (flattenRadius > 0f)
            Flatten(data, origin, size, center, Mathf.Min(flattenRadius, radius));

        return treesRemoved;
    }

    // Trees (and any rock prefabs painted through the Terrain's Trees tab) live in treeInstances.
    // Positions are normalised 0-1 across the terrain, so convert to world X/Z before testing distance.
    static int RemoveTrees(TerrainData data, Vector3 origin, Vector3 size, Vector3 center, float radius)
    {
        TreeInstance[] all = data.treeInstances;
        if (all == null || all.Length == 0) return 0;

        float sqrRadius = radius * radius;
        var kept = new List<TreeInstance>(all.Length);

        foreach (TreeInstance tree in all)
        {
            float dx = origin.x + tree.position.x * size.x - center.x;
            float dz = origin.z + tree.position.z * size.z - center.z;

            if (dx * dx + dz * dz > sqrRadius) kept.Add(tree);
        }

        int removed = all.Length - kept.Count;
        if (removed > 0) data.treeInstances = kept.ToArray();
        return removed;
    }

    // Grass and mesh details (the usual way rocks are painted) are stored as one int density map
    // per detail prototype. We only touch the rectangular block that can intersect the radius.
    static void RemoveDetails(TerrainData data, Vector3 origin, Vector3 size, Vector3 center, float radius)
    {
        DetailPrototype[] prototypes = data.detailPrototypes;
        int res = data.detailResolution;
        if (prototypes == null || prototypes.Length == 0 || res <= 0) return;

        GetCellBounds(origin, size, center, radius, res, out int xMin, out int xMax, out int zMin, out int zMax);
        int width = xMax - xMin + 1;
        int height = zMax - zMin + 1;
        if (width <= 0 || height <= 0) return;

        float sqrRadius = radius * radius;

        for (int layer = 0; layer < prototypes.Length; layer++)
        {
            int[,] map = data.GetDetailLayer(xMin, zMin, width, height, layer);
            bool changed = false;

            for (int z = 0; z < height; z++)
            {
                float wz = origin.z + ((zMin + z + 0.5f) / res) * size.z;

                for (int x = 0; x < width; x++)
                {
                    if (map[x, z] == 0) continue;

                    float wx = origin.x + ((xMin + x + 0.5f) / res) * size.x;
                    float dx = wx - center.x;
                    float dz = wz - center.z;

                    if (dx * dx + dz * dz <= sqrRadius)
                    {
                        map[x, z] = 0;
                        changed = true;
                    }
                }
            }

            if (changed) data.SetDetailLayer(xMin, zMin, layer, map);
        }
    }

    // Levels the heightmap to `center.y` (the height the store was spawned at). The middle of the
    // pad is perfectly flat; the last 40 percent of the radius blends back into the original
    // height so there is no visible crater edge.
    static void Flatten(TerrainData data, Vector3 origin, Vector3 size, Vector3 center, float flatRadius)
    {
        int res = data.heightmapResolution;
        if (res <= 1) return;

        GetCellBounds(origin, size, center, flatRadius, res, out int xMin, out int xMax, out int zMin, out int zMax);
        int width = xMax - xMin + 1;
        int height = zMax - zMin + 1;
        if (width <= 0 || height <= 0) return;

        float target = Mathf.Clamp01((center.y - origin.y) / size.y); // world height -> normalised 0-1
        float inner = flatRadius * 0.6f;
        float[,] heights = data.GetHeights(xMin, zMin, width, height);

        for (int z = 0; z < height; z++)
        {
            float wz = origin.z + ((float)(zMin + z) / (res - 1)) * size.z;

            for (int x = 0; x < width; x++)
            {
                float wx = origin.x + ((float)(xMin + x) / (res - 1)) * size.x;
                float dx = wx - center.x;
                float dz = wz - center.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);

                if (dist >= flatRadius) continue;

                float t = 1f - Mathf.InverseLerp(inner, flatRadius, dist);
                heights[x, z] = Mathf.Lerp(heights[x, z], target, t);
            }
        }

        data.SetHeights(xMin, zMin, heights);
    }

    // Converts a world-space circle into a clamped rectangular range of terrain cells.
    static void GetCellBounds(Vector3 origin, Vector3 size, Vector3 center, float radius, int res,
        out int xMin, out int xMax, out int zMin, out int zMax)
    {
        int cx = Mathf.FloorToInt(((center.x - origin.x) / size.x) * res);
        int cz = Mathf.FloorToInt(((center.z - origin.z) / size.z) * res);
        int span = Mathf.CeilToInt((radius / Mathf.Min(size.x, size.z)) * res) + 1;

        xMin = Mathf.Clamp(cx - span, 0, res - 1);
        xMax = Mathf.Clamp(cx + span, 0, res - 1);
        zMin = Mathf.Clamp(cz - span, 0, res - 1);
        zMax = Mathf.Clamp(cz + span, 0, res - 1);
    }

    // Works on a runtime clone of the TerrainData, never the shared asset. In the Editor, editing
    // terrain.terrainData while playing edits the asset on disk, so the trees would stay deleted
    // forever in MapPlacement too. The clone is discarded when Play stops.
    static void UseRuntimeCopy(Terrain terrain)
    {
        if (terrain.terrainData.name.EndsWith("(Clone)")) return; // already swapped by an earlier call

        TerrainData copy = Object.Instantiate(terrain.terrainData);
        terrain.terrainData = copy;

        TerrainCollider terrainCollider = terrain.GetComponent<TerrainCollider>();
        if (terrainCollider != null) terrainCollider.terrainData = copy; // keep collider and visual data in sync
    }
}
