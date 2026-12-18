using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Connects the existing Day 1 shelf/order loop to the reusable NPC shopping systems.</summary>
public class DayOneNpcBootstrap : MonoBehaviour
{
    public static DayOneNpcBootstrap Instance { get; private set; }

    private ProductDatabase database;
    private CustomerSpawner spawner;
    private ShelfInventoryManager inventoryManager;
    private readonly Dictionary<ProductData, ShelfInventory> productShelves = new();
    private bool ready;
    private ODatHang[] cacOKe; // T49: chỉ tìm lại ô khi người chơi thêm/bớt kệ, không tìm mỗi frame
    private int phienBanKe = -1;
    private ODatHang[] CacOKe
    {
        get
        {
            if (cacOKe == null || phienBanKe != QuanLyKe.PhienBan)
            {
                cacOKe = FindObjectsByType<ODatHang>();
                phienBanKe = QuanLyKe.PhienBan;
            }
            return cacOKe;
        }
    }
    private string setupStatus = "Dang khoi tao NPC va du lieu cua hang.";
    public int SoKhachMucTieu { get; private set; } = 7;
    private int daVaoTruocKhiTai; // khách đã vào trước lúc lưu giữa ngày (spawner đếm lại từ 0 sau khi tải)
    /// <summary>Số khách đã vào tiệm hôm nay.</summary>
    public int SoKhachDaVao => (spawner != null ? spawner.TotalSpawnedCustomers : 0) + daVaoTruocKhiTai;
    // Khách đến rải trong 80% đầu giờ mở cửa; phần còn lại để khách cuối kịp mua và thanh toán trước 20:00
    private const float TiLeGioDonKhach = 0.8f;
    private int gioToiThieu, gioToiDa;
    private float lanKiemTraBoSung;

    private void Awake() { Instance = this; }

    private void Start()
    {
        database = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
        GameObject customerPrefab = Resources.Load<GameObject>("ShelfStocking/CustomerNPC");
        if (database == null || customerPrefab == null)
        {
            setupStatus = "Thieu prefab NPC hoac ProductDatabase trong Resources/ShelfStocking.";
            Debug.LogError("Day 1 NPC setup: missing Resources/ShelfStocking/ProductDatabase or CustomerNPC.", this);
            return;
        }

        List<ProductData> products = GetSupportedProducts();
        if (products.Count == 0)
        {
            setupStatus = "Khong tim thay san pham trong danh muc dat hang Ngay 1.";
            Debug.LogError("Day 1 NPC setup: no products from the active order catalog were found.", this);
            return;
        }

        EnsureNavMesh();
        CreateSceneSystems(customerPrefab, products);
        ready = true;
        setupStatus = "NPC da san sang.";
    }

