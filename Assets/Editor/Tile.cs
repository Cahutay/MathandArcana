using UnityEngine;
using UnityEditor;
using UnityEngine.Tilemaps;

public class CreateTile
{
    [MenuItem("Assets/Create/2D/Tiles/Basic Tile")]
    public static void CreateBasicTile()
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        string path = "Assets/Tilemaps/Highlights/NewBasicTile.asset";
        AssetDatabase.CreateAsset(tile, path);
        AssetDatabase.SaveAssets();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = tile;
    }
}
