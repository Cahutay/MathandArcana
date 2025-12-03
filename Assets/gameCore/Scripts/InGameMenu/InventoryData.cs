using System;

[Serializable]
public class InventoryData
{
    public string itemID;   // unique ID of the item/scriptable object
    public int? valueData;  // nullable int
    public string symbolData; // "+", "-", "*", "/"
    public int quantity;
}
