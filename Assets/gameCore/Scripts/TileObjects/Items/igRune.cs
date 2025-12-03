using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class igRune : MonoBehaviour
{
    private ItemInstance itemdata;
    private SpriteRenderer sprite;
    private TextMeshPro visualValue;
    private TileInstance itemLoc;
    private bool isnum;
    public void spawnItem(ItemInstance spwnItem, Vector3Int loc, Tilemap tmap)
    {
        if (spwnItem.valueData.HasValue)
        {
            itemdata = new ItemInstance(spwnItem.item, spwnItem.valueData.Value);
            isnum = true;
        }
        else if (spwnItem.symbolData.HasValue)
        {
            itemdata = new ItemInstance(spwnItem.item, spwnItem.symbolData.Value);
            isnum = false;
        }
        else
        {
            Debug.LogError("don't have both");
            return;
        }
        itemLoc = TileManager.Instance.GetTileInstance(loc);
        itemLoc.hasItem = true;
        itemLoc.itemOnTile = this;
        transform.position = tmap.GetCellCenterWorld(loc);

        sprite = GetComponentInChildren<SpriteRenderer>();
        sprite.sprite = itemdata.item.baseSprite;

        visualValue = GetComponentInChildren<TextMeshPro>();
        visualValue.transform.forward = Camera.main.transform.forward;
        visualValue.fontSize = 0.4f;
        if (!isnum)
            visualValue.text = GetSymbolString(itemdata.symbolData).ToString();
        else
            visualValue.text = itemdata.valueData.ToString();
    }
    public void onPickUp(GameObject player){
        PlayerInventory playerInv = player.GetComponent<PlayerInventory>();
        if(playerInv != null)
        { 
            playerInv.AddItem(itemdata);
            itemLoc.hasItem = false;
            itemLoc.itemOnTile = null;
            Destroy(gameObject); // Pool this nekooo
        }
    }
    string GetSymbolString(operatorType? op)
    {
        return op switch
        {
            operatorType.add => "+",
            operatorType.subtract => "-",
            operatorType.multiply => "x",
            operatorType.divide => "÷",
            _ => "?"
        };
    }
}
