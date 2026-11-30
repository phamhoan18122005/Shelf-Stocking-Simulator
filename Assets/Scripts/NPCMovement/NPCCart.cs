
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class NPCCartItem
{
    public ProductData product;
    public int quantity;

    public float TotalPrice
    {
        get
        {
            return product != null
                ? product.price * quantity
                : 0f;
        }
    }
}

public class NPCCart : MonoBehaviour
{
    [Header("Danh sach san pham trong gio hang")]
    [SerializeField]
    private List<NPCCartItem> cartItems =
        new List<NPCCartItem>();

    [Header("Thong tin gio hang")]
    [SerializeField]
    private int totalQuantity;

    [SerializeField]
    private float totalPrice;

    public IReadOnlyList<NPCCartItem> CartItems
    {
        get { return cartItems; }
    }

    public int TotalQuantity
    {
        get { return totalQuantity; }
    }

    public float TotalPrice
    {
        get { return totalPrice; }
    }

    public bool IsEmpty
    {
        get { return cartItems.Count == 0; }
    }

    // Them san pham vao gio hang
    public void AddProduct(ProductData product, int quantity)
    {
        if (product == null || quantity <= 0)
            return;

        NPCCartItem existingItem = cartItems.Find(
            item => item.product == product
        );

        if (existingItem != null)
        {
            existingItem.quantity += quantity;
        }
        else
        {
            NPCCartItem newItem = new NPCCartItem();

            newItem.product = product;
            newItem.quantity = quantity;

            cartItems.Add(newItem);
        }

        UpdateCartInfo();

        Debug.Log(
            "Da them vao gio hang: " +
            product.productName + " x" + quantity,
            this
        );
    }

    // Lay so luong cua mot san pham trong gio
    public int GetProductQuantity(ProductData product)
    {
        NPCCartItem item = cartItems.Find(
            x => x.product == product
        );

        return item != null ? item.quantity : 0;
    }

    // Cap nhat tong so luong va tong tien
    private void UpdateCartInfo()
    {
        totalQuantity = 0;
        totalPrice = 0f;

        foreach (NPCCartItem item in cartItems)
        {
            if (item.product == null)
                continue;

            totalQuantity += item.quantity;
            totalPrice += item.TotalPrice;
        }
    }

    // Hien thi thong tin gio hang
    public void PrintCart()
    {
        Debug.Log(
            "===== GIO HANG: " + gameObject.name + " =====",
            this
        );

        foreach (NPCCartItem item in cartItems)
        {
            if (item.product == null)
                continue;

            Debug.Log(
                item.product.productName +
                " x" + item.quantity +
                " | Thanh tien: " +
                item.TotalPrice.ToString("N0") + " VND",
                this
            );
        }

        Debug.Log(
            "Tong so luong: " + totalQuantity,
            this
        );

        Debug.Log(
            "Tong tien gio hang: " +
            totalPrice.ToString("N0") + " VND",
            this
        );
    }

    // Xoa toan bo gio hang
    public void ClearCart()
    {
        cartItems.Clear();
        UpdateCartInfo();

        Debug.Log("Da lam rong gio hang!", this);
    }
}
