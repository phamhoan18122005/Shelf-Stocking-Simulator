
using UnityEngine;

public class StoreFinance : MonoBehaviour
{
    public static StoreFinance Instance
    {
        get;
        private set;
    }

    [Header("Thong ke doanh thu")]

    [SerializeField]
    private float totalRevenue = 0f;

    [SerializeField]
    private int totalTransactions = 0;

    [SerializeField]
    private int totalProductsSold = 0;

    [SerializeField]
    private float lastTransactionAmount = 0f;

    public float TotalRevenue => totalRevenue;

    public int TotalTransactions => totalTransactions;

    public int TotalProductsSold => totalProductsSold;

    public float LastTransactionAmount
        => lastTransactionAmount;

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

    // Ghi nhan giao dich ban hang
    public bool RegisterSale(float amount, int quantity)
    {
        if (float.IsNaN(amount) ||
            float.IsInfinity(amount) ||
            amount < 0f ||
            quantity <= 0)
        {
            Debug.LogWarning("Giao dich khong hop le!");
            return false;
        }

        totalRevenue += amount;

        totalTransactions++;

        totalProductsSold += quantity;

        lastTransactionAmount = amount;

        Debug.Log(
            "Giao dich thanh cong: " +
            amount.ToString("N0") + " VND"
        );

        PrintFinanceReport();

        return true;
    }

    // Hien thi bao cao doanh thu
    [ContextMenu("Print Finance Report")]
    public void PrintFinanceReport()
    {
        Debug.Log("===== BAO CAO DOANH THU =====");

        Debug.Log(
            "Tong doanh thu: " +
            totalRevenue.ToString("N0") + " VND"
        );

        Debug.Log(
            "Tong giao dich: " + totalTransactions
        );

        Debug.Log(
            "Tong san pham da ban: " +
            totalProductsSold
        );

        Debug.Log(
            "Giao dich gan nhat: " +
            lastTransactionAmount.ToString("N0") +
            " VND"
        );
    }
}
