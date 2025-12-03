using UnityEngine;
using UnityEngine.Tilemaps;

public class TileCoordinates : MonoBehaviour
{
    [SerializeField] private Tilemap tilemap; 
    [SerializeField] public Color textColor = Color.black;
    [SerializeField] private int fontSize = 10;


#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (tilemap == null) return;

        BoundsInt bounds = tilemap.cellBounds;
        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int cellPosition = new Vector3Int(x, y, 0);
                if (tilemap.HasTile(cellPosition))
                {
                    Vector3 worldPosition = tilemap.GetCellCenterWorld(cellPosition);

                    
                    UnityEditor.Handles.color = textColor;
                    UnityEditor.Handles.Label(worldPosition, $"({x}, {y})", new GUIStyle
                    {
                        fontSize = fontSize,
                        alignment = TextAnchor.MiddleCenter
                    });
                }
            }
        }
    }
#endif
}
