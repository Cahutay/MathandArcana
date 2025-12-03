using UnityEngine;
using System.Collections.Generic;
using System.Linq;  

public class PlayerInventory : MonoBehaviour
{
    public List<ItemInstance> itemOwned = new List<ItemInstance>();

    // Helper — converts operatorType enum to string token
    private string GetSymbolStringFromOperatorType(operatorType op)
    {
        switch (op)
        {
            case operatorType.add: return "+";
            case operatorType.subtract: return "-";
            case operatorType.multiply: return "*";
            case operatorType.divide: return "/";
        }
        return "";
    }

    // Get how many runes of a specific token the player has
    public int GetRuneCount(string token)
    {
        int count = 0;

        foreach (var item in itemOwned)
        {
            // Value rune
            if (item.valueData.HasValue && item.valueData.Value.ToString() == token)
                count += item.quantity;

            // Symbol rune
            if (item.symbolData.HasValue &&
                GetSymbolStringFromOperatorType(item.symbolData.Value) == token)
                count += item.quantity;
        }

        return count;
    }

    // Remove runes by token name
    public void RemoveRuneByToken(string token, int amount)
    {
        foreach (var item in itemOwned.ToList())   
        {
            string tok = "";

            if (item.valueData.HasValue)
                tok = item.valueData.Value.ToString();
            else if (item.symbolData.HasValue)
                tok = GetSymbolStringFromOperatorType(item.symbolData.Value);

            if (tok != token) continue;

            int remove = Mathf.Min(amount, item.quantity);
            item.quantity -= remove;
            amount -= remove;

            if (item.quantity <= 0)
                itemOwned.Remove(item);

            if (amount <= 0)
                break;
        }

        inventoryTab.Instance?.RefreshInventory();
    }

    // Existing AddItem & removeItem stay unchanged
    public void AddItem(ItemInstance item)
    {
        ItemInstance existingItem = null;

        if (item.valueData.HasValue)
        {
            existingItem = itemOwned.Find(i => i.valueData == item.valueData);
        }
        else if (item.symbolData.HasValue)
        {
            existingItem = itemOwned.Find(i => i.symbolData == item.symbolData);
        }

        if (existingItem != null)
        {
            existingItem.quantity++;
        }
        else
        {
            ItemInstance newItem;
            if (item.valueData.HasValue)
                newItem = new ItemInstance(item.item, item.valueData.Value);
            else if (item.symbolData.HasValue)
                newItem = new ItemInstance(item.item, item.symbolData.Value);
            else
                return;

            newItem.quantity = 1;
            itemOwned.Add(newItem);
        }

        inventoryTab.Instance?.RefreshInventory();
    }

    public void removeItem(ItemInstance item)
    {
        ItemInstance existingItem = null;
        if (item.valueData.HasValue)
        {
            existingItem = itemOwned.Find(i => i.valueData == item.valueData);
        }
        else if (item.symbolData.HasValue)
        {
            existingItem = itemOwned.Find(i => i.symbolData == item.symbolData);
        }

        if (existingItem != null)
        {
            existingItem.quantity--;
            if (existingItem.quantity <= 0)
            {
                itemOwned.Remove(existingItem);
            }
        }

        inventoryTab.Instance?.RefreshInventory();
    }

}
