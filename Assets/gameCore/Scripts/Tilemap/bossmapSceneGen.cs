using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Tilemaps;

public class bossmapSceneGen : MonoBehaviour
{
    [Header("Grid")]
    public int width = 75;
    public int height = 75;
    public Vector3Int origin = Vector3Int.zero;

    [Header("Tiles")]
    public Tilemap targetTilemap;
    public TileBase floorTile;
    public TileBase wallTile;
    public Tilemap portalmap;
    public Tilemap wallTilemap;
 
    public int portalSize;
    public List<TileBase> portalDirVariants;
    public List<TileBase> exitPortalDirVariants;

    [Header("Generation Parameters")]
    public int waypointCount = 6;
    public int roomWalkSteps = 180;
    public int corridorRadius = 0;
    [Range(0, 1)]
    public float internalWallChance = 0.05f;
    public bool randomizeSeed = false;
    public int seed = 1383357328;
    public bool generateOnStart = true;
    public int currentseed;
    private List<Vector2Int> wpp;
    public Vector3Int tilepos; //debuggo

    // internal
    private bool[,] map; // true = floor
    private System.Random rng;
    private static readonly Vector2Int[] Neighbors8 = new[]
    {
        new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1),
        new Vector2Int(1,1), new Vector2Int(-1,1), new Vector2Int(1,-1), new Vector2Int(-1,-1)
    };

    void Start()
    {
        if (generateOnStart) Generate();
    }

    [ContextMenu("Generate Room")]
    public void Generate()
    {
        int actualSeed = randomizeSeed ? Environment.TickCount : seed;
        if (PersistentObjectsManager.LastPortalData.DRseed != 0)
        {
            actualSeed = PersistentObjectsManager.LastPortalData.DRseed;
            Debug.Log($"[bossmapSceneGen] Reusing dungeon seed {actualSeed}");
        }
        else
        {
            actualSeed = randomizeSeed ? Environment.TickCount : seed;
            PersistentObjectsManager.LastPortalData.DRseed = actualSeed;
            Debug.Log($"[bossmapSceneGen] New dungeon seed {actualSeed}");
        }
        currentseed = actualSeed;
        rng = new System.Random(actualSeed);

       

        (Vector3Int randospwnpoint,int side) = TileDataSO.poortalpointSpawn(width, height);
        PersistentObjectsManager.LastPortalData.SetSpawn(randospwnpoint);
        PersistentObjectsManager.LastPortalData.SetOffsetSpawn(randospwnpoint, side);
        InitializeMap();
        Vector3Int spawnpoint = PersistentObjectsManager.LastPortalData.SpawnPoint;
        Debug.Log("spawnpoint: " + spawnpoint);
        Vector2Int spawnLocal = new Vector2Int(spawnpoint.x, spawnpoint.y);

        
        //portalplacement
        if (portalmap !=null) //&& TileManager.Instance.PortalTilemap != null     -> need fixing later d pa nakakabit sa tilemanager
        {
            Vector3Int start = PersistentObjectsManager.LastPortalData.SpawnPoint;
            bool horizontal = (start.y == 0 || start.y == height - 1);

            for (int i = 0; i < portalSize; i++)
            {
                Vector3Int tilePos = start;
                if (horizontal)
                    tilePos.x += i - portalSize / 2;
                else
                    tilePos.y += i - portalSize / 2;
                portalmap.SetTile(tilePos, portalDirVariants[side]);

            }
        }

        List<Vector2Int> waypoints = PickRandomWaypoints(waypointCount, spawnLocal);
        wpp = waypoints;
        Vector2Int end = toFarthestWaypoint(spawnLocal);
        List<Vector2Int> ordered = BuildVisitOrder(spawnLocal, waypoints, end);
        List<Vector2Int> backbone = BuildBackbonePath(spawnLocal, ordered);
        CarveList(backbone);
        foreach (var wp in waypoints)
            RandomWalkCarve(wp, roomWalkSteps);




        if (corridorRadius > 0) Dilate(corridorRadius);
        CarveSafeZone(spawnpoint, 3);
        HashSet<Vector2Int> internalWalls = new HashSet <Vector2Int>();
        internalWalls.Add(spawnLocal);
        foreach(var b in backbone) internalWalls.Add(b);
        foreach(var wp in waypoints) internalWalls.Add(wp);
        for(int x = 1; x < width-1; x++)
            for(int y=1; y<height-1; y++)
            {
                var cell = new Vector2Int(x, y);
                if (!map[x, y]) continue;
                if (Vector2Int.Distance(cell, spawnLocal) < 3) continue;
                if (internalWalls.Contains(cell)) continue;
                if (rng.NextDouble() < internalWallChance) map[x, y] = false; //false is wolls
            }


        Vector2Int exitarget = backbone[backbone.Count - 1];
        int exitside = 0;
        int distBottom = exitarget.y;
        int distTop = height - 1 - exitarget.y;
        int distLeft = exitarget.x;
        int distRight = width - 1 - exitarget.x;

        int closestDist = Mathf.Min(distBottom, distTop, distLeft, distRight);
        if (closestDist == distBottom) exitside = 0;
        else if (closestDist == distTop) exitside = 1;
        else if (closestDist == distLeft) exitside = 2;
        else if (closestDist == distRight) exitside = 3;
        Debug.Log("exit side: " + exitside + " for exit target" + exitarget);

        Vector3Int exitSpawn = new Vector3Int(exitarget.x, exitarget.y, 0);
        switch (exitside)
        {
            case 0: exitSpawn.y = 0; break;
            case 1: exitSpawn.y = height - 1; break;
            case 2: exitSpawn.x = 0; break;
            case 3: exitSpawn.x = width - 1; break;
        }

        if (portalmap != null && exitPortalDirVariants != null && exitPortalDirVariants.Count > exitside)
        {
            bool horizontal = (exitSpawn.y == 0 || exitSpawn.y == height - 1);

            for (int i = 0; i < portalSize; i++)
            {
                Vector3Int tilePos = exitSpawn;
                if (horizontal)
                    tilePos.x += i - portalSize / 2;
                else
                    tilePos.y += i - portalSize / 2;

                // if walkable under portal
                if (InBounds(new Vector2Int(tilePos.x, tilePos.y)))
                    map[tilePos.x, tilePos.y] = true;

                portalmap.SetTile(tilePos, exitPortalDirVariants[exitside]); // isPortal
                tilepos = tilePos; //debuggo
            }
        }
        CarveSafeZone(exitSpawn, 6);
        // paint 
        PaintToTilemap();
        PaintWalls();

        if (TileManager.Instance != null)
        {
            TileManager.Instance.rebuildTiledata();
            TileManager.Instance.rebuildTileinstancse();
        }
        // need fixing
        Vector3Int spawnCell = ToCell(spawnLocal);
        if (targetTilemap != null)
            targetTilemap.SetTile(spawnCell, floorTile);

        //PersistentObjectsManager.LastPortalData.SetSpawn(spawnCell);

        //if (PersistentGameManager.Instance != null)
        //{
        //    PersistentGameManager.Instance.transform.position = targetTilemap.GetCellCenterWorld(spawnCell);
        //    PersistentGameManager.Instance.SendMessage("UpdateSceneReferences", SendMessageOptions.DontRequireReceiver);
        //}


      

        //if (EnemyManager.instance != null)
        //{
        //    EnemyManager.instance.t = targetTilemap;
        //    EnemyManager.instance.CheckAndSpawnEnemies();
        //}

        //Debug.Log($"[bossmapSceneGen] Generated map {width}x{height} seed={actualSeed}");
    }

    private void InitializeMap()
    {
        map = new bool[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                map[x, y] = false;
    }
    private void CarveSafeZone(Vector3Int portal, int radius )
    {
        for (int dx = -radius; dx <= radius; dx++)
            for (int dy = -radius; dy <= radius; dy++)
            {
                int nx = portal.x + dx;
                int ny = portal.y + dy;
                if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                    map[nx, ny] = true; 
            }
    }
    private Vector2Int toFarthestWaypoint(Vector2Int spawn)
    {
        Vector2Int brst = new Vector2Int();
        float bestDist = 0f;
        foreach(var wp in wpp)
        {
            float d = Vector2Int.Distance(spawn, wp);
            if (d > bestDist)
            {
                bestDist = d;
                brst = wp;
            }
        }
        return brst;
    }


    private List<Vector2Int> PickRandomWaypoints(int count, Vector2Int spawnLocal)
    {
        var pts = new List<Vector2Int>();
        int attempts = 0;
        while (pts.Count < count && attempts < count * 10)
        {
            attempts++;
            var p = new Vector2Int(rng.Next(1, width - 1), rng.Next(1, height - 1));
            if (!pts.Contains(p) && p != spawnLocal) pts.Add(p);
        }
        return pts;
    }

    private List<Vector2Int> BuildVisitOrder(Vector2Int start, List<Vector2Int> pts, Vector2Int end)
    {
        var remaining = new List<Vector2Int>(pts);
        var order = new List<Vector2Int>();
        Vector2Int cur = start;
        while (remaining.Count > 0)
        {
            int bestIdx = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < remaining.Count; i++)
            {
                float d = (remaining[i] - cur).sqrMagnitude;
                if (d < bestDist) { bestDist = d; bestIdx = i; }
            }
            cur = remaining[bestIdx];
            order.Add(cur);
            remaining.RemoveAt(bestIdx);
        }

        // make sure end is last in order
        if (order.Count > 0 && !order[order.Count - 1].Equals(end))
        {
            if (order.Contains(end))
            {
                order.Remove(end);
                order.Add(end);
            }
        }
        return order;
    }

    private List<Vector2Int> BuildBackbonePath(Vector2Int spawnLocal, List<Vector2Int> orderedWaypoints)
    {
        var full = new List<Vector2Int>();
        Vector2Int current = spawnLocal;
        full.Add(current);
        foreach (var w in orderedWaypoints)
        {
            var seg = FindPathGrid(current, w);
            if (seg == null || seg.Count == 0)
            {
                seg = BresenhamLine(current, w);
            }
            // append (skip duplicate first)
            for (int i = 1; i < seg.Count; i++) full.Add(seg[i]);
            current = w;
        }
        return full;
    }

    private List<Vector2Int> FindPathGrid(Vector2Int start, Vector2Int goal)
    {
        if (!InBounds(start) || !InBounds(goal)) return null;
        if (start == goal) return new List<Vector2Int> { start };

        var open = new HashSet<Vector2Int> { start };
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var gScore = new Dictionary<Vector2Int, float> { [start] = 0f };
        var fScore = new Dictionary<Vector2Int, float> { [start] = Heuristic(start, goal) };

        while (open.Count > 0)
        {
            Vector2Int current = default(Vector2Int);
            float bestF = float.MaxValue;
            foreach (var node in open)
            {
                float f = fScore.ContainsKey(node) ? fScore[node] : float.MaxValue;
                if (f < bestF) { bestF = f; current = node; }
            }

            if (current == goal)
                return ReconstructPath(cameFrom, current);

            open.Remove(current);

            foreach (var off in Neighbors8)
            {
                var neighbor = current + off;
                if (!InBounds(neighbor)) continue;

                float cost = (off.x != 0 && off.y != 0) ? 1.41421356f : 1f;
                float tentativeG = gScore[current] + cost;

                if (!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor])
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    fScore[neighbor] = tentativeG + Heuristic(neighbor, goal);
                    open.Add(neighbor);
                }
            }
        }

        return null; // no path
    }

    private float Heuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)); // Chebyshev
    }

    private List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current)
    {
        var path = new List<Vector2Int> { current };
        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Insert(0, current);
        }
        return path;
    }

    private List<Vector2Int> BresenhamLine(Vector2Int a, Vector2Int b)
    {
        var p = new Vector2Int(a.x, a.y);
        var line = new List<Vector2Int> { p };
        while (p != b)
        {
            p.x += Math.Sign(b.x - p.x);
            p.y += Math.Sign(b.y - p.y);
            line.Add(new Vector2Int(p.x, p.y));
        }
        return line;
    }

    private void CarveList(List<Vector2Int> cells)
    {
        foreach (var c in cells) if (InBounds(c)) map[c.x, c.y] = true;
    }

    private void RandomWalkCarve(Vector2Int start, int steps)
    {
        var cur = new Vector2Int(start.x, start.y);
        if (!InBounds(cur)) return;
        map[cur.x, cur.y] = true;
        for (int i = 0; i < steps; i++)
        {
            var d = Neighbors8[rng.Next(Neighbors8.Length)];
            cur += d;
            cur.x = Mathf.Clamp(cur.x, 1, width - 2);
            cur.y = Mathf.Clamp(cur.y, 1, height - 2);
            map[cur.x, cur.y] = true;
        }
    }

    private void Dilate(int radius)
    {
        var newMap = new bool[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (map[x, y])
                {
                    for (int dx = -radius; dx <= radius; dx++)
                        for (int dy = -radius; dy <= radius; dy++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && nx < width && ny >= 0 && ny < height) newMap[nx, ny] = true;
                        }
                }
        map = newMap;
    }

    private void PaintToTilemapSafe(Vector3Int cell, TileBase tile)
    {
        if (targetTilemap == null) return;
        targetTilemap.SetTile(cell, tile);
    }

    private void PaintToTilemap()
    {
        if (targetTilemap == null) { Debug.LogWarning("[bossmapSceneGen] targetTilemap not set."); return; }
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                var cell = ToCell(new Vector2Int(x, y));
                if (map[x, y]) PaintToTilemapSafe(cell, floorTile);
                else PaintToTilemapSafe(cell, null); // clear non-floor
            }
    }

    private void PaintWalls()
    {
        if (wallTilemap == null || wallTile == null) return;
        var toPaint = new List<Vector3Int>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (map[x, y]) continue;
                bool adjacent = false;
                foreach (var off in Neighbors8)
                {
                    int nx = x + off.x, ny = y + off.y;
                    if (nx >= 0 && nx < width && ny >= 0 && ny < height && map[nx, ny]) { adjacent = true; break; }
                }
                if (adjacent) toPaint.Add(ToCell(new Vector2Int(x, y)));
            }
        }
        foreach (var c in toPaint) wallTilemap.SetTile(c, wallTile);
        for (int x = 1; x < width - 1; x++)
            for (int y = 1; y < height - 1; y++)
            {
                if (!map[x, y])
                {
                    Vector3Int cell = ToCell(new Vector2Int(x, y));
                    if (!toPaint.Contains(cell))
                    {
                        wallTilemap.SetTile(cell, wallTile);
                    }
                }
            }
    }


    //debuggos
    void OnDrawGizmos()
    {
        if (map == null) return;
        Gizmos.color = Color.green;
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (map[x, y])
                {
                    Vector3 cel = ToCell(new Vector2Int(x, y)) + new Vector3(0.5f, 0.5f, 0);
                    Gizmos.DrawCube(cel,Vector3.one * 0.2f);
                }
      
#if UNITY_EDITOR
        if (Application.isPlaying && tilepos != Vector3Int.zero)
        {
            Vector3 exitWorld = ToCell(new Vector2Int(tilepos.x, tilepos.y)) + new Vector3(0.5f, 0.5f, 0);
            Gizmos.color = Color.red;
            Gizmos.DrawCube(exitWorld, Vector3.one * 0.5f);
            Gizmos.DrawWireCube(exitWorld, Vector3.one * 0.6f);
        }
#endif
    }


    private Vector3Int ToCell(Vector2Int local) => new Vector3Int(origin.x + local.x, origin.y + local.y, 0);
    private bool InBounds(Vector2Int p) => p.x >= 0 && p.x < width && p.y >= 0 && p.y < height;
}
