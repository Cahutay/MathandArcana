using UnityEngine;
using System.Collections.Generic;
public class ItemGenerator : MonoBehaviour
{
    [Header("Drop Rate Modifier")]
    [Range(0.1f, 5f)]
    [Tooltip("Global multiplier for all drop chances")]
    public float modifier = 1f;

    [Header("Item Data")]
    [SerializeField] private ItemSO itemData;

    [Header("Drop Type Weights")]
    [Tooltip("Chance to drop nothing, number, or symbol")]
    public List<DropChance> items = new List<DropChance> {
        new DropChance { type = DropType.Nothing, weight = 0.2f },
        new DropChance { type = DropType.Number, weight = 0.4f },
        new DropChance { type = DropType.Symbol, weight = 0.4f },
    };

    [Header("Number Value Weights")]
    [Tooltip("Chacne per num value ")]
    public List<NumberChance> numbers = new List<NumberChance> {
        new NumberChance { value = -9, weight = 0.15f },
        new NumberChance { value = -8, weight = 0.16f },
        new NumberChance { value = -7, weight = 0.17f },
        new NumberChance { value = -6, weight = 0.1f },
        new NumberChance { value = -5, weight = 0.2f },
        new NumberChance { value = -4, weight = 0.3f },
        new NumberChance { value = -3, weight = 0.25f },
        new NumberChance { value = -2, weight = 0.3f },
        new NumberChance { value = -1, weight = 0.35f },
        new NumberChance { value = 1, weight = 0.35f },
        new NumberChance { value = 2, weight = 0.3f },
        new NumberChance { value = 3, weight = 0.25f },
        new NumberChance { value = 4, weight = 0.3f },
        new NumberChance { value = 5, weight = 0.2f },
        new NumberChance { value = 6, weight = 0.1f },
        new NumberChance { value = 7, weight = 0.17f },
        new NumberChance { value = 8, weight = 0.16f },
        new NumberChance { value = 9, weight = 0.15f },
    };

    [Header("Symbol Type Weights")]
    [Tooltip("per Op value")]
    public List<SymbolChance> symbols = new List<SymbolChance> {
        new SymbolChance { type = operatorType.add, weight = 0.25f },
        new SymbolChance { type = operatorType.subtract, weight = 0.25f },
        new SymbolChance { type = operatorType.multiply, weight = 0.25f },
        new SymbolChance { type = operatorType.divide, weight = 0.25f },
    };

    public ItemInstance GenerateItem()
    {
        DropType dropType = GetItemType();

        switch (dropType)
        {
            case DropType.Nothing:
                return null;

            case DropType.Number:
                int itemValue = GetNumber();
                return new ItemInstance(itemData, itemValue);

            case DropType.Symbol:
                operatorType symbolVal = GetSymbol();
                return new ItemInstance(itemData, symbolVal);

            default:
                return null;
        }
    }

    private DropType GetItemType()
    {
        float totalWeight = 0f;
        foreach (var item in items)
        {
            totalWeight += item.weight * modifier;
        }

        float randomValue = Random.Range(0f, totalWeight);
        float cumulativeWeight = 0f;

        foreach (var item in items)
        {
            cumulativeWeight += item.weight * modifier;
            if (randomValue <= cumulativeWeight)
            {
                return item.type;
            }
        }

        return DropType.Nothing;
    }

    private int GetNumber()
    {
        float totalWeight = 0f;
        foreach (var number in numbers)
        {
            totalWeight += number.weight * modifier;
        }

        float randomValue = Random.Range(0f, totalWeight);
        float cumulativeWeight = 0f;

        foreach (var number in numbers)
        {
            cumulativeWeight += number.weight * modifier;
            if (randomValue <= cumulativeWeight)
            {
                return number.value;
            }
        }

        return 0;
    }

    private operatorType GetSymbol()
    {
        float totalWeight = 0f;
        foreach (var symbol in symbols)
        {
            totalWeight += symbol.weight * modifier;
        }

        float randomValue = Random.Range(0f, totalWeight);
        float cumulativeWeight = 0f;

        foreach (var symbol in symbols)
        {
            cumulativeWeight += symbol.weight * modifier;
            if (randomValue <= cumulativeWeight)
            {
                return symbol.type;
            }
        }

        return operatorType.add;
    }
}
[System.Serializable]
public struct DropChance
{
    public DropType type;
    [Range(0f, 1f)] public float weight;
}

[System.Serializable]
public struct NumberChance
{
    public int value;
    [Range(0f, 1f)] public float weight;
}

[System.Serializable]
public struct SymbolChance
{
    public operatorType type;
    [Range(0f, 1f)] public float weight;
}

public enum DropType
{
    Nothing = 0,
    Number = 1,
    Symbol = 2
}