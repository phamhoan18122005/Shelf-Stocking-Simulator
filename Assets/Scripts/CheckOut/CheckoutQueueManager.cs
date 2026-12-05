
using System.Collections.Generic;
using UnityEngine;

public class CheckoutQueueManager : MonoBehaviour
{
    public static CheckoutQueueManager Instance
    {
        get;
        private set;
    }

    [Header("Diem thanh toan")]
    [SerializeField]
    public NPCDestinationPoint checkoutPoint;

    [Header("Danh sach vi tri xep hang")]
    [SerializeField]
    public List<CheckoutQueuePoint> queuePoints =
        new List<CheckoutQueuePoint>();

    [Header("Danh sach NPC dang xep hang")]
    [SerializeField]
    private List<CustomerAI> customers =
        new List<CustomerAI>();

    [Header("Thong tin theo doi")]
    [SerializeField]
    private int currentCustomerCount;

    [SerializeField]
    private int maxCapacity;

    [SerializeField]
    private bool queueFull;

    [SerializeField]
    private CustomerAI currentCheckoutCustomer;

    [Header("Khu vuc cho phu")]
    public List<CheckoutWaitingPoint> waitingPoints = new();
    [SerializeField] private List<CustomerAI> waitingCustomers = new();
    [SerializeField] private int waitingCustomerCount;

    private bool initialized;

    public Transform GetAssignedWaitingPoint(CustomerAI customer)
    {
        int index = waitingCustomers.IndexOf(customer);
        return index >= 0 && index < waitingPoints.Count
            ? waitingPoints[index].transform : null;
    }

    private bool ValidateWaitingPoints()
    {
        if (waitingPoints == null || waitingPoints.Count == 0) return false;
        var indexes = new HashSet<int>();
        foreach (var point in waitingPoints)
        {
            if (point == null || point.waitingIndex < 1 ||
                point.waitingIndex > waitingPoints.Count ||
                !indexes.Add(point.waitingIndex)) return false;
        }
        return true;
    }

    public int CurrentCustomerCount
        => customers.Count;

    public int MaxCapacity
        => maxCapacity;

    public NPCDestinationPoint CheckoutPoint
        => checkoutPoint;

    public CustomerAI CurrentCheckoutCustomer => currentCheckoutCustomer;

    public bool IsReady
        => initialized;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        customers.Clear();
        waitingCustomers.Clear();
        currentCheckoutCustomer = null;

        if (!ValidateQueuePoints() || !ValidateWaitingPoints())
        {
            Debug.LogError(
                "Cau hinh hang doi khong hop le!",
                this
            );

            enabled = false;
            return;
        }

        // Sap xep theo Queue Index
        queuePoints.Sort(
            (a, b) => a.queueIndex.CompareTo(b.queueIndex)
        );

        // 1 diem thanh toan + cac diem cho
        waitingPoints.Sort((a, b) => a.waitingIndex.CompareTo(b.waitingIndex));
        maxCapacity = queuePoints.Count + 1;

        initialized = true;

        UpdateQueueInfo();

        Debug.Log(
            "CheckoutQueueManager da khoi tao!",
            this
        );