    private void Update()
    {
        if (!ready || inventoryManager == null) return;
        BoSungKhachKhiCoHang();
        inventoryManager.shelves.Clear();
        foreach (ShelfInventory shelf in productShelves.Values) shelf.BeginPhysicalSync();
        var shelfCenters = new Dictionary<ProductData, Vector3>();
        var shelfFronts = new Dictionary<ProductData, Vector3>();
        var shelfCounts = new Dictionary<ProductData, int>();
        foreach (ODatHang slot in CacOKe)
        {
            ProductData product = ProductFor(slot.MaSanPham);
            if (product != null && productShelves.TryGetValue(product, out ShelfInventory shelf))
            {
                shelf.AddPhysicalSlot(slot, product);
                if (slot.SoLuongHienTai > 0)
                {
                    shelfCenters[product] = shelfCenters.TryGetValue(product, out Vector3 center)
                        ? center + slot.transform.position
                        : slot.transform.position;
                    Vector3 front = slot.transform.position + Vector3.ProjectOnPlane(slot.transform.forward, Vector3.up).normalized * .75f;
                    shelfFronts[product] = shelfFronts.TryGetValue(product, out Vector3 f) ? f + front : front;
                    shelfCounts[product] = shelfCounts.TryGetValue(product, out int count) ? count + 1 : 1;
                }
            }
        }
        foreach (var entry in productShelves)
        {
            if (entry.Value.GetStock(entry.Key) <= 0) continue;
            inventoryManager.shelves.Add(entry.Value);
            if (shelfCenters.TryGetValue(entry.Key, out Vector3 center) && shelfCounts.TryGetValue(entry.Key, out int count))
            {
                center /= count;
                center.y = 0f;
                Vector3 standPoint = shelfFronts[entry.Key] / count;
                standPoint.y = 0f;
                if (NavMesh.SamplePosition(standPoint, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    entry.Value.destinationPoint.transform.position = hit.position;
                if (entry.Value.destinationPoint.lookPoint != null)
                    entry.Value.destinationPoint.lookPoint.position = center + Vector3.up * 0.6f;
            }
        }
    }

    public void StartDayOneCustomers() => BatDauKhachTrongNgay(0, 0, 0f);

    /// <summary>Tải bản lưu giữa ngày: giữ số khách của ngày, chỉ cho phần khách còn lại vào trong thời gian còn lại.</summary>
    public void TiepTucNgayDaLuu(int soKhachMucTieu, int daVao, float thoiGianDaQua) =>
        BatDauKhachTrongNgay(Mathf.Max(1, soKhachMucTieu), daVao, thoiGianDaQua);

    private void BatDauKhachTrongNgay(int soKhachCoDinh, int daVao, float thoiGianDaQua)
    {
        if (!ready || spawner == null) return;
        if (!spawner.ResetDailyRun())
        {
            spawner.ReportStatus("Khach cua ngay truoc van chua roi het cua hang.");
            return;
        }
        int level = Mathf.Clamp(EconomyManager.Instance != null ? EconomyManager.Instance.StoreLevel : 1, 1, 3);
        // Nhiều khách hơn nhưng giỏ nhỏ hơn: tổng hàng bán/ngày gần như cũ (giữ cân bằng theo mô phỏng), người chơi bận tay hơn
        int minCustomers = level == 1 ? 12 : level == 2 ? 14 : 13;
        int maxCustomers = level == 1 ? 14 : level == 2 ? 17 : 16;
        int minBasket = level == 1 ? 2 : level == 2 ? 3 : 4;
        int maxBasket = level == 1 ? 4 : level == 2 ? 5 : 7;
        int requestedCustomers = soKhachCoDinh > 0 ? soKhachCoDinh : Random.Range(minCustomers, maxCustomers + 1);
        gioToiThieu = minBasket;
        gioToiDa = maxBasket;
        SoKhachMucTieu = requestedCustomers; // cố định theo cấp; kệ thiếu hàng thì khách còn lại vào khi được bổ sung
        daVaoTruocKhiTai = Mathf.Clamp(daVao, 0, requestedCustomers);
        int conLai = requestedCustomers - daVaoTruocKhiTai;
        float thoiGianDonKhach = 480f * TiLeGioDonKhach - thoiGianDaQua;
        if (conLai <= 0 || thoiGianDonKhach <= 0f)
        {
            spawner.ReportStatus("Da du khach hom nay.");
            return;
        }
        // Nhịp đến tính theo số khách của ngày (không theo số đơn tạo được) để không có khoảng chờ dài
        float averageSpawnGap = thoiGianDonKhach / EconomyManager.TocDoNgay / conLai;
        spawner.minSpawnInterval = Mathf.Max(2f, averageSpawnGap * 0.75f);
        spawner.maxSpawnInterval = averageSpawnGap * 1.25f;
        List<CustomerSpawner.DayOneCustomerOrder> orders = BuildDayOneOrders(conLai, minBasket, maxBasket);
        spawner.dayOneOrders = orders;
        spawner.maxTotalCustomers = orders.Count;
        if (orders.Count == 0)
        {
            spawner.ReportStatus("Chua co mat hang nao tren ke; khach se vao khi ke co hang.");
            return;
        }
        spawner.ReportStatus($"Da tao {orders.Count} don hang tu cac mat hang dang co tren ke.");
        spawner.StartSpawning();
    }

    // Hết đơn mà chưa đủ khách của ngày (do kệ thiếu hàng lúc mở cửa): kệ có hàng lại thì tạo thêm đơn và cho khách vào tiếp
    private void BoSungKhachKhiCoHang()
    {
        if (spawner == null || spawner.IsSpawning || Time.unscaledTime < lanKiemTraBoSung) return;
        lanKiemTraBoSung = Time.unscaledTime + 3f;
        QuanLyNgayMot ql = QuanLyNgayMot.Instance;
        if (ql == null || ql.TrangThaiHienTai != QuanLyNgayMot.TrangThaiNgay.DangMoCua) return;
        if (ql.ThoiGianTrongNgay >= 480f * TiLeGioDonKhach) return;
        int conLai = SoKhachMucTieu - SoKhachDaVao;
        if (conLai <= 0 || spawner.dayOneOrders.Count != spawner.TotalSpawnedCustomers) return;
        List<CustomerSpawner.DayOneCustomerOrder> them = BuildDayOneOrders(conLai, gioToiThieu, gioToiDa, true);
        if (them.Count == 0) return;
        spawner.dayOneOrders.AddRange(them);
        spawner.maxTotalCustomers = spawner.dayOneOrders.Count;
        spawner.ReportStatus($"Ke co hang tro lai: them {them.Count} khach.");
        spawner.StartSpawning();
    }

    public int ActiveCustomerCount => spawner != null ? spawner.ActiveCustomerCount : 0;
    public IReadOnlyList<CustomerAI> ActiveCustomers => spawner != null ? spawner.ActiveCustomers : null;
    public void StopDayCustomers() => spawner?.StopSpawning();
    public bool ResetDailyRun() => spawner == null || spawner.ResetDailyRun();

    public void SyncProductPrice(string code, int price)
    {
        ProductData product = ProductFor(code);
        if (product != null) product.SetRuntimeRetailPrice(price);
    }

    private ProductData ProductFor(string code)
    {
        if (string.IsNullOrEmpty(code)) return null;
        ProductData directMatch = database != null ? database.Lay(code) : null;
        if (directMatch != null) return directMatch;

        string productId = code switch
        {
            "SUA" => "PRD_MILK",
            "NUOC_CAM" => "PRD_ORANGE",
            "SNACK" => "PRD_SNACK_POTATO",
            "THIT_BO" => "PRD_BEEF",
            "THIT_LON" => "PRD_PORK",
            "SUSHI" => "PRD_SUSHI",
            "KIMBAP" => "PRD_KIMBAP",
            "RAU" => "PRD_VEGETABLE",
            "XOAI" => "PRD_MANGO",
            "DAU_TAY" => "PRD_STRAWBERRY",
            "BOT_GIAT" => "PRD_DETERGENT_POWDER",
            "NUOC_GIAT" => "PRD_DETERGENT_LIQUID",
            "NUOC_SUC_MIENG" => "PRD_MOUTHWASH",
            "MY_CAY" => "PRD_NOODLE_SPICY",
            "MY_TUONG_DEN" => "PRD_NOODLE_BLACK",
            "SNACK_TOM" => "PRD_SNACK_SHRIMP",
            _ => null
        };
        return productId != null ? database.Lay(productId) : null;
    }

    private List<ProductData> GetSupportedProducts()
    {
        var result = new List<ProductData>();
        if (database == null) return result;
        foreach (ProductData product in database.TatCa)
        {
            if (product != null && !result.Contains(product)) result.Add(product);
        }
        return result;
    }

    private List<CustomerSpawner.DayOneCustomerOrder> BuildDayOneOrders(int customerTarget, int minBasket, int maxBasket, bool truHangKhachDangMua = false)
    {
        var stock = new Dictionary<ProductData, int>();
        foreach (ODatHang slot in CacOKe)
        {
            ProductData product = ProductFor(slot.MaSanPham);
            if (product == null || slot.SoLuongHienTai <= 0) continue;
            stock[product] = stock.TryGetValue(product, out int count)
                ? count + slot.SoLuongHienTai
                : slot.SoLuongHienTai;
        }
        // Món khách trong tiệm còn định lấy đã được giữ chỗ: không chia lại cho khách mới
        if (truHangKhachDangMua && ActiveCustomers != null)
            foreach (CustomerAI khach in ActiveCustomers)
            {
                NPCShoppingList ds = khach != null ? khach.GetComponent<NPCShoppingList>() : null;
                if (ds == null) continue;
                foreach (ShoppingListItem mon in ds.ShoppingList)
                    if (mon.product != null && stock.TryGetValue(mon.product, out int co))
                        stock[mon.product] = co - mon.RemainingQuantity;
            }

        List<ProductData> available = GetSupportedProducts();
        var remaining = new Dictionary<ProductData, int>(stock);
        var stockedProducts = new List<ProductData>();
        int totalUnits = 0;
        foreach (ProductData product in available)
        {
            if (!remaining.TryGetValue(product, out int quantity) || quantity <= 0) continue;
            stockedProducts.Add(product);
            totalUnits += quantity;
        }

        int orderCount = Mathf.Min(customerTarget, totalUnits);
        var orders = new List<CustomerSpawner.DayOneCustomerOrder>(orderCount);
        for (int customer = 0; customer < orderCount; customer++)
        {
            var order = new CustomerSpawner.DayOneCustomerOrder();
            int desiredUnits = Random.Range(minBasket, maxBasket + 1);
            var choices = new List<ProductData>(stockedProducts);
            int unitsAdded = 0;
            while (unitsAdded < desiredUnits && choices.Count > 0)
            {
                int choiceIndex = Random.Range(0, choices.Count);
                ProductData selected = choices[choiceIndex];
                choices.RemoveAt(choiceIndex);
                int availableQuantity = remaining[selected];
                int quantityToBuy = Mathf.Min(Mathf.Min(Random.Range(1, 3), availableQuantity), desiredUnits - unitsAdded);
                if (quantityToBuy <= 0) continue;
                remaining[selected] = availableQuantity - quantityToBuy;
                order.products.Add(selected);
                order.quantities.Add(quantityToBuy);
                unitsAdded += quantityToBuy;
            }
            if (unitsAdded == 0) break;
            orders.Add(order);
        }
        return orders;
    }

    private void EnsureNavMesh()
    {
        if (NavMesh.CalculateTriangulation().vertices.Length > 0) return;
        NavMeshData bakedData = Resources.Load<NavMeshData>("ShelfStocking/NavMesh-Navigation");
        if (bakedData != null)
        {
            NavMesh.AddNavMeshData(bakedData);
            if (NavMesh.CalculateTriangulation().vertices.Length > 0) return;
        }
        NavMeshAgent agent = Resources.Load<GameObject>("ShelfStocking/CustomerNPC")?.GetComponent<NavMeshAgent>();
        if (agent == null) return;

        var sources = new List<NavMeshBuildSource>();
        var markups = new List<NavMeshBuildMarkup>();
        foreach (KeHang ke in FindObjectsByType<KeHang>()) // kệ di chuyển được dùng NavMeshObstacle, không nướng vào NavMesh
            markups.Add(new NavMeshBuildMarkup { root = ke.transform, ignoreFromBuild = true });
        NavMeshBuilder.CollectSources(null, ~0, NavMeshCollectGeometry.PhysicsColliders,
            0, markups, sources);
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(agent.agentTypeID);
        Transform shelfParent = GameObject.Find("CacSlot")?.transform;
        Vector3 center = shelfParent != null ? shelfParent.position + Vector3.forward * 8f : Vector3.zero;
        center.y = 0f;
        var bounds = new Bounds(center, new Vector3(40f, 8f, 40f));
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null)
            Debug.LogError("Day 1 NPC setup: could not build a runtime NavMesh for the customer model.", this);
        else
            NavMesh.AddNavMeshData(data);
    }

    private void CreateSceneSystems(GameObject customerPrefab, List<ProductData> products)
    {
        GameObject systems = new GameObject("Day 1 NPC Systems");
        systems.SetActive(false);
        inventoryManager = systems.AddComponent<ShelfInventoryManager>();
        systems.AddComponent<CheckoutSystem>();
        systems.AddComponent<StoreFinance>();

        Transform shelfParent = GameObject.Find("CacSlot")?.transform;
        Vector3 shelfCenter = Vector3.zero;
        if (shelfParent != null && shelfParent.childCount > 0)
        {
            // mốc cố định của kệ tường gốc (đã ẩn), kệ người chơi đặt có thể nằm bất kỳ đâu
            foreach (Transform slot in shelfParent) shelfCenter += slot.position;
            shelfCenter /= shelfParent.childCount;
            shelfCenter.y = 0f;
        }
        else if (shelfParent != null)
        {
            shelfCenter = shelfParent.position + Vector3.back * -8f;
            shelfCenter.y = 0f;
        }
        for (int i = 0; i < products.Count; i++)
        {
            float lane = (i - 1) * 1.5f;
            GameObject pointObject = new GameObject("NPC Shelf - " + products[i].TenSanPham);
            pointObject.transform.SetParent(systems.transform);
            pointObject.transform.position = shelfCenter + new Vector3(lane, 0f, -1.05f);
            NPCDestinationPoint destination = pointObject.AddComponent<NPCDestinationPoint>();
            destination.destinationType = NPCDestinationPoint.DestinationType.Shelf;
            destination.waitTime = 0.35f;
            GameObject look = new GameObject("Look At Shelf");
            look.transform.position = shelfCenter + new Vector3(lane, 0.6f, 0f);
            look.transform.SetParent(pointObject.transform, true);
            destination.lookPoint = look.transform;
            ShelfInventory shelf = pointObject.AddComponent<ShelfInventory>();
            shelf.shelfName = products[i].TenSanPham;
            shelf.destinationPoint = destination;
            productShelves.Add(products[i], shelf);
        }
        CuaTuDong door = FindFirstObjectByType<CuaTuDong>();
        Vector3 doorPosition = door != null
            ? door.ViTriCua
            : shelfCenter + new Vector3(0f, 0f, -3.7f);
        doorPosition.y = 0f;
        // Ra ngoài = vuông góc mặt tường chứa cửa, quay về phía xa kệ hàng
        Vector3 outsideDirection = door != null
            ? Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(door.TrucTruot, Vector3.up)).normalized
            : Vector3.back;
        if (outsideDirection.sqrMagnitude < 0.001f) outsideDirection = Vector3.back;
        if (Vector3.Dot(outsideDirection, doorPosition - new Vector3(shelfCenter.x, 0f, shelfCenter.z)) < 0f)
            outsideDirection = -outsideDirection;
        Vector3 alongSidewalk = Vector3.Cross(Vector3.up, outsideDirection);
        Vector3 sidewalk = doorPosition + outsideDirection * 2.5f; // giữa vỉa hè trước cửa
        if (door != null) ChanMatTienNgoaiCua(systems.transform, doorPosition, outsideDirection, door.NuaKheCua);
        NPCDestinationPoint entrance = MakeDestination(systems.transform, "NPC Entrance", doorPosition - outsideDirection * 1.2f, NPCDestinationPoint.DestinationType.Entrance, null);
        Transform counter = GameObject.Find("quay")?.transform;
        Vector3 towardStore = Vector3.ProjectOnPlane(shelfCenter - (counter != null ? counter.position : shelfCenter), Vector3.up).normalized;
        if (towardStore.sqrMagnitude < 0.001f) towardStore = Vector3.forward;
        Vector3 checkoutPosition = shelfCenter + new Vector3(2.2f, 0f, -3.2f);
        Transform checkoutLookPoint = null;
        if (counter != null && TryGetWorldBounds(counter, out Bounds counterBounds))
        {
            towardStore = Vector3.ProjectOnPlane(shelfCenter - counterBounds.center, Vector3.up).normalized;
            if (towardStore.sqrMagnitude < 0.001f) towardStore = Vector3.forward;
            float distanceToCounterEdge = Mathf.Abs(towardStore.x) * counterBounds.extents.x +
                                          Mathf.Abs(towardStore.z) * counterBounds.extents.z;
            checkoutPosition = counterBounds.center + towardStore * (distanceToCounterEdge + 0.8f);
            checkoutPosition.y = 0f;

            GameObject lookObject = new GameObject("NPC Checkout Look Point");
            lookObject.transform.SetParent(systems.transform);
            lookObject.transform.position = counterBounds.center + Vector3.up * 0.9f;
            checkoutLookPoint = lookObject.transform;
        }
        NPCDestinationPoint checkout = MakeDestination(systems.transform, "NPC Checkout", checkoutPosition, NPCDestinationPoint.DestinationType.Checkout, checkoutLookPoint);
        // Mua xong đi bộ dọc vỉa hè rồi mới biến mất, không biến mất ngay trước cửa
        NPCDestinationPoint exit = MakeDestination(systems.transform, "NPC Exit", NavMeshGan(sidewalk + alongSidewalk * 6f), NPCDestinationPoint.DestinationType.Exit, null);

        GameObject queueObject = new GameObject("NPC Checkout Queue");
        queueObject.transform.SetParent(systems.transform);
        CheckoutQueueManager queue = queueObject.AddComponent<CheckoutQueueManager>();
        queue.checkoutPoint = checkout;
        queue.queuePoints = new List<CheckoutQueuePoint>();
        queue.waitingPoints = new List<CheckoutWaitingPoint>();
        for (int i = 0; i < 3; i++)
        {
            GameObject point = new GameObject("Queue " + (i + 1));
            point.transform.SetParent(systems.transform);
            point.transform.position = checkout.transform.position + towardStore * (1.2f * (i + 1));
            point.transform.rotation = Quaternion.LookRotation(-towardStore);
            CheckoutQueuePoint queuePoint = point.AddComponent<CheckoutQueuePoint>();
            queuePoint.queueIndex = i + 1;
            queue.queuePoints.Add(queuePoint);

            GameObject waiting = new GameObject("Waiting " + (i + 1));
            waiting.transform.SetParent(systems.transform);
            Vector3 queueSide = Vector3.Cross(Vector3.up, towardStore).normalized;
            waiting.transform.position = checkout.transform.position + towardStore * (1.2f * (i + 1)) + queueSide * 1.5f;
            waiting.transform.rotation = Quaternion.LookRotation(-towardStore);
            CheckoutWaitingPoint waitingPoint = waiting.AddComponent<CheckoutWaitingPoint>();
            waitingPoint.waitingIndex = i + 1;
            queue.waitingPoints.Add(waitingPoint);
        }

        // Khách xuất hiện ở hai đầu vỉa hè rồi đi bộ tới cửa
        CustomerSpawnPoint spawnTrai = MakeSpawn(systems.transform, "NPC Spawn A", NavMeshGan(sidewalk - alongSidewalk * 6f));
        CustomerSpawnPoint spawnPhai = MakeSpawn(systems.transform, "NPC Spawn B", NavMeshGan(sidewalk + alongSidewalk * 6f));
        spawner = systems.AddComponent<CustomerSpawner>();
        spawner.customerPrefab = customerPrefab;
        spawner.spawnPoints = new List<CustomerSpawnPoint> { spawnTrai, spawnPhai };
        spawner.entrancePoint = entrance;
        spawner.checkoutPoint = checkout;
        spawner.exitPoint = exit;
        spawner.customerContainer = systems.transform;
        spawner.spawnOnStart = false;
        spawner.initialDelay = 2f;
        spawner.minSpawnInterval = 7f;
        spawner.maxSpawnInterval = 9f;
        spawner.maxActiveCustomers = 8;
        spawner.maxTotalCustomers = 7;

        systems.SetActive(true);
    }

