using UnityEngine;

public class CheckoutSystem : MonoBehaviour
{
    public static CheckoutSystem Instance { get; private set; }

    [SerializeField] private string checkoutName = "Checkout 01";
    [SerializeField] private int completedTransactions;
    [SerializeField] private long checkoutRevenue;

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
            Instance = null;
    }

    public bool ProcessCheckout(NPCCart cart)
    {
        if (cart == null || cart.IsEmpty)
        {
            Debug.LogWarning("Khong the thanh toan gio hang rong hoac khong ton tai.", this);
            return false;
        }

        long amount = cart.TotalPrice;
        int quantity = cart.TotalQuantity;
        if (amount <= 0 || quantity <= 0)
        {
            Debug.LogWarning("Gio hang co gia tri hoac so luong khong hop le.", cart);
            return false;
        }

        Debug.Log("===== THANH TOAN: " + cart.gameObject.name + " =====", this);
        Debug.Log("Quay: " + checkoutName, this);
        cart.PrintCart();

        EconomyManager economy = EconomyManager.Instance;
        if (economy != null)
        {
            economy.Thu(amount, LoaiGiaoDich.BanHang);
            if (TongKetNgay.Instance != null)
                TongKetNgay.Instance.GhiKhachPhucVu();
        }
        else if (StoreFinance.Instance == null || !StoreFinance.Instance.RegisterSale(amount, quantity))
        {
            Debug.LogError("Khong co he thong kinh te de ghi nhan giao dich.", this);
            return false;
        }

        if (QuanLyNgayMot.Instance != null)
            QuanLyNgayMot.Instance.GhiNhanKhachNpc(amount, quantity);

        completedTransactions++;
        checkoutRevenue += amount;
        cart.ClearCart();

        Debug.Log("NPC da thanh toan thanh cong: " + amount.ToString("N0") + " VND", this);
        return true;
    }
}
