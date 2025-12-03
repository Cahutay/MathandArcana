using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;

public class TileManager : MonoBehaviour
{
    public static TileManager Instance { get; private set; }

    [SerializeField] private Tilemap mainTilemap;
    [SerializeField] private Tilemap highlightTilemap;
    [SerializeField] private Tilemap highlightAttemptTilemap;
    [SerializeField] private Tilemap UninteractablesTilemap;
    public Tilemap Uninteractables => UninteractablesTilemap;



    [SerializeField] private List<TileDataSO> tileDatas;

    [SerializeField] private Tilemap portalTilemap;

    private Dictionary<TileBase, TileDataSO> datafromTiles;
    public Dictionary<Vector3Int, TileInstance> instancesTile = new();

    public Tilemap MainTilemap => mainTilemap;
    public Tilemap PortalTilemap => portalTilemap;
    public Dictionary<TileBase, TileDataSO> DataFromTiles => datafromTiles;


    private void Awake()
    {

        datafromTiles = new Dictionary<TileBase, TileDataSO>();
        foreach (var tileData in tileDatas)
        {
            foreach (var tile in tileData.tiles)
            {
                datafromTiles.Add(tile, tileData);
            }
        }

        // da singleton
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        tileInstanceSet();
        UpdateAllPortalColors();
    }
    public void UpdateAllPortalColors()
    {
        if (portalTilemap == null)return;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)return;
        var playerFlags = player.GetComponent<PlayerFlags>();
        if (playerFlags == null)return;
        Debug.LogWarning("Angas with flying colors");
        BoundsInt bounds = portalTilemap.cellBounds;
        for (int x = bounds.xMin; x <= bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y <= bounds.yMax; y++)
            {
                Vector3Int cellPos = new Vector3Int(x, y, 0);
                TileBase portalTile = portalTilemap.GetTile(cellPos);

                if (portalTile != null && datafromTiles.TryGetValue(portalTile, out TileDataSO tileData))
                {
                    if (!string.IsNullOrEmpty(tileData.requiredFlagKey))
                    {
                        bool hasFlag = playerFlags.GetFlag(tileData.requiredFlagKey);

                        // Determine which color to use
                        Color targetColor;
                        if (hasFlag == tileData.requiredFlagValue)
                        {
                            // Player has the required flag state - use alternate color
                            targetColor = tileData.alternatePortalColor;
                            Debug.Log($"[PortalColor] Portal at {cellPos} changing to ALTERNATE color {targetColor} (flag '{tileData.requiredFlagKey}' = {hasFlag})");
                        }
                        else
                        {
                            // Player doesn't have required flag state - use original color
                            targetColor = tileData.originalPortalColor;
                            Debug.Log($"[PortalColor] Portal at {cellPos} using ORIGINAL color {targetColor} (flag '{tileData.requiredFlagKey}' = {hasFlag})");
                        }

                        // Set the color for THIS SPECIFIC TILE at THIS SPECIFIC POSITION
                        portalTilemap.SetColor(cellPos, targetColor);
                        Debug.Log($"[PortalColor] SetColor called for position {cellPos}, current color after set: {portalTilemap.GetColor(cellPos)}");
                    }
                    else
                    {
                        // No flag requirement - ensure it has its original color
                        portalTilemap.SetColor(cellPos, tileData.originalPortalColor);
                    }
                }
            }
        }
    }




    // for general tile
    public TileDataSO callRep(Vector3Int cellpos)
    {
         TileBase tile = mainTilemap.GetTile(cellpos);
         if (tile != null && datafromTiles.TryGetValue(tile, out TileDataSO data))
             return data;

         return null;
    }



    private void tileInstanceSet()
    {
        BoundsInt tilebounds = mainTilemap.cellBounds;
        for (int x = tilebounds.xMin; x <= tilebounds.xMax; x++)
        {
            for (int y = tilebounds.yMin; y <= tilebounds.yMax; y++)
            {
                Vector3Int cellPos = new Vector3Int(x, y, 0);
                if (MainTilemap.HasTile(cellPos))
                {
                    TileDataSO tileData = callRep(cellPos);
                    TileInstance tileInstance = new TileInstance(cellPos, tileData);
                    instancesTile[cellPos] = tileInstance;
                }
            }
        }
    }
    //for specific tile instance 
    public TileInstance GetTileInstance(Vector3Int cell)
    {
        instancesTile.TryGetValue(cell, out var instance);
        return instance;
    }


    public void rebuildTileinstancse()
    {
        instancesTile.Clear();
        tileInstanceSet();
    }

    public void rebuildTiledata()
    {
        datafromTiles.Clear();
        foreach (var tileData in tileDatas)
        {
            foreach (var tile in tileData.tiles)
            {
                datafromTiles.Add(tile, tileData);
            }
        }
    }







    // Highlight need fixing sa out of range
    public TileBase whiteHighlightTile;
    public TileBase redHighlightTile;
    public TileBase yellowHighlightTile;
    public TileBase bossWarningTile;
    public void HighlightSpellTiles(Vector3Int playerCell, Spell spell, Vector3Int? selectedCell = null)
    {
        highlightTilemap.ClearAllTiles();
        BoundsInt bounds = mainTilemap.cellBounds;
        for (int x = bounds.xMin; x <= bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y <= bounds.yMax; y++)
            {
                Vector3Int cellPos = new Vector3Int(x, y, 0);
                if (!mainTilemap.HasTile(cellPos)) continue;

                int distance = Mathf.Max(Mathf.Abs(cellPos.x - playerCell.x), Mathf.Abs(cellPos.y - playerCell.y));
                bool inRange = false;
                switch (spell.spellType)
                {
                    case SpellType.Straight:
                        inRange = distance <= spell.straightRange;
                        break;
                    case SpellType.TileSpecific:
                        inRange = distance <= spell.tileCastedReach;
                        break;
                    case SpellType.AoE:
                        inRange = distance <= spell.tileCastedReach;
                        break;
                }
                if (!inRange) continue;

                if (selectedCell.HasValue && cellPos == selectedCell.Value)
                {
                    highlightTilemap.SetTile(cellPos, yellowHighlightTile);
                }
                else
                {
                    Vector3 worldPos = mainTilemap.GetCellCenterWorld(cellPos);
                    bool hasEnemy = Physics2D.OverlapPoint(worldPos, LayerMask.GetMask("Enemy")) != null;
                    if (hasEnemy)
                        highlightTilemap.SetTile(cellPos, redHighlightTile);
                    else
                        highlightTilemap.SetTile(cellPos, whiteHighlightTile);
                }
            }
        }

    }
    public void HighlightBossAbility(List<Vector3Int> cells)
    {
        if (bossWarningTile == null)
        {
            Debug.LogWarning("Boss warning tile not assigned in TileManager!");
            return;
        }
        foreach (var cell in cells)
        {
            if (mainTilemap.HasTile(cell))
            {
                highlightAttemptTilemap.SetTile(cell, bossWarningTile);
            }
        }
    }
    public void ClearatemptHighlight()
    {
        highlightAttemptTilemap.ClearAllTiles();
    }
    public void ClearHighlight()
    {
        highlightTilemap.ClearAllTiles();
    }
}