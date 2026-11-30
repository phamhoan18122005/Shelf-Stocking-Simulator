
using UnityEngine;

public class CheckoutSystem : MonoBehaviour
{
    public static CheckoutSystem Instance
    {
        get;
        private set;
    }

    [Header("Thong tin quay thanh toan")]

    [SerializeField]
    private string checkoutName = "Checkout 01";

    [Header("Thong ke giao dich tai quay")]

    [SerializeField]
    private int completedTransactions = 0;

    [SerializeField]
    private float checkoutRevenue = 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Xu ly thanh toan cua NPC
    public bool ProcessCheckout(NPCCart cart)
    {
        if (cart == null)
        {
            Debug.LogWarning(
                "Khong tim thay gio hang NPC!"
            );

            return false;
        }

        if (cart.IsEmpty)
        {
            Debug.Log(
                "Gio hang trong. Bo qua thanh toan."
            );

            return false;
        }

        if (StoreFinance.Instance == null)
        {
            Debug.LogError(
                "Khong tim thay StoreFinance!"
            );

            return false;
        }

        // Lay thong tin truoc khi xoa gio hang
        float amount = cart.TotalPrice;

        int quantity = cart.TotalQuantity;

        Debug.Log(
            "===== THANH TOAN: " +
            cart.gameObject.name + " ====="
        );

        Debug.Log("Quay: " + checkoutName);

        cart.PrintCart();

        // Ghi nhan doanh thu cua cua hang
        bool success =
            StoreFinance.Instance.RegisterSale(
                amount,
                quantity
            );

        if (!success)
        {
            return false;
        }

        // Cap nhat thong ke rieng cua quay
        completedTransactions++;

        checkoutRevenue += amount;

        // Lam rong gio hang sau khi thanh toan
        cart.ClearCart();

        Debug.Log(
            "NPC da thanh toan thanh cong: " +
            amount.ToString("N0") + " VND"
        );

        return true;
    }
}
