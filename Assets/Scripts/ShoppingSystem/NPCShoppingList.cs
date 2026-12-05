using System.Collections.Generic;
using UnityEngine;

public class NPCShoppingList : MonoBehaviour
{
    [Header("Danh sách sản phẩm có thể mua")]
    [SerializeField]
    private List<ProductData> availableProducts = new();

    [Header("Số loại sản phẩm cần mua")]
    [SerializeField, Min(1)]
    private int minProductTypes = 1;

    [SerializeField, Min(1)]
    private int maxProductTypes = 3;

    [Header("Số lượng mỗi loại sản phẩm")]
    [SerializeField, Min(1)]
    private int minQuantity = 1;

    [SerializeField, Min(1)]
    private int maxQuantity = 3;

    [Header("Thiết lập")]
    [SerializeField]
    private bool generateOnStart = true;

    [Header("Danh sách mua sắm hiện tại")]
    [SerializeField]
    private List<ShoppingListItem> shoppingList = new();

    public IReadOnlyList<ShoppingListItem> ShoppingList =>
        shoppingList;
    public bool HasConfiguredList => shoppingList.Count > 0;

    public void ConfigureDayOne(IReadOnlyList<ProductData> products, IReadOnlyList<int> quantities)
    {
        generateOnStart = false;
        shoppingList.Clear();
        if (products == null || quantities == null) return;
        for (int i = 0; i < Mathf.Min(products.Count, quantities.Count); i++)
            if (products[i] != null && quantities[i] > 0)
                shoppingList.Add(new ShoppingListItem(products[i], quantities[i]));
    }

    private void Start()
    {
        if (generateOnStart)
        {
            GenerateShoppingList();
        }
    }

    [ContextMenu("Generate Shopping List")]
    public void GenerateShoppingList()
    {
        shoppingList.Clear();

        List<ProductData> pool = new();

        foreach (ProductData product in availableProducts)
        {
            if (product != null && !pool.Contains(product))
            {
                pool.Add(product);
            }
        }

        if (pool.Count == 0)
        {
            Debug.LogWarning(
                "Chưa có dữ liệu sản phẩm!", this
            );

            return;
        }

        int minTypes = Mathf.Clamp(
            minProductTypes, 1, pool.Count
        );

        int maxTypes = Mathf.Clamp(
            maxProductTypes, minTypes, pool.Count
        );

        int productCount = Random.Range(
            minTypes, maxTypes + 1
        );

        int minQty = Mathf.Max(1, minQuantity);
        int maxQty = Mathf.Max(minQty, maxQuantity);

        for (int i = 0; i < productCount; i++)
        {
            int randomIndex = Random.Range(
                0, pool.Count
            );

            ProductData selectedProduct =
                pool[randomIndex];

            int quantity = Random.Range(
                minQty, maxQty + 1
            );

            shoppingList.Add(
                new ShoppingListItem(
                    selectedProduct, quantity
                )
            );

            pool.RemoveAt(randomIndex);
        }

        PrintShoppingList();
    }

    public bool CollectProduct(ProductData product)
    {
        if (product == null)
            return false;

        foreach (ShoppingListItem item in shoppingList)
        {
            if (item.product == product &&
                !item.IsCompleted)
            {
                item.collectedQuantity++;

                return true;
            }
        }

        return false;
    }

    public bool IsShoppingCompleted()
    {
        if (shoppingList.Count == 0)
            return false;

        foreach (ShoppingListItem item in shoppingList)
        {
            if (!item.IsCompleted)
                return false;
        }

        return true;
    }

    public long GetTotalExpectedPrice()
    {
        long total = 0;

        foreach (ShoppingListItem item in shoppingList)
        {
            if (item.product != null)
            {
                total += (long)item.product.GiaBanLe *
                         item.requiredQuantity;
            }
        }

        return total;
    }

    public void PrintShoppingList()
    {
        Debug.Log(
            "===== SHOPPING LIST: " + gameObject.name +
            " =====", this
        );

        foreach (ShoppingListItem item in shoppingList)
        {
            Debug.Log(
                item.product.TenSanPham +
                " x" + item.requiredQuantity,
                this
            );
        }

        Debug.Log(
            "Tổng tiền dự kiến: " +
            GetTotalExpectedPrice() + " VND",
            this
        );
    }
}
