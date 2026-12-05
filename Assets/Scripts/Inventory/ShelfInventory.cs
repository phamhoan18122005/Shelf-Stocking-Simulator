
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ShelfStockItem
{
    public ProductData product;

    [Min(0)]
    public int quantity = 10;
}

public class ShelfInventory : MonoBehaviour
{
    [Header("Thông tin kệ hàng")]
    public string shelfName;

    public NPCDestinationPoint destinationPoint;

    [Header("Danh sách sản phẩm trên kệ")]
    public List<ShelfStockItem> products =
        new List<ShelfStockItem>();

    // Optional link to the physical Day 1 shelf slot. NPC purchases are
    // deducted from both systems so the player sees the stock disappear.
    [HideInInspector] public ODatHang physicalSlot;
    private readonly List<ODatHang> physicalSlots = new();

    public void SetPhysicalSlot(ODatHang slot, ProductData product)
    {
        physicalSlot = slot;
        physicalSlots.Clear();
        AddPhysicalSlot(slot, product);
    }

    public void BeginPhysicalSync()
    {
        physicalSlots.Clear();
        products.Clear();
        physicalSlot = null;
    }

    public void AddPhysicalSlot(ODatHang slot, ProductData product)
    {
        if (slot == null || product == null || slot.SoLuongHienTai <= 0) return;
        physicalSlots.Add(slot);
        if (physicalSlot == null) physicalSlot = slot;
        AddStock(product, slot.SoLuongHienTai);
    }

    // Kiểm tra kệ có chứa loại sản phẩm này không
    public bool ContainsProduct(ProductData product)
    {
        if (product == null)
            return false;

        foreach (ShelfStockItem item in products)
        {
            if (item.product == product)
                return true;
        }

        return false;
    }

    // Lấy số lượng tồn kho của sản phẩm
    public int GetStock(ProductData product)
    {
        if (product == null)
            return 0;

        int total = 0;

        foreach (ShelfStockItem item in products)
        {
            if (item.product == product)
                total += item.quantity;
        }

        return total;
    }

    // Kiểm tra sản phẩm còn hàng không
    public bool HasStock(ProductData product, int quantity = 1)
    {
        return product != null &&
               quantity > 0 &&
               GetStock(product) >= quantity;
    }

    // Lấy sản phẩm khỏi kệ
    public bool TakeProduct(ProductData product, int quantity = 1)
    {
        if (!HasStock(product, quantity))
            return false;

        if (physicalSlots.Count > 0)
        {
            int remainingFromShelves = quantity;
            foreach (ODatHang slot in physicalSlots)
            {
                while (remainingFromShelves > 0 && slot != null && slot.SoLuongHienTai > 0)
                {
                    if (!slot.BanMotMon(out _)) return false;
                    remainingFromShelves--;
                }
                if (remainingFromShelves == 0) break;
            }
            if (remainingFromShelves > 0) return false;
        }

        int remaining = quantity;

        foreach (ShelfStockItem item in products)
        {
            if (item.product != product)
                continue;

            int taken = Mathf.Min(item.quantity, remaining);

            item.quantity -= taken;
            remaining -= taken;

            if (remaining == 0)
                break;
        }

        Debug.Log(
            shelfName + ": Đã lấy " +
            product.productName + " x" + quantity +
            " | Còn lại: " + GetStock(product)
        );

        return true;
    }

    // Bổ sung sản phẩm lên kệ
    public void AddStock(ProductData product, int quantity)
    {
        if (product == null || quantity <= 0)
            return;

        foreach (ShelfStockItem item in products)
        {
            if (item.product == product)
            {
                item.quantity += quantity;
                return;
            }
        }

        products.Add(new ShelfStockItem
        {
            product = product,
            quantity = quantity
        });
    }

    // In thông tin tồn kho để kiểm tra
    [ContextMenu("Print Inventory")]
    public void PrintInventory()
    {
        Debug.Log("===== INVENTORY: " + shelfName + " =====");

        foreach (ShelfStockItem item in products)
        {
            if (item.product == null)
                continue;

            Debug.Log(
                item.product.productName +
                " | Tồn kho: " + item.quantity
            );
        }
    }
}
