
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CustomerAI : MonoBehaviour
{
    public enum CustomerState
    {
        Moving,
        Rotating,
        Shopping,
        CheckingOut,
        Finished,
        Failed,
        WaitingForQueue,
        MovingToQueue,
        WaitingInQueue,
        LeavingCheckout,
        MovingToWaitingPoint,
        WaitingForQueueSpace
    }

    [Header("Cac diem bat buoc")]
    public NPCDestinationPoint entrancePoint;
    public NPCDestinationPoint checkoutPoint;
    public NPCDestinationPoint exitPoint;

    [Header("Cau hinh di chuyen")]
    public float arrivalTolerance = 0.1f;
    public float sampleDistance = 1f;

    [Header("Khoang cach dung theo loai diem den")]
    [Min(0.05f)]
    public float entranceStoppingDistance = 1.5f;

    [Min(0.05f)]
    public float shoppingStoppingDistance = 0.8f;

    [Min(0.05f)]
    public float queueStoppingDistance = 0.05f;

    [Min(0.05f)]
    public float exitStoppingDistance = 1.5f;

    [Header("Cau hinh xoay nguoi")]
    public float rotationSpeed = 360f;
    public float rotationTolerance = 2f;

    [Header("Cau hinh hang doi")]
    [Min(0.1f)]
    public float queueRetryInterval = 1f;

    [Min(0.1f)]
    public float checkoutClearDistance = 1.2f;

    [Header("Thong tin theo doi")]
    [SerializeField]
    private CustomerState currentState;

    [SerializeField]
    private List<NPCDestinationPoint> shoppingRoute
        = new List<NPCDestinationPoint>();

    [SerializeField]
    private int currentIndex;

    [SerializeField]
    private float waitTimer;

    [Header("Thong tin hang doi")]
    [SerializeField]
    private int queuePosition = -1;

    [SerializeField]
    private Transform assignedQueuePoint;

    [SerializeField]
    private bool checkoutCompleted;

    [SerializeField] private Transform assignedWaitingPoint;
    private float queueRetryTimer;

    private Vector3 checkoutStandPosition;
    private float giaTriChiuGia = 1f;

    private NavMeshAgent agent;
    private NPCShoppingList shoppingList;
    private NPCCart npcCart;

    private CheckoutQueueManager queueManager;

    private readonly Dictionary<int, ShelfInventory>
        plannedShelves = new();

    private readonly Dictionary<int, ProductData>
        plannedProducts = new();

    private readonly Dictionary<int, int>
        plannedQuantities = new();

    private NPCDestinationPoint CurrentPoint
    {
        get { return shoppingRoute[currentIndex]; }
    }

    public bool IsFinished
    {
        get
        {
            return currentState == CustomerState.Finished;
        }
    }

    public bool IsFailed
    {
        get
        {
            return currentState == CustomerState.Failed;
        }
    }

    public string LastError { get; private set; }
    public bool IsWaitingForPlayerCheckout => currentState == CustomerState.CheckingOut && !checkoutCompleted;
    public NPCCart ShoppingCart => npcCart;

    public void Initialize(
        NPCDestinationPoint entrance,
        NPCDestinationPoint checkout,
        NPCDestinationPoint exit)
    {
        entrancePoint = entrance;
        checkoutPoint = checkout;
        exitPoint = exit;
    }

    private void Start()
    {
        float loaiKhach = Random.value;
        giaTriChiuGia = loaiKhach < 0.3f ? 0.9f : loaiKhach < 0.8f ? 1f : 1.1f;
        agent = GetComponent<NavMeshAgent>();

        if (!agent.isOnNavMesh)
        {
            StopWithError(
                "NPC khong nam tren NavMesh!"
            );
            return;
        }

        if (entrancePoint == null ||
            checkoutPoint == null ||
            exitPoint == null)
        {
            StopWithError(
                "Thieu diem den bat buoc!"
            );
            return;
        }

        shoppingList = GetComponent<NPCShoppingList>();
        npcCart = GetComponent<NPCCart>();

        if (npcCart == null)
        {
            StopWithError(
                "Thieu component NPCCart!"
            );
            return;
        }

        if (shoppingList == null ||
            ShelfInventoryManager.Instance == null)
        {
            StopWithError(
                "Thieu NPCShoppingList hoac ShelfInventoryManager!"
            );
            return;
        }

        queueManager = CheckoutQueueManager.Instance;

        if (queueManager == null ||
            !queueManager.IsReady ||
            !queueManager.isActiveAndEnabled)
        {
            StopWithError(
                "CheckoutQueueManager chua san sang!"
            );
            return;
        }

        if (queueManager.CheckoutPoint != checkoutPoint)
        {
            StopWithError(
                "CheckoutPoint cua NPC va QueueManager khong trung nhau!"
            );
            return;
        }

        queuePosition = -1;
        assignedQueuePoint = null;
        checkoutCompleted = false;

        if (!shoppingList.HasConfiguredList)
            shoppingList.GenerateShoppingList();

        GenerateShoppingRoute();

        currentIndex = 0;

        MoveToCurrentDestination();
    }

    private void Update()
    {
        switch (currentState)
        {
            case CustomerState.Moving:
                CheckArrival();
                break;

            case CustomerState.Rotating:
                RotateToLookPoint();
                break;

            case CustomerState.Shopping:
                UpdateWaiting();
                break;

            case CustomerState.CheckingOut:
                // Wait for the player to open the checkout UI and confirm payment.
                break;

            case CustomerState.WaitingForQueue:
            case CustomerState.MovingToWaitingPoint:
            case CustomerState.WaitingForQueueSpace:
                UpdateWaitingForQueue();
                break;

            case CustomerState.MovingToQueue:
            case CustomerState.WaitingInQueue:
                UpdateQueueMovement();
                break;

            case CustomerState.LeavingCheckout:
                UpdateLeavingCheckout();
                break;

            case CustomerState.Finished:
            case CustomerState.Failed:
                break;
        }
    }

    // Tao hanh trinh mua sam
    private void GenerateShoppingRoute()
    {
        shoppingRoute.Clear();
        plannedShelves.Clear();
        plannedProducts.Clear();
        plannedQuantities.Clear();

        shoppingRoute.Add(entrancePoint);

        foreach (var item in shoppingList.ShoppingList)
        {
            int quantity =
                item.requiredQuantity -
                item.collectedQuantity;

            if (item.product == null ||
                quantity <= 0)
            {
                continue;
            }

            ShelfInventory shelf =
                ShelfInventoryManager.Instance
                .FindShelfWithProduct(
                    item.product,
                    quantity
                );

            if (shelf == null)
            {
                Debug.LogWarning(
                    "Khong du hang: " +
                    item.product.TenSanPham,
                    this
                );

                continue;
            }

            int index = shoppingRoute.Count;

            plannedShelves.Add(index, shelf);

            plannedProducts.Add(
                index,
                item.product
            );

            plannedQuantities.Add(
                index,
                quantity
            );

            shoppingRoute.Add(
                shelf.destinationPoint
            );
        }

        shoppingRoute.Add(checkoutPoint);
        shoppingRoute.Add(exitPoint);

        string routeText = "";

        foreach (NPCDestinationPoint point
                 in shoppingRoute)
        {
            routeText += point.name + " -> ";
        }

        Debug.Log(
            "Hanh trinh: " + routeText + "END",
            this
        );
    }

    // Lay san pham tai ke hang
    private void PurchaseAtCurrentPoint()
    {
        if (!plannedShelves.TryGetValue(
            currentIndex,
            out ShelfInventory shelf))
        {
            return;
        }

        ProductData product =
            plannedProducts[currentIndex];

        int quantity =
            plannedQuantities[currentIndex];

        if (shelf == null)
        {
            Debug.LogWarning(
                "Bo qua do khong tim thay ke: " +
                product.TenSanPham,
                this
            );

            return;
        }

        int gia = product.GiaBanLe;
        float giaMuaNgay = 1.2f * giaTriChiuGia * product.GiaDeXuat;
        float giaTuChoi = 1.5f * giaTriChiuGia * product.GiaDeXuat;
        bool muaDuoc = gia <= giaMuaNgay || (gia <= giaTuChoi && Random.value < 0.5f);
        if (!muaDuoc)
        {
            Debug.Log(name + " bo qua " + product.TenSanPham + " vi gia " + gia + " cao hon muc chap nhan.", this);
            return;
        }

        if (!shelf.TakeProduct(product, quantity))
        {
            Debug.LogWarning("Bo qua do khong du hang: " + product.TenSanPham, this);
            return;
        }

        for (int i = 0; i < quantity; i++)
        {
            shoppingList.CollectProduct(product);
        }

        npcCart.AddProduct(product, quantity);

        Debug.Log(
            name + " da lay: " +
            product.TenSanPham +
            " x" + quantity,
            this
        );

        npcCart.PrintCart();
    }

    // In ket qua mua sam
    private void PrintPurchaseSummary()
    {
        long total = 0;

        foreach (var item in shoppingList.ShoppingList)
        {
            if (item.product == null)
                continue;

            total += (long)item.product.GiaBanLe *
                     item.collectedQuantity;

            Debug.Log(
                item.product.TenSanPham + ": " +
                item.collectedQuantity + "/" +
                item.requiredQuantity,
                this
            );
        }

        Debug.Log(
            "Tong tien hang da lay: " +
            total + " VND",
            this
        );

        Debug.Log(
            "Hoan thanh danh sach: " +
            shoppingList.IsShoppingCompleted(),
            this
        );
    }

    // Di chuyen den diem hien tai
    private void MoveToCurrentDestination()
    {
        if (currentIndex >= shoppingRoute.Count)
        {
            FinishShopping();
            return;
        }

        NPCDestinationPoint point = CurrentPoint;

        // Khong di thang den quay thanh toan
        if (point == checkoutPoint)
        {
            // Gio hang trong thi khong can xep hang
            if (npcCart.IsEmpty)
            {
                Debug.Log(
                    name + " co gio hang trong. Bo qua thanh toan.",
                    this
                );

                MoveToNextPoint();
                return;
            }

            StartQueueing();
            return;
        }

        MoveToPosition(
            point.transform.position,
            point.name,
            CustomerState.Moving
        );
    }

    private float GetStoppingDistance(CustomerState nextState)
    {
        // Xep hang va cho phu can dung chinh xac
        if (nextState == CustomerState.MovingToQueue ||
            nextState == CustomerState.MovingToWaitingPoint)
        {
            return queueStoppingDistance;
        }

        // Giu khoang cach dung chinh xac khi roi quay
        if (nextState == CustomerState.LeavingCheckout)
        {
            return queueStoppingDistance;
        }

        if (nextState == CustomerState.Moving)
        {
            if (CurrentPoint == entrancePoint)
                return entranceStoppingDistance;

            if (CurrentPoint == exitPoint)
                return exitStoppingDistance;

            return shoppingStoppingDistance;
        }

        return queueStoppingDistance;
    }

    // Ham di chuyen dung chung
    private bool MoveToPosition(
        Vector3 position,
        string destinationName,
        CustomerState nextState)
    {
        if (agent == null ||
            !agent.isOnNavMesh)
        {
            StopWithError(
                "NPC khong nam tren NavMesh!"
            );

            return false;
        }

        NavMeshQueryFilter filter =
            new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };

        if (!NavMesh.SamplePosition(
            position,
            out NavMeshHit hit,
            sampleDistance,
            filter))
        {
            StopWithError(
                "Diem den ngoai NavMesh: " +
                destinationName
            );

            return false;
        }

        NavMeshPath path = new NavMeshPath();

        if (!agent.CalculatePath(
            hit.position,
            path) ||
            path.status !=
            NavMeshPathStatus.PathComplete)
        {
            StopWithError(
                "Khong tim duoc duong den: " +
                destinationName
            );

            return false;
        }

        agent.stoppingDistance = GetStoppingDistance(nextState);

        agent.updateRotation = true;
        agent.isStopped = false;

        if (!agent.SetPath(path))
        {
            StopWithError(
                "Khong the gan duong di!"
            );

            return false;
        }

        currentState = nextState;

        Debug.Log(
            name + " dang di den: " +
            destinationName,
            this
        );

        return true;
    }

    // Kiem tra da den dich
    private bool HasArrived()
    {
        if (agent == null || !agent.isOnNavMesh)
            return false;

        if (agent.pathPending)
            return false;

        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            StopWithError("Duong di khong hop le!");
            return false;
        }

        float remaining = agent.remainingDistance;

        if (float.IsInfinity(remaining) ||
            float.IsNaN(remaining))
        {
            return false;
        }

        bool isWithinDistance =
            remaining <= agent.stoppingDistance +
                        arrivalTolerance;

        if (!isWithinDistance)
            return false;

        // Entrance va Exit khong can dung han
        if (currentState == CustomerState.Moving)
        {
            if (CurrentPoint == entrancePoint ||
                CurrentPoint == exitPoint)
            {
                return true;
            }
        }

        // Ke hang, hang doi va thanh toan
        // van phai dung lai truoc khi xu ly
        return agent.velocity.sqrMagnitude < 0.01f;
    }

    private void CheckArrival()
    {
        if (HasArrived())
        {
            OnArrived();
        }
    }

    private void StopAgent()
    {
        if (agent != null &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    // Xu ly khi den diem mua sam
    private void OnArrived()
    {
        StopAgent();

        Debug.Log(
            name + " da den: " +
            CurrentPoint.name,
            this
        );

        if (CurrentPoint == exitPoint)
        {
            FinishShopping();
            return;
        }

        if (CurrentPoint == entrancePoint)
        {
            MoveToNextPoint();
            return;
        }

        if (CurrentPoint.lookPoint != null)
        {
            agent.updateRotation = false;

            currentState =
                CustomerState.Rotating;
        }
        else
        {
            StartWaiting();
        }
    }

    // Xoay NPC ve huong chi dinh
    private bool RotateTowardsDirection(
        Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return true;

        agent.updateRotation = false;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation =
            Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );

        return Quaternion.Angle(
            transform.rotation,
            targetRotation
        ) <= rotationTolerance;
    }

    // Xoay ve LookPoint cua ke hang
    private void RotateToLookPoint()
    {
        if (CurrentPoint.lookPoint == null)
        {
            StartWaiting();
            return;
        }

        Vector3 direction =
            CurrentPoint.lookPoint.position -
            transform.position;

        if (RotateTowardsDirection(direction))
        {
            StartWaiting();
        }
    }

    // Bat dau cho tai ke hang
    private void StartWaiting()
    {
        waitTimer = Mathf.Max(
            0f,
            CurrentPoint.waitTime
        );

        currentState = CustomerState.Shopping;

        Debug.Log(
            name + " dang xem hang tai: " +
            CurrentPoint.name,
            this
        );
    }

    // ========================================
    // HE THONG XEP HANG
    // ========================================

    private bool ValidateQueueManager()
    {
        if (queueManager == null ||
            !queueManager.IsReady ||
            !queueManager.isActiveAndEnabled)
        {
            StopWithError(
                "CheckoutQueueManager khong san sang!"
            );

            return false;
        }

        return true;
    }

    // Bat dau dang ky hang doi
    private void StartQueueing()
    {
        if (!ValidateQueueManager())
            return;

        StopAgent();

        assignedQueuePoint = null;
        queuePosition = -1;

        currentState =
            CustomerState.WaitingForQueue;

        queueRetryTimer = 0f;

        Debug.Log(
            name + " yeu cau tham gia hang doi.",
            this
        );

        TryJoinQueue();
    }

    // Thu dang ky vao hang doi
    private void TryJoinQueue()
    {
        if (!ValidateQueueManager())
            return;

        if (!queueManager.JoinQueue(this))
        {
            queueRetryTimer = Mathf.Max(0.1f, queueRetryInterval);
            RefreshWaitingDestination();
            return;
        }

        assignedWaitingPoint = null;
        queuePosition = queueManager.GetQueuePosition(this);
        RefreshQueueDestination();
    }

    private void RefreshWaitingDestination()
    {
        Transform point = queueManager.GetAssignedWaitingPoint(this);
        if (point == null)
        {
            // Het ca diem cho phu: giu thu tu FIFO, cho tai cho.
            if (currentState != CustomerState.WaitingForQueue)
                StopAgent();
            assignedWaitingPoint = null;
            currentState = CustomerState.WaitingForQueue;
            return;
        }
        if (point == assignedWaitingPoint &&
            (currentState == CustomerState.MovingToWaitingPoint ||
             currentState == CustomerState.WaitingForQueueSpace)) return;

        assignedWaitingPoint = point;
        MoveToPosition(point.position, point.name,
                       CustomerState.MovingToWaitingPoint);
    }

    private void UpdateWaitingForQueue()
    {
        if (!ValidateQueueManager()) return;
        queueRetryTimer -= Time.deltaTime;
        if (queueRetryTimer <= 0f)
        {
            TryJoinQueue();
            if (currentState != CustomerState.WaitingForQueue &&
                currentState != CustomerState.MovingToWaitingPoint &&
                currentState != CustomerState.WaitingForQueueSpace) return;
        }
        if (currentState == CustomerState.MovingToWaitingPoint && HasArrived())
        {
            StopAgent();
            currentState = CustomerState.WaitingForQueueSpace;
            Debug.Log(name + " da den diem cho: " + assignedWaitingPoint.name, this);
        }
        if (currentState == CustomerState.WaitingForQueueSpace && assignedWaitingPoint != null)
            RotateTowardsDirection(assignedWaitingPoint.forward);
    }

    // Cap nhat vi tri duoc phan cong
    private void RefreshQueueDestination()
    {
        if (!ValidateQueueManager())
            return;

        Transform newPoint =
            queueManager.GetAssignedPoint(this);

        if (newPoint == null)
        {
            StopWithError(
                "Khong tim thay vi tri xep hang!"
            );

            return;
        }

        queuePosition =
            queueManager.GetQueuePosition(this);

        assignedQueuePoint = newPoint;

        Debug.Log(
            name + " duoc phan cong: " +
            assignedQueuePoint.name +
            " | Queue Index: " + queuePosition,
            this
        );

        MoveToPosition(
            assignedQueuePoint.position,
            assignedQueuePoint.name,
            CustomerState.MovingToQueue
        );
    }

    // Di chuyen va cho trong hang doi
    private void UpdateQueueMovement()
    {
        if (!ValidateQueueManager())
            return;

        if (!queueManager.IsInQueue(this))
        {
            StartQueueing();
            return;
        }

        Transform newPoint =
            queueManager.GetAssignedPoint(this);

        if (newPoint == null)
        {
            StopWithError(
                "Vi tri xep hang khong hop le!"
            );

            return;
        }

        queuePosition =
            queueManager.GetQueuePosition(this);

        // NPC phia truoc da roi di
        // Vi tri cua NPC nay thay doi
        if (newPoint != assignedQueuePoint)
        {
            RefreshQueueDestination();
            return;
        }

        if (currentState ==
            CustomerState.MovingToQueue)
        {
            if (!HasArrived())
                return;

            StopAgent();

            currentState =
                CustomerState.WaitingInQueue;

            Debug.Log(
                name + " da den vi tri: " +
                assignedQueuePoint.name,
                this
            );
        }

        // NPC dau hang
        if (queuePosition == 0 &&
            assignedQueuePoint ==
            checkoutPoint.transform)
        {
            Vector3 direction;

            if (checkoutPoint.lookPoint != null)
            {
                direction =
                    checkoutPoint.lookPoint.position -
                    transform.position;
            }
            else
            {
                direction =
                    checkoutPoint.transform.forward;
            }

            bool rotationCompleted =
                RotateTowardsDirection(direction);

            if (rotationCompleted &&
                queueManager.CanCheckout(this))
            {
                StartCheckout();
            }
        }
        else
        {
            // Xoay NPC theo huong QueuePoint
            RotateTowardsDirection(
                assignedQueuePoint.forward
            );
        }
    }

    // ========================================
    // HE THONG THANH TOAN
    // ========================================

    private void StartCheckout()
    {
        if (!ValidateQueueManager())
            return;

        if (!queueManager.BeginCheckout(this))
            return;

        StopAgent();

        checkoutStandPosition =
            transform.position;

        waitTimer = Mathf.Max(
            0f,
            checkoutPoint.waitTime
        );

        currentState =
            CustomerState.CheckingOut;

        PrintPurchaseSummary();

        Debug.Log(
            name + " dang thanh toan...",
            this
        );
    }

    // Dem thoi gian mua hang va thanh toan
    private void UpdateWaiting()
    {
        waitTimer -= Time.deltaTime;

        if (waitTimer > 0f)
            return;

        waitTimer = 0f;

        if (currentState ==
            CustomerState.Shopping)
        {
            PurchaseAtCurrentPoint();

            MoveToNextPoint();

            return;
        }

    }

    public bool CompletePlayerCheckout()
    {
        if (!IsWaitingForPlayerCheckout || !ValidateQueueManager() ||
            !queueManager.CanCheckout(this) || !CheckoutCart())
            return false;

        checkoutCompleted = true;
        Debug.Log(name + " da duoc nguoi choi thanh toan.", this);
        StartLeavingCheckout();
        return true;
    }

    // Thanh toan gio hang
    private bool CheckoutCart()
    {
        if (npcCart == null)
        {
            Debug.LogError(
                "NPC khong co NPCCart!",
                this
            );

            return false;
        }

        if (npcCart.IsEmpty)
        {
            Debug.Log(
                "Gio hang trong!",
                this
            );

            return true;
        }

        if (CheckoutSystem.Instance == null)
        {
            Debug.LogError(
                "Khong tim thay CheckoutSystem!",
                this
            );

            return false;
        }

        return CheckoutSystem.Instance
            .ProcessCheckout(npcCart);
    }

    // ========================================
    // ROI QUAY THANH TOAN
    // ========================================

    private void StartLeavingCheckout()
    {
        currentIndex++;

        if (currentIndex >= shoppingRoute.Count)
        {
            StopWithError(
                "Khong tim thay diem roi quay!"
            );

            return;
        }

        MoveToPosition(
            CurrentPoint.transform.position,
            CurrentPoint.name,
            CustomerState.LeavingCheckout
        );
    }

    // Kiem tra NPC da roi xa quay chua
    private void UpdateLeavingCheckout()
    {
        if (!ValidateQueueManager())
            return;

        Vector3 difference =
            transform.position -
            checkoutStandPosition;

        difference.y = 0f;

        float distance =
            difference.magnitude;

        float requiredDistance = Mathf.Max(
            checkoutClearDistance,
            agent.radius * 2f + 0.2f
        );

        if (distance >= requiredDistance)
        {
            if (!ReleaseCheckoutSlot())
                return;

            // Tiep tuc di den ExitPoint
            currentState =
                CustomerState.Moving;

            return;
        }

        // ExitPoint qua gan quay thanh toan
        if (HasArrived())
        {
            StopWithError(
                "ExitPoint qua gan CheckoutPoint. Hay di chuyen ExitPoint ra xa hon!"
            );
        }
    }

    // Giai phong luot thanh toan
    private bool ReleaseCheckoutSlot()
    {
        if (!queueManager.CompleteCheckout(this))
        {
            StopWithError(
                "Khong the giai phong luot thanh toan!"
            );

            return false;
        }

        queuePosition = -1;

        assignedQueuePoint = null;

        Debug.Log(
            name + " da roi khoi quay thanh toan.",
            this
        );

        return true;
    }

    // ========================================
    // KET THUC HANH TRINH
    // ========================================

    private void MoveToNextPoint()
    {
        currentIndex++;

        MoveToCurrentDestination();
    }

    private void FinishShopping()
    {
        StopAgent();

        LeaveQueueIfNeeded();

        currentState =
            CustomerState.Finished;

        Debug.Log(
            name + " da hoan thanh mua sam!",
            this
        );
    }

    private void LeaveQueueIfNeeded()
    {
        assignedWaitingPoint = null;
        if (queueManager != null)
        {
            queueManager.LeaveQueue(this);
        }

        queuePosition = -1;
        assignedQueuePoint = null;
    }

    private void StopWithError(string message)
    {
        LastError = message;
        Debug.LogError(message, this);

        StopAgent();

        LeaveQueueIfNeeded();

        currentState =
            CustomerState.Failed;

        enabled = false;
    }

    private void OnDisable()
    {
        LeaveQueueIfNeeded();
    }
}