    private static NPCDestinationPoint MakeDestination(Transform parent, string name, Vector3 position, NPCDestinationPoint.DestinationType type, Transform look)
    {
        GameObject point = new GameObject(name);
        point.transform.SetParent(parent);
        point.transform.position = position;
        NPCDestinationPoint destination = point.AddComponent<NPCDestinationPoint>();
        destination.destinationType = type;
        destination.lookPoint = look;
        return destination;
    }

    // NavMesh nướng sẵn không coi mặt tiền là vật cản nên khách đi xuyên tường.
    // Khoét NavMesh dọc mặt tường hai bên cửa để đường đi trong/ngoài chỉ còn qua khe cửa.
    private static void ChanMatTienNgoaiCua(Transform parent, Vector3 cua, Vector3 raNgoai, float nuaKhe)
    {
        const float dai = 40f; // phủ hết bề ngang NavMesh của cửa hàng
        Vector3 doc = Vector3.Cross(Vector3.up, raNgoai);
        for (int ben = -1; ben <= 1; ben += 2)
        {
            var chan = new GameObject("NavMesh Chan Mat Tien");
            chan.transform.SetParent(parent);
            // đặt lệch ra ngoài 0,35 m và mỏng: phần khoét nở thêm bán kính agent, đặt sát tường sẽ cắt mất lối đi ngay sau cửa
            chan.transform.SetPositionAndRotation(cua + doc * ben * (nuaKhe + dai * .5f) + raNgoai * .35f + Vector3.up, Quaternion.LookRotation(raNgoai));
            var vatCan = chan.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            vatCan.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            vatCan.size = new Vector3(dai, 2f, .1f);
            vatCan.carving = true;
        }
    }

