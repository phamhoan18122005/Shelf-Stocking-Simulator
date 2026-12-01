using System;
using UnityEngine;

[Serializable]
public class ShoppingListItem
{
    public ProductData product;

    [Min(1)]
    public int requiredQuantity;

    [Min(0)]
    public int collectedQuantity;

    public int RemainingQuantity =>
        Mathf.Max(0, requiredQuantity - collectedQuantity);

    public bool IsCompleted =>
        collectedQuantity >= requiredQuantity;

    public ShoppingListItem(ProductData product, int quantity)
    {
        this.product = product;
        requiredQuantity = quantity;
        collectedQuantity = 0;
    }
}