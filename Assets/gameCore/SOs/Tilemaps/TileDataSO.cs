using Unity.Android.Types;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "TileData", menuName = "TileDataSO")]
public class TileDataSO : ScriptableObject
{
    [Header("Basic Settings")]
    public TileBase[] tiles;
    public bool isWalkable;
    public bool isNPC;
    public string npcID = "";

    [Header("Portal Settings")]
    public bool isPortal;
    public bool drPortal;
    public bool isBossPortal;
    public EnemyDataSO bossToSpawn;
    public string destinationScene;
    public Vector3Int destinationSpawnPoint;

    [Header("Portal Color Settings")]
    [Tooltip("Original color of the portal (before flag is obtained)")]
    public Color originalPortalColor = Color.white;

    [Tooltip("Alternate color when flag condition is met")]
    public Color alternatePortalColor = Color.cyan;
    [Header("Conditional Portal Destination")]
    public string requiredFlagKey;
    public bool requiredFlagValue = true;

    [Tooltip("Alternate destination if player has the flag.")]
    public string altDestinationScene;
    public Vector3Int altDestinationSpawnPoint;

    [Header("Step Sounds")]
    [SerializeField] private AudioClip[] stepSounds;
    [SerializeField] private bool usePitchVariation = false;
    [SerializeField, Range(0f, 0.3f)] private float pitchVariationAmount = 0.1f;

    public AudioClip GetRandomStepSound()
    {
        if (stepSounds == null || stepSounds.Length == 0)
            return null;

        if (stepSounds.Length == 1)
            return stepSounds[0];

        return stepSounds[Random.Range(0, stepSounds.Length)];
    }

    public bool UsePitchVariation => usePitchVariation;
    public float PitchVariationAmount => pitchVariationAmount;

    public static (Vector3Int pos, int side) poortalpointSpawn(int width, int height)
    {

        int side = UnityEngine.Random.Range(0, 4);
        int x = 0;
        int y = 0;
        switch (side)
        {
            //bottom
            case 0:
                x = UnityEngine.Random.Range(0, width);
                y = 0;
                break;
            // top?
            case 1:
                x = UnityEngine.Random.Range(0, width);
                y = height - 1;
                break;
            //left
            case 2:
                x = 0;
                y = UnityEngine.Random.Range(0, height);
                break;
            //right
            default:
                x = width - 1;
                y = UnityEngine.Random.Range(0, height);
                break;
        }
        Vector3Int candidate = new Vector3Int(x, y, 0);
        Debug.Log($"Portal spawn point generated at {candidate} on side {side}");
        return (candidate,side);
    }
}