    private static Vector3 NavMeshGan(Vector3 p) =>
        UnityEngine.AI.NavMesh.SamplePosition(p, out UnityEngine.AI.NavMeshHit hit, 2f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;

    private static CustomerSpawnPoint MakeSpawn(Transform parent, string name, Vector3 position)
    {
        GameObject point = new GameObject(name);
        point.transform.SetParent(parent);
        point.transform.position = position;
        return point.AddComponent<CustomerSpawnPoint>();
    }

    private static bool TryGetWorldBounds(Transform root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        bounds = new Bounds(root.position, Vector3.zero);
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled) continue;
            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        if (found) return true;
        Collider collider = root.GetComponentInChildren<Collider>(true);
        if (collider == null) return false;
        bounds = collider.bounds;
        return true;
    }

    private void OnGUI()
    {
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh) return; // không đè lên màn hình máy tính đặt hàng
        if (MenuGame.DangMo || QuanLyNgayMot.DangDinhChi ||
            QuanLyNgayMot.Instance != null && QuanLyNgayMot.Instance.TrangThaiHienTai == QuanLyNgayMot.TrangThaiNgay.TongKet) return;
        KieuGiaoDien.BatDauVe();
        float width = 400f; // ngay dưới bảng tiền/giờ ở góc trên phải
        Rect panel = new Rect(KieuGiaoDien.Rong - width - 20f, 202f, width, 112f); // dưới ô điểm hành vi
        GUI.Box(panel, GUIContent.none, KieuGiaoDien.Panel);
        GUIStyle heading = new GUIStyle(KieuGiaoDien.TieuDe) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
        GUIStyle line = new GUIStyle(KieuGiaoDien.ChuNho) { fontSize = 15 };
        GUIStyle so = new GUIStyle(KieuGiaoDien.ChuPhai) { fontSize = 18 };

