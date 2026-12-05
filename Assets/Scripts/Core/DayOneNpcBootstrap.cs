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
    private string setupStatus = "Dang khoi tao NPC va du lieu cua hang.";
    public int SoKhachMucTieu { get; private set; } = 7;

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
        inventoryManager.shelves.Clear();
        foreach (ShelfInventory shelf in productShelves.Values) shelf.BeginPhysicalSync();
        var shelfCenters = new Dictionary<ProductData, Vector3>();
        var shelfCounts = new Dictionary<ProductData, int>();
        foreach (ODatHang slot in FindObjectsByType<ODatHang>())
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
                if (NavMesh.SamplePosition(center, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    entry.Value.destinationPoint.transform.position = hit.position;
                if (entry.Value.destinationPoint.lookPoint != null)
                    entry.Value.destinationPoint.lookPoint.position = center + Vector3.up * 0.6f;
            }
        }
    }

    public void StartDayOneCustomers()
    {
        if (!ready || spawner == null) return;
        if (!spawner.ResetDailyRun())
        {
            spawner.ReportStatus("Khach cua ngay truoc van chua roi het cua hang.");
            return;
        }
        int level = Mathf.Clamp(EconomyManager.Instance != null ? EconomyManager.Instance.StoreLevel : 1, 1, 3);
        int minCustomers = level == 1 ? 6 : level == 2 ? 9 : 12;
        int maxCustomers = level == 1 ? 8 : level == 2 ? 11 : 15;
        int minBasket = level == 1 ? 3 : level == 2 ? 5 : 6;
        int maxBasket = level == 1 ? 5 : level == 2 ? 6 : 9;
        int requestedCustomers = Random.Range(minCustomers, maxCustomers + 1);
        List<CustomerSpawner.DayOneCustomerOrder> orders = BuildDayOneOrders(requestedCustomers, minBasket, maxBasket);
        if (orders.Count == 0)
        {
            spawner.ReportStatus("Chua co mat hang trong danh muc Ngay 1 nao tren ke.");
            Debug.LogWarning("Day 1 NPC setup: no stocked products match the order catalog.", this);
            return;
        }
        spawner.dayOneOrders = orders;
        spawner.maxTotalCustomers = orders.Count;
        float averageSpawnGap = 480f / Mathf.Max(1, orders.Count);
        spawner.minSpawnInterval = Mathf.Max(2f, averageSpawnGap * 0.75f);
        spawner.maxSpawnInterval = averageSpawnGap * 1.25f;
        SoKhachMucTieu = orders.Count;
        spawner.ReportStatus($"Da tao {orders.Count} don hang tu cac mat hang dang co tren ke.");
        spawner.StartSpawning();
    }

    public int ActiveCustomerCount => spawner != null ? spawner.ActiveCustomerCount : 0;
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

    private List<CustomerSpawner.DayOneCustomerOrder> BuildDayOneOrders(int customerTarget, int minBasket, int maxBasket)
    {
        var stock = new Dictionary<ProductData, int>();
        foreach (ODatHang slot in FindObjectsByType<ODatHang>())
        {
            ProductData product = ProductFor(slot.MaSanPham);
            if (product == null || slot.SoLuongHienTai <= 0) continue;
            stock[product] = stock.TryGetValue(product, out int count)
                ? count + slot.SoLuongHienTai
                : slot.SoLuongHienTai;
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
        ODatHang[] slots = FindObjectsByType<ODatHang>();
        Vector3 shelfCenter = Vector3.zero;
        if (slots.Length > 0)
        {
            foreach (ODatHang slot in slots) shelfCenter += slot.transform.position;
            shelfCenter /= slots.Length;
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
        Vector3 outsideDirection = door != null
            ? Vector3.ProjectOnPlane(door.HuongRaNgoai, Vector3.up).normalized
            : Vector3.back;
        if (outsideDirection.sqrMagnitude < 0.001f) outsideDirection = Vector3.back;
        Vector3 doorPosition = door != null
            ? door.ViTriCua
            : shelfCenter + new Vector3(0f, 0f, -3.7f);
        doorPosition.y = 0f;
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
        NPCDestinationPoint exit = MakeDestination(systems.transform, "NPC Exit", doorPosition + outsideDirection * 1.2f, NPCDestinationPoint.DestinationType.Exit, null);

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

        CustomerSpawnPoint spawnPoint = MakeSpawn(systems.transform, "NPC Spawn", doorPosition + outsideDirection * 2.5f);
        spawner = systems.AddComponent<CustomerSpawner>();
        spawner.customerPrefab = customerPrefab;
        spawner.spawnPoints = new List<CustomerSpawnPoint> { spawnPoint };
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
        GUI.skin.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        float width = Mathf.Min(350f, Screen.width - 36f);
        Rect panel = new Rect(Screen.width - width - 18f, 16f, width, 202f);
        GUI.Box(panel, GUIContent.none);

        GUIStyle heading = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
        GUIStyle line = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            normal = { textColor = Color.white },
            wordWrap = true
        };

        float x = panel.x + 14f;
        float y = panel.y + 10f;
        float textWidth = panel.width - 28f;
        GUI.Label(new Rect(x, y, textWidth, 25f), "TÌNH TRẠNG CỬA HÀNG", heading);
        y += 29f;

        QuanLyNgayMot manager = QuanLyNgayMot.Instance;
        bool isOpen = manager != null &&
            manager.TrangThaiHienTai == QuanLyNgayMot.TrangThaiNgay.DangMoCua;
        GUI.Label(new Rect(x, y, textWidth, 23f),
            "Giờ trong ngày: " + (manager != null ? manager.GioHienTai : "--:--") +
            (isOpen ? "  |  ĐANG MỞ" : "  |  CHƯA MỞ"), line);
        y += 24f;

        int served = manager != null ? manager.SoKhachDaThanhToan : 0;
        int target = Mathf.Max(SoKhachMucTieu, 0);
        int spawned = spawner != null ? spawner.TotalSpawnedCustomers : 0;
        int active = spawner != null ? spawner.ActiveCustomerCount : 0;
        GUI.Label(new Rect(x, y, textWidth, 23f),
            $"Khách đã vào: {spawned}/{target}  |  Đang trong cửa hàng: {active}", line);
        y += 24f;
        GUI.Label(new Rect(x, y, textWidth, 23f), $"Đã thanh toán: {served}/{target}", line);
        y += 25f;

        string next = !isOpen
            ? "Nhấn O để mở cửa hàng và bắt đầu đón khách."
            : spawner != null && spawner.IsSpawning
                ? $"Khách tiếp theo dự kiến sau {spawner.SecondsUntilNextSpawn:0} giây."
                : spawner != null && spawned >= target
                    ? "Đã gọi đủ khách; họ đang hoàn tất mua sắm."
                    : "Đang chờ khách xuất hiện; xem trạng thái bên dưới.";
        GUI.Label(new Rect(x, y, textWidth, 26f), next, line);
        y += 26f;

        string status = !ready
            ? setupStatus
            : spawner != null ? spawner.LastSpawnStatus : "Chưa có CustomerSpawner.";
        GUI.Label(new Rect(x, y, textWidth, panel.yMax - y - 8f), status, line);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }
}
