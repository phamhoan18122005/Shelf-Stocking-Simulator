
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

    [Header("Kien nhan khi xep hang (GDD muc 5)")]
    [Min(1f)] public float kienNhanToiDa = 45f;
    [Min(3f)] public float thoiGianKetToiDa = 15f; // đứng yên quá lâu khi đang đi: coi là kẹt NavMesh
    private Vector3 viTriKiemTraKet;
    private float thoiGianKet;
    private string bieuCam;
    private Color mauBieuCam;
    private float hetBieuCam;
    private float kienNhanConLai = -1f; // < 0: chua vao hang doi
    private bool dangDuocQuet;
    private bool daBoVe;
    private bool daTruDiemBanDat; // điểm hành vi: chê đắt mà vẫn mua chỉ trừ một lần mỗi khách
    private bool gapKeThieuHang;   // có món không lấy được vì kệ hết hàng
    private readonly List<HangTrongGio> hangDaLay = new();

    private struct HangTrongGio
    {
        public string ma, ten;
        public int giaVon, giaBan, soLuong;
    }

    /// <summary>Khách bỏ về vì giá quá cao, chờ quá lâu hoặc hàng đợi đã đủ.</summary>
    public static event System.Action OnKhachBoVe;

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

    /// <summary>Người chơi bắt đầu quét: dừng đếm kiên nhẫn.</summary>
    public void BatDauQuet() => dangDuocQuet = true;

    private bool DangChoTrongHang =>
        kienNhanConLai >= 0f && !dangDuocQuet && !checkoutCompleted &&
        (currentState == CustomerState.WaitingForQueue ||
         currentState == CustomerState.MovingToWaitingPoint ||
         currentState == CustomerState.WaitingForQueueSpace ||
         currentState == CustomerState.MovingToQueue ||
         currentState == CustomerState.WaitingInQueue ||
         currentState == CustomerState.CheckingOut);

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
        KiemTraKet();
        if (DangChoTrongHang)
        {
            kienNhanConLai -= Time.deltaTime;
            if (kienNhanConLai <= 0f)
            {
                BoVe("cho qua " + kienNhanToiDa + " giay");
                EconomyManager.Instance?.TruDiemHanhVi(EconomyManager.TruChoQuaLau, "khách chờ thanh toán quá lâu và bỏ về");
                return;
            }
        }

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
            gapKeThieuHang = true;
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
        if (gia > giaTuChoi)
        {
            HienBieuCam(">:( Đắt quá!", Color.red);
            BoVe("gia " + product.TenSanPham + " qua cao (" + gia + ")"); // GDD: tuc gian, bo di ngay
            return;
        }
        bool doDu = gia > giaMuaNgay;
        HienBieuCam(doDu ? ":/ Hơi đắt..." : ":) Giá tốt", doDu ? Color.yellow : Color.green);
        if (doDu && Random.value >= 0.5f)
        {
            Debug.Log(name + " do du, bo lai " + product.TenSanPham + " (gia " + gia + ").", this);
            return;
        }

        if (!shelf.TakeProduct(product, quantity))
        {
            gapKeThieuHang = true;
            Debug.LogWarning("Bo qua do khong du hang: " + product.TenSanPham, this);
            return;
        }
        if (doDu && !daTruDiemBanDat)
        {
            daTruDiemBanDat = true;
            EconomyManager.Instance?.TruDiemHanhVi(EconomyManager.TruBanDat, "khách chê " + product.TenSanPham + " đắt nhưng vẫn phải mua");
        }

        hangDaLay.Add(new HangTrongGio
        {
            ma = product.MaSanPham, ten = product.TenSanPham,
            giaVon = product.GiaVon, giaBan = gia, soLuong = quantity
        });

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
                if (gapKeThieuHang)
                    EconomyManager.Instance?.TruDiemHanhVi(EconomyManager.TruKeTrong, "khách vào nhưng kệ hết hàng, không mua được gì");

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
        if (uuTienGoc >= 0) agent.avoidancePriority = uuTienGoc;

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

    // khách đứng yên được ưu tiên cao nhất: khách đang đi phải tránh, không đẩy khách đứng lệch chỗ
    private int uuTienGoc = -1;

    private void StopAgent()
    {
        if (agent != null &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
            if (uuTienGoc < 0) uuTienGoc = agent.avoidancePriority;
            agent.avoidancePriority = 0;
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

        if (kienNhanConLai < 0f)
        {
            // GDD: hàng đợi đã đủ 4 người thì khách mới bỏ đi ngay
            if (queueManager.IsQueueFull())
            {
                BoVe("hang doi da du nguoi");
                return;
            }
            kienNhanConLai = kienNhanToiDa;
        }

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
            if (daBoVe) return;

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

    // GDD: khách bỏ đi, để giỏ lại trên bàn; hàng vẫn là tồn kho để người chơi mang lên kệ lại
    private void BoVe(string lyDo)
    {
        if (daBoVe) return;
        daBoVe = true;
        kienNhanConLai = -1f;
        if (Time.time >= hetBieuCam) HienBieuCam(">:( Bỏ về!", Color.red);
        Debug.Log(name + " bo ve: " + lyDo, this);

        DeLaiGioHang();
        npcCart.ClearCart();
        LeaveQueueIfNeeded();
        OnKhachBoVe?.Invoke();

        currentIndex = shoppingRoute.IndexOf(exitPoint);
        if (currentIndex < 0)
        {
            FinishShopping();
            return;
        }
        MoveToPosition(exitPoint.transform.position, exitPoint.name, CustomerState.Moving);
    }

    // Hàng khách bỏ lại được trả thẳng về kệ (ô cùng loại trước, rồi ô trống hợp loại);
    // chỉ phần kệ không còn chỗ mới để thành thùng ở quầy cho người chơi mang đi xếp.
    private void DeLaiGioHang()
    {
        Transform ban = checkoutPoint.lookPoint != null ? checkoutPoint.lookPoint : checkoutPoint.transform;
        int soThung = 0;
        for (int i = 0; i < hangDaLay.Count; i++)
        {
            HangTrongGio h = hangDaLay[i];
            h.soLuong = TraVeKe(h);
            if (h.soLuong <= 0) continue;
            int thuTu = soThung++;
            GameObject thung = ThungHang.TaoKhoi(PrimitiveType.Cube);
            thung.transform.position = ban.position + Vector3.up * (0.5f + thuTu * 0.35f);
            thung.transform.localScale = new Vector3(.4f, .32f, .32f);
            thung.layer = Mathf.Max(0, LayerMask.NameToLayer("TuongTac"));
            thung.AddComponent<Rigidbody>();
            thung.AddComponent<ThungHang>().CaiDat(h.ma, h.ten, h.giaVon, h.giaBan, h.soLuong);
        }
        hangDaLay.Clear();
    }

    private static int TraVeKe(HangTrongGio h)
    {
        int con = h.soLuong;
        ODatHang[] cacO = FindObjectsByType<ODatHang>(); // chỉ chạy lúc khách bỏ về
        for (int luot = 0; luot < 2 && con > 0; luot++)
            foreach (ODatHang o in cacO)
            {
                if (con <= 0) break;
                if (o.DaDay || !ODatHang.HopLoai(h.ma, o.TuLanh)) continue;
                bool cungLoai = o.MaSanPham == h.ma;
                if (luot == 0 ? !cungLoai : !string.IsNullOrEmpty(o.MaSanPham)) continue;

                GameObject goTam = new GameObject("TraHang");
                goTam.transform.position = Vector3.down * 50f; // thùng tạm dưới sàn, không va chạm vật trong tiệm
                ThungHang tam = goTam.AddComponent<ThungHang>();
                tam.CaiDat(h.ma, h.ten, h.giaVon, h.giaBan, con);
                tam.MoNap();
                GameObject mon;
                while (con > 0 && !o.DaDay && (mon = tam.LayMotMon()) != null)
                {
                    if (!o.DatVat(mon)) { Destroy(mon); break; }
                    con--;
                }
                Destroy(tam.gameObject);
            }
        return con;
    }

    private void HienBieuCam(string chu, Color mau)
    {
        bieuCam = chu;
        mauBieuCam = mau;
        hetBieuCam = Time.time + 2.5f;
    }

    // T40: khách kẹt khi đang đi thì cho ra về để ngày còn kết thúc được
    private void KiemTraKet()
    {
        bool dangDi = currentState == CustomerState.Moving || currentState == CustomerState.Rotating ||
                      currentState == CustomerState.LeavingCheckout;
        if (!dangDi || (transform.position - viTriKiemTraKet).sqrMagnitude > 0.25f)
        {
            viTriKiemTraKet = transform.position;
            thoiGianKet = 0f;
            return;
        }
        thoiGianKet += Time.deltaTime;
        if (thoiGianKet < thoiGianKetToiDa) return;
        thoiGianKet = 0f;
        if (daBoVe || checkoutCompleted || currentState == CustomerState.LeavingCheckout)
        {
            Debug.LogWarning(name + " ket tren duong ra, cho roi cua hang.", this);
            FinishShopping(); // đã trả tiền hoặc đã để giỏ lại: chỉ cần biến mất
            return;
        }
        BoVe("bi ket " + thoiGianKetToiDa + " giay");
    }

    private SkinnedMeshRenderer[] hinhNpc;

    // Đỉnh đầu theo mô hình đang hiện (mỗi mẫu NPC cao khác nhau); không tìm được thì coi như cao 1,8 m
    private float DinhDau()
    {
        if (hinhNpc == null || hinhNpc.Length == 0) hinhNpc = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        float dinh = float.MinValue;
        foreach (SkinnedMeshRenderer h in hinhNpc)
            if (h != null && h.enabled && h.gameObject.activeInHierarchy) dinh = Mathf.Max(dinh, h.bounds.max.y);
        return dinh > transform.position.y + .5f ? dinh : transform.position.y + 1.8f;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || MenuGame.DangMo || MayTinhTuongTac.NguoiChoiDangMoMayTinh) return;
        bool coBieuCam = Time.time < hetBieuCam;
        if (!DangChoTrongHang && !coBieuCam) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 viTriDau = transform.position;
        viTriDau.y = DinhDau() + .12f;
        Vector3 p = cam.WorldToScreenPoint(viTriDau);
        if (p.z <= 0f) return;
        if (coBieuCam)
        {
            GUI.color = new Color(0f, 0f, 0f, .7f);
            GUI.DrawTexture(new Rect(p.x - 60f, Screen.height - p.y - 30f, 120f, 22f), Texture2D.whiteTexture);
            GUI.color = mauBieuCam;
            GUI.Label(new Rect(p.x - 60f, Screen.height - p.y - 30f, 120f, 22f), bieuCam, KieuBieuCam);
            GUI.color = Color.white;
        }
        if (!DangChoTrongHang) return;

        float daCho = kienNhanToiDa - kienNhanConLai;
        Rect khung = new Rect(p.x - 40f, Screen.height - p.y, 80f, 9f);
        GUI.color = Color.black;
        GUI.DrawTexture(khung, Texture2D.whiteTexture);
        // GDD: vàng từ giây 23, đỏ từ giây 36 của mốc 45 giây
        GUI.color = daCho >= kienNhanToiDa * 0.8f ? Color.red : daCho >= kienNhanToiDa * 0.51f ? Color.yellow : Color.green;
        GUI.DrawTexture(new Rect(khung.x + 1f, khung.y + 1f, (khung.width - 2f) * Mathf.Clamp01(kienNhanConLai / kienNhanToiDa), khung.height - 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private static GUIStyle kieuBieuCam;
    private static GUIStyle KieuBieuCam => kieuBieuCam ??= new GUIStyle(GUI.skin.label)
    {
        font = KieuGiaoDien.Font,
        fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
        normal = { textColor = Color.white }
    };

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
