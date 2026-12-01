
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class FCartManager : MonoBehaviour
{
    [Header("Danh sach san pham")]
    public Transform productContent;
    public List<FProductCardUI> products = new List<FProductCardUI>();

    [Header("Giao dien gio hang")]
    public TMP_Text tongTienText;
    public TMP_Text soSanPhamText;
    public GameObject gioHangTrong;

    [Header("Danh sach trong gio hang")]
    public Transform cartItemsContainer;
    public TMP_Text cartItemTemplate;

    // Luu thu tu san pham duoc them vao gio
    private readonly List<FProductCardUI> cartOrder =
        new List<FProductCardUI>();

    // Luu cac dong UI da tao
    private readonly Dictionary<FProductCardUI, TMP_Text> cartRows =
        new Dictionary<FProductCardUI, TMP_Text>();

    private void Start()
    {
        if (productContent != null)
        {
            products = new List<FProductCardUI>(
                productContent.GetComponentsInChildren<FProductCardUI>(true)
            );
        }

        foreach (FProductCardUI product in products)
        {
            if (product == null) continue;

            product.OnQuantityChanged -= OnProductChanged;
            product.OnQuantityChanged += OnProductChanged;
        }

        if (cartItemTemplate != null)
            cartItemTemplate.gameObject.SetActive(false);

        UpdateCart();
    }

    private void OnProductChanged(FProductCardUI product)
    {
        if (product.Quantity > 0)
        {
            // Chi them vao cuoi khi chua co trong gio
            if (!cartOrder.Contains(product))
                cartOrder.Add(product);
        }
        else
        {
            // Het so luong thi xoa khoi gio
            cartOrder.Remove(product);

            if (cartRows.TryGetValue(product, out TMP_Text row))
            {
                if (row != null)
                    Destroy(row.gameObject);

                cartRows.Remove(product);
            }
        }

        UpdateCart();
    }

    public void UpdateCart()
    {
        float total = 0f;
        int totalQuantity = 0;

        // Dong bo danh sach khi khoi tao hoac goi UpdateCart
        foreach (FProductCardUI product in products)
        {
            if (product == null) continue;

            if (product.Quantity > 0 && !cartOrder.Contains(product))
                cartOrder.Add(product);
        }

        // Xoa san pham khong con so luong
        for (int i = cartOrder.Count - 1; i >= 0; i--)
        {
            FProductCardUI product = cartOrder[i];

            if (product != null && product.Quantity > 0)
                continue;

            if (cartRows.TryGetValue(product, out TMP_Text oldRow))
            {
                if (oldRow != null)
                    Destroy(oldRow.gameObject);

                cartRows.Remove(product);
            }

            cartOrder.RemoveAt(i);
        }

        // Hien thi theo thu tu da them vao gio
        foreach (FProductCardUI product in cartOrder)
        {
            int quantity = product.Quantity;
            float subtotal = product.Price * quantity;

            total += subtotal;
            totalQuantity += quantity;

            if (cartItemsContainer == null || cartItemTemplate == null)
                continue;

            if (!cartRows.TryGetValue(product, out TMP_Text row)
                || row == null)
            {
                row = Instantiate(
                    cartItemTemplate,
                    cartItemsContainer
                );

                cartRows[product] = row;
                row.gameObject.SetActive(true);
            }

            row.text = product.ProductName +
                " x " + quantity +
                "     $" + subtotal.ToString("N0");
        }

        if (tongTienText != null)
            tongTienText.text = "$" + total.ToString("N0");

        if (soSanPhamText != null)
            soSanPhamText.text = totalQuantity.ToString();

        if (gioHangTrong != null)
            gioHangTrong.SetActive(totalQuantity == 0);
    }

    private void OnDestroy()
    {
        foreach (FProductCardUI product in products)
        {
            if (product != null)
                product.OnQuantityChanged -= OnProductChanged;
        }
    }
}
