using NUnit.Framework;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

public class TilesTesting
{
    private TileDataSO CreateMockTileData(bool isWalkable)
    {
        var tileData = ScriptableObject.CreateInstance<TileDataSO>();
        tileData.isWalkable = isWalkable;
        tileData.tiles = new TileBase[] { ScriptableObject.CreateInstance<Tile>() };
        return tileData;
    }

    [Test]
    public void TileInstance_Initialization_SetsCorrectProperties()
    {
        var pos = new Vector3Int(1, 2, 0);
        var tileData = CreateMockTileData(true);

        var tileInstance = new TileInstance(pos, tileData);
        Assert.AreEqual(pos, tileInstance.cellPos);
        Assert.AreEqual(tileData, tileInstance.tileData);
        Assert.IsFalse(tileInstance.hasCharacter);
        Assert.IsFalse(tileInstance.isReserved);
   
    }

    [Test]
    public void TileInstance_WithNullTileData_StillInitializes()    
    {
        var pos = new Vector3Int(1, 2, 0);

        var tileInstance = new TileInstance(pos, null);
        Assert.AreEqual(pos, tileInstance.cellPos);
        Assert.IsNull(tileInstance.tileData);
    }

    [Test]
    public void TileInstance_StateFlags_CanBeToggled()
    {
        // Arrange
        var tileInstance = new TileInstance(Vector3Int.zero, CreateMockTileData(true));

        tileInstance.hasCharacter = true;
        Assert.IsTrue(tileInstance.hasCharacter);

        tileInstance.isReserved = true;
        Assert.IsTrue(tileInstance.isReserved);

       

        tileInstance.hasCharacter = false;
        tileInstance.isReserved = false;
        Assert.IsFalse(tileInstance.hasCharacter);
        Assert.IsFalse(tileInstance.isReserved);
    }

    [Test]
    public void TileData_WalkableProperty_WorksAsExpected()
    {
        var walkableTile = CreateMockTileData(true);
        var unwalkableTile = CreateMockTileData(false);

        Assert.IsTrue(walkableTile.isWalkable);
        Assert.IsFalse(unwalkableTile.isWalkable);
    }


    [UnityTest]
    public IEnumerator TileManager_TileInstanceCreation_WorksWithTilemap()
    {
        var gameObject = new GameObject();
        var tileManager = gameObject.AddComponent<TileManager>();
        var tilemap = gameObject.AddComponent<Tilemap>();

        var tileData = CreateMockTileData(true);
        var position = new Vector3Int(0, 0, 0);

        yield return null;
        var instance = tileManager.GetTileInstance(position);
        
        Object.DestroyImmediate(gameObject);
        Object.DestroyImmediate(tileData);
    }

    [Test]
    public void TileManager_CallRep_ReturnsCorrectTileData()
    {
        var gameObject = new GameObject();
        var tileManager = gameObject.AddComponent<TileManager>();
        var tilemap = gameObject.AddComponent<Tilemap>();
        var position = new Vector3Int(0, 0, 0);
        var tileData = CreateMockTileData(true);
        var tile = tileData.tiles[0];

        var tilemapField = typeof(TileManager).GetField("mainTilemap", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        tilemapField.SetValue(tileManager, tilemap);

        var tileDatasField = typeof(TileManager).GetField("tileDatas", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        tileDatasField.SetValue(tileManager, new System.Collections.Generic.List<TileDataSO> { tileData });

        typeof(TileManager).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Invoke(tileManager, null);

        tilemap.SetTile(position, tile);
        var result = tileManager.callRep(position);
        Assert.IsNotNull(result);
        Assert.AreEqual(tileData.isWalkable, result.isWalkable);

        Object.DestroyImmediate(gameObject);
        Object.DestroyImmediate(tileData);
    }

    [Test]
    public void TileManager_GetTileInstance_ReturnsNullForInvalidPosition()
    {        
        var gameObject = new GameObject();
        var tileManager = gameObject.AddComponent<TileManager>();
        var invalidPosition = new Vector3Int(999, 999, 0);

        var result = tileManager.GetTileInstance(invalidPosition);
        Assert.IsNull(result);
        
        Object.DestroyImmediate(gameObject);
    }

    

    [UnityTest]
    public IEnumerator TileManager_HighlightSpellTiles_WorksCorrectly()
    {

        var gameObject = new GameObject();
        var tileManager = gameObject.AddComponent<TileManager>();
        var mainTilemap = gameObject.AddComponent<Tilemap>();
        var highlightTilemap = new GameObject().AddComponent<Tilemap>();
        
        // Setup reflection for private fields
        var mainTilemapField = typeof(TileManager).GetField("mainTilemap", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var highlightTilemapField = typeof(TileManager).GetField("highlightTilemap", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        mainTilemapField.SetValue(tileManager, mainTilemap);
        highlightTilemapField.SetValue(tileManager, highlightTilemap);

        // Create testables
        var playerCell = new Vector3Int(0, 0, 0);
        var mockSpell = ScriptableObject.CreateInstance<Spell>();
        mockSpell.spellType = SpellType.Straight;
        mockSpell.straightRange = 3;

        // Act
        tileManager.HighlightSpellTiles(playerCell, mockSpell);
        yield return null;
        var bounds = highlightTilemap.cellBounds;
        Assert.Greater(bounds.size.magnitude, 0);
            
        Object.DestroyImmediate(gameObject);
        Object.DestroyImmediate(highlightTilemap.gameObject);
        Object.DestroyImmediate(mockSpell);
    }
}