        float x = panel.x + 16f, y = panel.y + 8f, w = panel.width - 32f;

        QuanLyNgayMot manager = QuanLyNgayMot.Instance;
        bool isOpen = manager != null && manager.TrangThaiHienTai == QuanLyNgayMot.TrangThaiNgay.DangMoCua;
        int served = manager != null ? manager.SoKhachDaThanhToan : 0;
        int target = Mathf.Max(SoKhachMucTieu, 0);
        int spawned = SoKhachDaVao;
        int active = spawner != null ? spawner.ActiveCustomerCount : 0;

        GUI.Label(new Rect(x, y, w, 28f), "KHÁCH HÔM NAY", heading);
        GUI.Label(new Rect(x, y, w, 28f), "Đã thanh toán " + served + "/" + target, so);
        y += 30f;
        GUI.Label(new Rect(x, y, w, 22f), "Đã vào " + spawned + "/" + target + "   •   Đang trong tiệm " + active, line);
        y += 26f;
        KieuGiaoDien.VeThanhTienDo(new Rect(x, y, w, 8f), target > 0 ? (float)served / target : 0f, KieuGiaoDien.MauXanh);
        y += 12f;

        string next = !ready ? setupStatus
            : !isOpen ? "Cửa hàng chưa mở."
            : spawner != null && spawner.IsSpawning ? $"Khách tiếp theo sau khoảng {spawner.SecondsUntilNextSpawn:0} giây."
            : spawned >= target ? "Đã đủ khách hôm nay; chờ họ mua xong."
            : manager.ThoiGianTrongNgay >= 480f * TiLeGioDonKhach ? "Hết giờ đón khách mới; chờ khách cuối mua xong."
            : "Kệ hết hàng: bổ sung hàng để khách vào tiếp.";
        GUI.Label(new Rect(x, y, w, 24f), next, line);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }
}
