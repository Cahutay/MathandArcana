using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using System.Collections;
using System.Collections.Generic;

public class PlayerMovementTests
{
    private GameObject playerGO;
    private PlayerMovement playerMovement;
    private Tilemap tilemap;
    private GameObject tilemapGO;
    private TileManager tileManager;

    [SetUp]
    public void Setup()
    {
        // Create TileManager and required Tilemaps before Awake runs
        var tileManagerGO = new GameObject("TileManager");
        tileManager = tileManagerGO.AddComponent<TileManager>();

        var mainTilemapGO = new GameObject("MainTilemap");
        var mainTilemap = mainTilemapGO.AddComponent<Tilemap>();
        var highlightTilemapGO = new GameObject("HighlightTilemap");
        var highlightTilemap = highlightTilemapGO.AddComponent<Tilemap>();

        // Assign private fields before Awake is called
        typeof(TileManager).GetField("mainTilemap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .SetValue(tileManager, mainTilemap);
        typeof(TileManager).GetField("highlightTilemap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .SetValue(tileManager, highlightTilemap);

        // Set the singleton instance via reflection
        typeof(TileManager)
            .GetProperty("Instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)
            .SetValue(null, tileManager);

        tilemapGO = new GameObject("Tilemap");
        var grid = tilemapGO.AddComponent<Grid>();
        tilemap = tilemapGO.AddComponent<Tilemap>();

        playerGO = new GameObject("Player");
        playerMovement = playerGO.AddComponent<PlayerMovement>();
        playerMovement.playerSpellController = playerGO.AddComponent<PlayerSpellController>();

        var tilemapField = typeof(PlayerMovement).GetField("tilemap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        tilemapField.SetValue(playerMovement, tilemap);

        var mainCameraGO = new GameObject("MainCamera");
        var camera = mainCameraGO.AddComponent<Camera>();
        var cameraField = typeof(PlayerMovement).GetField("mainCamera", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        cameraField.SetValue(playerMovement, camera);

        playerGO.transform.position = new Vector3(2, 2, 0);
    }

    [UnityTest]
    public IEnumerator Player_SnapsToStartingCell_OnStart()
    {
        var tileData = ScriptableObject.CreateInstance<TileDataSO>();
        tileData.isWalkable = true;
        var tile = ScriptableObject.CreateInstance<Tile>();
        tilemap.SetTile(new Vector3Int(2, 2, 0), tile);

        tileManager.MainTilemap.SetTile(new Vector3Int(2, 2, 0), tile);

        playerMovement.SendMessage("Start");
        yield return null;

        Vector3 expectedPos = tilemap.GetCellCenterWorld(new Vector3Int(2, 2, 0));
        Assert.AreEqual(expectedPos, playerGO.transform.position);
    }

    [UnityTest]
    public IEnumerator Player_MovesToValidNeighbourTile()
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tilemap.SetTile(new Vector3Int(2, 2, 0), tile);
        tilemap.SetTile(new Vector3Int(2, 3, 0), tile);

        var tileData = ScriptableObject.CreateInstance<TileDataSO>();
        tileData.isWalkable = true;
        tileData.tiles = new TileBase[] { tile };

        var tileDatasField = typeof(TileManager).GetField("tileDatas", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        tileDatasField.SetValue(tileManager, new List<TileDataSO> { tileData });

        playerMovement.SendMessage("Start");
        yield return null;

        playerMovement.MovePlayer(new Vector3Int(2, 3, 0));
        yield return null;

        Vector3 expectedPos = tilemap.GetCellCenterWorld(new Vector3Int(2, 3, 0));
        Assert.AreEqual(expectedPos, playerGO.transform.position);
    }

    [UnityTest]
    public IEnumerator Player_CannotMoveToNonNeighbourTile()
    {
        Vector3 originalPos = playerGO.transform.position;
        playerMovement.MovePlayer(new Vector3Int(5, 5, 0));
        yield return null;

        Assert.AreEqual(originalPos, playerGO.transform.position);
    }

    [UnityTest]
    public IEnumerator Player_CannotMoveToTileWithEnemy()
    {
        var enemyGO = new GameObject("Enemy");
        enemyGO.layer = LayerMask.NameToLayer("Enemy");
        enemyGO.transform.position = tilemap.GetCellCenterWorld(new Vector3Int(2, 3, 0));
        
        var enemyCollider = enemyGO.AddComponent<BoxCollider2D>();
        Vector3 originalPos = playerGO.transform.position;

        playerMovement.MovePlayer(new Vector3Int(2, 3, 0));
        yield return null;

        Assert.AreEqual(originalPos, playerGO.transform.position);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(playerGO);
        Object.DestroyImmediate(tilemapGO);
        Object.DestroyImmediate(TileManager.Instance?.gameObject);
    }
}