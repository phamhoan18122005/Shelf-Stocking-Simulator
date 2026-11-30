
using System.Collections.Generic;
using UnityEngine;

public class ShelfInventoryManager : MonoBehaviour
{
    public static ShelfInventoryManager Instance
    {
        get;
        private set;
    }

    [Header("Danh sách kệ hàng")]
    public List<ShelfInventory> shelves =
        new List<ShelfInventory>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // Tìm kệ còn hàng
    public ShelfInventory FindShelfWithProduct(
        ProductData product, int quantity = 1)
    {
        foreach (ShelfInventory shelf in shelves)
        {
            if (shelf == null)
                continue;

            if (shelf.destinationPoint == null)
                continue;

            if (shelf.HasStock(product, quantity))
                return shelf;
        }

        return null;
    }

    // Tìm tất cả kệ còn sản phẩm
    public List<ShelfInventory> FindAllShelvesWithProduct(
        ProductData product)
    {
        List<ShelfInventory> result =
            new List<ShelfInventory>();

        foreach (ShelfInventory shelf in shelves)
        {
            if (shelf != null &&
                shelf.destinationPoint != null &&
                shelf.HasStock(product))
            {
                result.Add(shelf);
            }
        }

        return result;
    }

    // Tính tổng tồn kho trong cửa hàng
    public int GetTotalStock(ProductData product)
    {
        int total = 0;

        foreach (ShelfInventory shelf in shelves)
        {
            if (shelf != null)
                total += shelf.GetStock(product);
        }

        return total;
    }

    [ContextMenu("Print All Inventories")]
    public void PrintAllInventories()
    {
        foreach (ShelfInventory shelf in shelves)
        {
            if (shelf != null)
                shelf.PrintInventory();
        }
    }
}
