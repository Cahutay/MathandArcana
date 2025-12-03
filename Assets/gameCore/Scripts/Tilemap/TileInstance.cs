using UnityEngine;

public class TileInstance
{
    public Vector3Int cellPos;
    public TileDataSO tileData; 
    public bool isExplored;
    public bool isVisible;
    
    public bool hasHazard;
    public affbyElement element;

    public bool hasSpawnedObj;
    public bool hasItem;
    public bool hasCharacter;
    public bool isReserved;
    public igRune itemOnTile;
    public TileInstance(Vector3Int pos, TileDataSO data)
    {
        cellPos = pos;
        tileData = data;
    }


    public enum affbyElement
    {
        None,
        Fire,
        Water,
        Earth,
        Air,
        Lightning,
        Ice
    }
}