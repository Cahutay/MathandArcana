using UnityEngine;

public class ItemInstance
{
    public ItemSO item;
    public int quantity;
    public int? valueData;
    public operatorType? symbolData;
    
    public ItemInstance(ItemSO item, int value)
    {
        this.item = item;
        this.valueData = value;
        this.quantity = 1;
    }
    public ItemInstance(ItemSO item, operatorType symbol)
    {
        this.item = item;
        this.symbolData = symbol;
        this.quantity = 1;
    }
    public string getIdentifier()
    {
        if (valueData.HasValue)
            return $"val_{valueData.Value}";
        if (symbolData.HasValue)
            return $"sym_{symbolData.Value}";
        return "unknown";

    }
}
