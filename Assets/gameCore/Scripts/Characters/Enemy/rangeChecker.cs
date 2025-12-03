using UnityEngine;

public static class rangeCheker
{
    public static bool IsTargetInAttackRange(Vector3Int origin, footsprint footprint, Vector3Int targetCell, int range)
    {
        foreach (var cell in footprint.getprints(origin))
        {
            int dx = Mathf.Abs(cell.x - targetCell.x);
            int dy = Mathf.Abs(cell.y - targetCell.y);
            if (Mathf.Max(dx, dy) <= range && (dx + dy) > 0)
                return true;
        }
        return false;
    }

}