        Debug.Log(
            "Suc chua hang doi: " + maxCapacity,
            this
        );
    }

    private void Update()
    {
        waitingCustomers.RemoveAll(c => c == null || !c.isActiveAndEnabled);
        // Loai bo NPC da bi huy hoac vo hieu hoa
        customers.RemoveAll(
            customer => customer == null ||
                        !customer.isActiveAndEnabled
        );

        if (currentCheckoutCustomer != null &&
            !customers.Contains(currentCheckoutCustomer))
        {
            currentCheckoutCustomer = null;
        }

        UpdateQueueInfo();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Kiem tra cau hinh cac diem xep hang
    private bool ValidateQueuePoints()
    {
        if (checkoutPoint == null)
        {
            Debug.LogError(
                "Chua gan CheckoutPoint!",
                this
            );

            return false;
        }

        if (queuePoints == null ||
            queuePoints.Count == 0)
        {
            Debug.LogError(
                "Chua gan cac QueuePoint!",
                this
            );

            return false;
        }

        HashSet<int> usedIndexes = new HashSet<int>();

        foreach (CheckoutQueuePoint point in queuePoints)
        {
            if (point == null)
            {
                Debug.LogError(
                    "QueuePoint bi thieu!",
                    this
                );

                return false;
            }

            if (point.queueIndex < 1 ||
                point.queueIndex > queuePoints.Count)
            {
                Debug.LogError(
                    "Queue Index khong hop le: " +
                    point.name,
                    this
                );

                return false;
            }

            if (!usedIndexes.Add(point.queueIndex))
            {
                Debug.LogError(
                    "Queue Index bi trung: " +
                    point.queueIndex,
                    this
                );

                return false;
            }
        }

        return true;
    }

    // Kiem tra hang doi da day chua
    public bool IsQueueFull()
    {
        return !initialized ||
               customers.Count >= maxCapacity;
    }

    // Dang ky NPC vao hang doi
    public bool JoinQueue(CustomerAI customer)
    {
        if (!initialized ||
            customer == null ||
            !customer.isActiveAndEnabled)
        {
            return false;
        }

        // Khong them trung NPC
        if (customers.Contains(customer))
        {
            return true;
        }

        // FIFO: khong cho NPC moi vuot qua NPC dang cho.
        if (IsQueueFull() || (waitingCustomers.Count > 0 &&
                              waitingCustomers[0] != customer))
        {
            if (!waitingCustomers.Contains(customer))
            {
                waitingCustomers.Add(customer);
                Debug.Log(customer.name + " da vao danh sach cho phu.", this);
                UpdateQueueInfo();
            }
            return false;
        }

        waitingCustomers.Remove(customer);
        customers.Add(customer);

        UpdateQueueInfo();

        Debug.Log(
            customer.name +
            " da tham gia hang doi. Vi tri: " +
            GetQueuePosition(customer),
            this
        );

        return true;
    }

    // Kiem tra NPC co trong hang doi khong
    public bool IsInQueue(CustomerAI customer)
    {
        return customer != null &&
               customers.Contains(customer);
    }

    // Lay vi tri cua NPC trong danh sach
    public int GetQueuePosition(CustomerAI customer)
    {
        if (customer == null)
        {
            return -1;
        }

        return customers.IndexOf(customer);
    }

    // Lay diem den duoc phan cong cho NPC
    public Transform GetAssignedPoint(CustomerAI customer)
    {
        int index = GetQueuePosition(customer);

        if (index < 0)
        {
            return null;
        }

        // NPC dau hang di den quay thanh toan
        if (index == 0)
        {
            return checkoutPoint.transform;
        }

        // Cac NPC con lai di den QueuePoint
        int queuePointIndex = index - 1;

        if (queuePointIndex >= queuePoints.Count)
        {
            return null;
        }

        return queuePoints[queuePointIndex].transform;
    }

    // Kiem tra NPC co dung dau hang khong
    public bool IsFirstInQueue(CustomerAI customer)
    {
        return customer != null &&
               customers.Count > 0 &&
               customers[0] == customer;
    }

    // Kiem tra NPC co quyen thanh toan khong
    public bool CanCheckout(CustomerAI customer)
    {
        if (!initialized ||
            !IsFirstInQueue(customer))
        {
            return false;
        }

        return currentCheckoutCustomer == null ||
               currentCheckoutCustomer == customer;
    }

    // Danh dau NPC bat dau thanh toan
    public bool BeginCheckout(CustomerAI customer)
    {
        if (!CanCheckout(customer))
        {
            return false;
        }

        if (currentCheckoutCustomer == customer)
        {
            return true;
        }

        currentCheckoutCustomer = customer;

        Debug.Log(
            customer.name + " bat dau thanh toan.",
            this
        );

        return true;
    }

    // Hoan thanh thanh toan va giai phong luot
    public bool CompleteCheckout(CustomerAI customer)
    {
        if (customer == null ||
            currentCheckoutCustomer != customer ||
            !IsFirstInQueue(customer))
        {
            return false;
        }

        currentCheckoutCustomer = null;

        customers.Remove(customer);

        UpdateQueueInfo();

        Debug.Log(
            customer.name +
            " da hoan thanh luot thanh toan.",
            this
        );

        PrintQueue();

        return true;
    }

    // Xoa NPC khoi hang doi
    public void LeaveQueue(CustomerAI customer)
    {
        if (customer == null)
        {
            return;
        }

        if (currentCheckoutCustomer == customer)
        {
            currentCheckoutCustomer = null;
        }

        waitingCustomers.Remove(customer);
        if (customers.Remove(customer))
        {
            Debug.Log(
                customer.name + " da roi hang doi.",
                this
            );
        }

        UpdateQueueInfo();
    }

    // Cap nhat thong tin hien thi Inspector
    private void UpdateQueueInfo()
    {
        waitingCustomerCount = waitingCustomers.Count;
        currentCustomerCount = customers.Count;

        queueFull = IsQueueFull();
    }

    // In danh sach NPC dang xep hang
    [ContextMenu("Print Queue")]
    public void PrintQueue()
    {
        Debug.Log(
            "===== CHECKOUT QUEUE =====",
            this
        );

        Debug.Log(
            "So NPC: " +
            customers.Count + "/" + maxCapacity,
            this
        );

        for (int i = 0; i < customers.Count; i++)
        {
            CustomerAI customer = customers[i];

            if (customer == null)
            {
                continue;
            }

            Transform assignedPoint =
                GetAssignedPoint(customer);

            string pointName =
                assignedPoint != null
                ? assignedPoint.name
                : "Khong co vi tri";

            Debug.Log(
                "Index " + i +
                " | " + customer.name +
                " | Diem den: " + pointName,
                this
            );
        }
    }
}
