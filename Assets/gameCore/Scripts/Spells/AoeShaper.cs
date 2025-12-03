using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class AoEShaper
{
    public static List<Vector3Int> GetSquareAoE(Vector3Int center, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                Vector3Int tile = center + new Vector3Int(x, y, 0);
                tiles.Add(tile);
            }
        }

        return tiles;
    }

    public static List<Vector3Int> GetSquareAoEWithoutCenter(Vector3Int center, int radius)
    {
        List<Vector3Int> tiles = GetSquareAoE(center, radius);
        tiles.Remove(center);
        return tiles;
    }
    public static List<Vector3Int> GetDiamondAoE(Vector3Int center, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                if (Mathf.Abs(x) + Mathf.Abs(y) <= radius)
                {
                    Vector3Int tile = center + new Vector3Int(x, y, 0);
                    tiles.Add(tile);
                }
            }
        }

        return tiles;
    }
    public static List<Vector3Int> GetCircleAoE(Vector3Int center, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) <= radius)
                {
                    Vector3Int tile = center + new Vector3Int(x, y, 0);
                    tiles.Add(tile);
                }
            }
        }

        return tiles;
    }
    public static List<Vector3Int> GetLineStraight(Vector3Int start, int length, Vector3Int dire)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();
        tiles.Add(start);
        for (int i = 1; i <= length; i++)
        {   
            Vector3Int tile = start + dire * i;
            tiles.Add(tile);
        }
        return tiles;
    }

    public static List<Vector3Int> GetCrossAoE(Vector3Int center, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        tiles.Add(center);

        for (int i = 1; i <= radius; i++)
        {
            tiles.Add(center + Vector3Int.right * i);
            tiles.Add(center + Vector3Int.left * i);
            tiles.Add(center + Vector3Int.up * i);
            tiles.Add(center + Vector3Int.down * i);
        }

        return tiles;
    }

    public static List<Vector3Int> GetAdjacentOrthogonal(Vector3Int center)
    {
        return new List<Vector3Int>
        {
            center + Vector3Int.up,
            center + Vector3Int.down,
            center + Vector3Int.left,
            center + Vector3Int.right
        };
    }

    public static List<Vector3Int> GetAdjacentAll(Vector3Int center)
    {
        return new List<Vector3Int>
        {
            center + Vector3Int.up,
            center + Vector3Int.down,
            center + Vector3Int.left,
            center + Vector3Int.right,
            center + new Vector3Int(1, 1, 0),   
            center + new Vector3Int(-1, 1, 0),  
            center + new Vector3Int(1, -1, 0),  
            center + new Vector3Int(-1, -1, 0)  
        };
    }

    public static List<Vector3Int> FilterWalkableTiles(List<Vector3Int> tiles, Tilemap tilemap)
    {
        List<Vector3Int> walkableTiles = new List<Vector3Int>();

        foreach (var tile in tiles)
        {
            if (!tilemap.HasTile(tile)) continue;

            TileInstance tileInstance = TileManager.Instance?.GetTileInstance(tile);
            if (tileInstance != null && tileInstance.tileData != null && tileInstance.tileData.isWalkable)
            {
                walkableTiles.Add(tile);
            }
        }

        return walkableTiles;
    }
    public static List<Vector3Int> FilterEmptyTiles(List<Vector3Int> tiles)
    {
        List<Vector3Int> emptyTiles = new List<Vector3Int>();

        foreach (var tile in tiles)
        {
            TileInstance tileInstance = TileManager.Instance?.GetTileInstance(tile);
            if (tileInstance != null && !tileInstance.hasCharacter && !tileInstance.hasSpawnedObj)
            {
                emptyTiles.Add(tile);
            }
        }

        return emptyTiles;
    }
    public static List<Vector3Int> GetConeAoE(Vector3Int center, Vector3Int direction, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();
        if (direction == Vector3Int.zero)
            direction = Vector3Int.up; 

        int dx = Mathf.Clamp(direction.x, -1, 1);
        int dy = Mathf.Clamp(direction.y, -1, 1);
        Vector3Int normDir = new Vector3Int(dx, dy, 0);

        tiles.Add(center);

        for (int dist = 1; dist <= radius; dist++)
        {
            Vector3Int main = center + normDir * dist;
            tiles.Add(main);

            if (normDir.x == 0 || normDir.y == 0)
            {
                if (normDir.x == 0)
                {
                    tiles.Add(main + Vector3Int.right * dist);
                    tiles.Add(main + Vector3Int.left * dist);
                }
                else
                {
                    tiles.Add(main + Vector3Int.up * dist);
                    tiles.Add(main + Vector3Int.down * dist);
                }
            }
            else
            {
                // Diagonal directions
                tiles.Add(main + new Vector3Int(-normDir.x, 0, 0) * dist);
                tiles.Add(main + new Vector3Int(0, -normDir.y, 0) * dist);
            }
        }
        return tiles;
    }

    public static List<Vector3Int> GetHollowSquare(Vector3Int center, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                // Only edges - skip interior
                if (Mathf.Abs(x) == radius || Mathf.Abs(y) == radius)
                {
                    Vector3Int tile = center + new Vector3Int(x, y, 0);
                    tiles.Add(tile);
                }
            }
        }

        return tiles;
    }


    public static List<Vector3Int> GetRingAroundPoint(Vector3Int center, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                int distance = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                if (distance == radius) 
                {
                    Vector3Int tile = center + new Vector3Int(x, y, 0);
                    tiles.Add(tile);
                }
            }
        }

        return tiles;
    }


    public static List<Vector3Int> GetMultiLineWithGap(Vector3Int start, Vector3Int direction, int lineLength, int lineCount, int gapSize)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        Vector3Int perpendicular;
        if (direction.x != 0 && direction.y == 0)
        {
            perpendicular = Vector3Int.up;
        }
        else if (direction.x == 0 && direction.y != 0) 
        {
            perpendicular = Vector3Int.right;
        }
        else 
        {
            perpendicular = new Vector3Int(-direction.y, direction.x, 0);
        }

        int offset = ((lineCount - 1) * (1 + gapSize)) / 2;

        for (int lineIndex = 0; lineIndex < lineCount; lineIndex++)
        {
            int lineOffset = lineIndex * (1 + gapSize) - offset;
            Vector3Int lineStart = start + perpendicular * lineOffset;
            for (int i = 0; i <= lineLength; i++)
            {
                tiles.Add(lineStart + direction * i);
            }
        }

        return tiles;
    }


    public static List<Vector3Int> GetEightDirectionalWave(Vector3Int center, int range)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        Vector3Int[] directions = {
        Vector3Int.right, Vector3Int.left,
        Vector3Int.up, Vector3Int.down,
        new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0),
        new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0)
    };

        foreach (var dir in directions)
        {
            for (int i = 1; i <= range; i++)
            {
                tiles.Add(center + dir * i);
            }
        }

        return tiles;
    }
}
