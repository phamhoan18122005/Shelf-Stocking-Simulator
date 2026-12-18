
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class CustomerSpawner : MonoBehaviour
{
    [Header("Prefab khach hang")]
    public GameObject customerPrefab;

    [Header("Cac vi tri sinh NPC")]
    public List<CustomerSpawnPoint> spawnPoints = new();

    [Header("Cac diem den bat buoc")]
    public NPCDestinationPoint entrancePoint;
    public NPCDestinationPoint checkoutPoint;
    public NPCDestinationPoint exitPoint;

    [Header("Quan ly Hierarchy")]
    public Transform customerContainer;

    [Header("Cau hinh sinh NPC")]
    public bool spawnOnStart = true;

    [Min(0f)]
    public float initialDelay = 2f;

    [Min(0.1f)]
    public float minSpawnInterval = 5f;

    [Min(0.1f)]
    public float maxSpawnInterval = 8f;

    [Min(1)]
    public int maxActiveCustomers = 5;

    [System.Serializable]
    public class DayOneCustomerOrder
    {
        public List<ProductData> products = new();
        public List<int> quantities = new();
    }

    [Header("Kich ban Ngay 1 (tuy chon)")]
    public List<DayOneCustomerOrder> dayOneOrders = new();
    public int maxTotalCustomers;

    [Min(0.1f)]
    public float spawnClearRadius = 1.2f;

    [Min(0.1f)]
    public float entranceClearRadius = 2f;

    [Header("Thong tin theo doi")]
    [SerializeField]
    private List<CustomerAI> activeCustomers = new();

    [SerializeField]
    private int currentActiveCustomers;

    [SerializeField]
    private int totalSpawnedCustomers;

    [SerializeField]
    private int totalFinishedCustomers;

    [SerializeField]
    private int totalFailedCustomers;

    [SerializeField]
    private bool isSpawning;

    private Coroutine spawnCoroutine;
    private NavMeshAgent prefabAgent;
    private float nextSpawnTime;
    private string lastSpawnStatus = "Cua hang chua mo.";

    public int TotalSpawnedCustomers => totalSpawnedCustomers;
    public int ActiveCustomerCount => activeCustomers.Count;
    public IReadOnlyList<CustomerAI> ActiveCustomers => activeCustomers;
    public float SecondsUntilNextSpawn => isSpawning ? Mathf.Max(0f, nextSpawnTime - Time.time) : 0f;
    public bool IsSpawning => isSpawning;
    public string LastSpawnStatus => lastSpawnStatus;
    public void ReportStatus(string message) { lastSpawnStatus = message; }

    public bool ResetDailyRun()
    {
        if (activeCustomers.Exists(customer => customer != null)) return false;
        StopSpawning();
        activeCustomers.Clear();
        dayOneOrders.Clear();
        totalSpawnedCustomers = 0;
        totalFinishedCustomers = 0;
        totalFailedCustomers = 0;
        currentActiveCustomers = 0;
        lastSpawnStatus = "San sang cho ngay moi.";
        return true;
    }

    private void Start()
    {
        if (spawnOnStart)
        {
            StartSpawning();
        }
    }

    private void Update()
    {
        CleanupCustomers();
    }

    // Bat dau sinh NPC
    public void StartSpawning()
    {
        if (spawnCoroutine != null)
            return;

        if (!ValidateConfiguration())
        {
            lastSpawnStatus = "Cau hinh NPC chua san sang; xem Console.";
            return;
        }

        isSpawning = true;
        lastSpawnStatus = "Khach dau tien dang tren duong vao.";

        spawnCoroutine = StartCoroutine(
            SpawnRoutine()
        );

        Debug.Log(
            "CustomerSpawner da bat dau!",
            this
        );
    }

    // Dung sinh NPC moi
    public void StopSpawning()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }

        isSpawning = false;
        nextSpawnTime = 0f;
    }

    private IEnumerator SpawnRoutine()
    {
        nextSpawnTime = Time.time + initialDelay;
        yield return new WaitForSeconds(initialDelay);

        while (isSpawning)
        {
            if (maxTotalCustomers > 0 && totalSpawnedCustomers >= maxTotalCustomers)
            {
                lastSpawnStatus = "Da sinh du khach; dang cho ho mua sam va roi cua hang.";
                StopSpawning();
                yield break;
            }
            TrySpawnCustomer();
            if (maxTotalCustomers > 0 && totalSpawnedCustomers >= maxTotalCustomers)
            {
                lastSpawnStatus = "Da sinh du khach; dang cho ho mua sam va roi cua hang.";
                StopSpawning();
                yield break;
            }

            float interval = Random.Range(
                minSpawnInterval,
                Mathf.Max(
                    minSpawnInterval,
                    maxSpawnInterval
                )
            );

            nextSpawnTime = Time.time + interval;
            yield return new WaitForSeconds(interval);
        }
    }

    // Kiem tra va sinh mot NPC
    public bool TrySpawnCustomer()
    {
        if (!ValidateConfiguration())
            return false;

        CleanupCustomers();

        if (activeCustomers.Count >= maxActiveCustomers)
        {
            lastSpawnStatus = "Dang cho khach hien tai roi quay thanh toan.";
            return false;
        }

        // Khong sinh them khi cua vao dang dong
        if (!IsAreaClear(
            entrancePoint.transform.position,
            entranceClearRadius))
        {
            lastSpawnStatus = "Cua vao dang bi chan; se thu lai sau.";
            return false;
        }

        if (!TryFindSpawnPoint(
            out CustomerSpawnPoint selectedPoint,
            out Vector3 spawnPosition))
        {
            lastSpawnStatus = "Khong tim thay diem spawn/NavMesh hop le; xem Console.";
            return false;
        }

        // NPC hien tai co Base Offset = 1
        Vector3 rootPosition =
            spawnPosition +
            Vector3.up * prefabAgent.baseOffset;

        GameObject customerObject = Instantiate(
            customerPrefab,
            rootPosition,
            selectedPoint.transform.rotation,
            customerContainer
        );

        CustomerAI customer =
            customerObject.GetComponent<CustomerAI>();

        if (maxTotalCustomers > 0 && totalSpawnedCustomers >= maxTotalCustomers)
        {
            Destroy(customerObject);
            lastSpawnStatus = "NPC khong dung tren NavMesh; xem Console.";
            return false;
        }

        NPCShoppingList shoppingList = customerObject.GetComponent<NPCShoppingList>();
        if (shoppingList != null && totalSpawnedCustomers < dayOneOrders.Count)
        {
            DayOneCustomerOrder order = dayOneOrders[totalSpawnedCustomers];
            shoppingList.ConfigureDayOne(order.products, order.quantities);
        }

        NavMeshAgent agent =
            customerObject.GetComponent<NavMeshAgent>();

        // Gan tham chieu truoc khi Start cua NPC chay
        customer.Initialize(
            entrancePoint,
            checkoutPoint,
            exitPoint
        );

        // Kiem tra Agent da gan vao NavMesh
        if (!agent.isOnNavMesh)
        {
            Debug.LogError(
                "NPC moi khong nam tren NavMesh!",
                customerObject
            );

            customerObject.SetActive(false);
            Destroy(customerObject);
            return false;
        }

        totalSpawnedCustomers++;

        customerObject.name =
            "CustomerNPC_" +
            totalSpawnedCustomers.ToString("D3");

        // Phan bo priority de han che un tac
        agent.avoidancePriority =
            Random.Range(30, 71);
        // Khach di xuyen qua nhau va xuyen qua nguoi choi, khong day nhau; hang cho o quay da co diem dung rieng
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        foreach (Collider vaCham in customerObject.GetComponentsInChildren<Collider>())
            vaCham.isTrigger = true;

        activeCustomers.Add(customer);
        lastSpawnStatus = customerObject.name + " da vao cua hang.";

        currentActiveCustomers =
            activeCustomers.Count;

        Debug.Log(
            customerObject.name +
            " da duoc sinh tai " +
            selectedPoint.name +
            " | NPC hien tai: " +
            currentActiveCustomers +
            "/" + maxActiveCustomers,
            customerObject
        );

        return true;
    }

    // Tim SpawnPoint hop le
    private bool TryFindSpawnPoint(
        out CustomerSpawnPoint selectedPoint,
        out Vector3 spawnPosition)
    {
        selectedPoint = null;
        spawnPosition = Vector3.zero;

        int count = spawnPoints.Count;
        int startIndex = Random.Range(0, count);

        NavMeshQueryFilter filter =
            new NavMeshQueryFilter
            {
                agentTypeID = prefabAgent.agentTypeID,
                areaMask = prefabAgent.areaMask
            };

        for (int i = 0; i < count; i++)
        {
            int index = (startIndex + i) % count;

            CustomerSpawnPoint point =
                spawnPoints[index];

            if (point == null ||
                !point.isAvailable ||
                !point.isActiveAndEnabled)
            {
                continue;
            }

            if (!point.TryGetSpawnPosition(
                out Vector3 candidate))
            {
                continue;
            }

            // Kiem tra dung loai NavMesh cua Agent
            if (!NavMesh.SamplePosition(
                candidate,
                out NavMeshHit hit,
                point.sampleDistance,
                filter))
            {
                continue;
            }

            if (!IsAreaClear(
                hit.position,
                spawnClearRadius))
            {
                continue;
            }

            // Kiem tra co duong di den Entrance
            NavMeshPath path = new NavMeshPath();

            if (!NavMesh.SamplePosition(
                entrancePoint.transform.position,
                out NavMeshHit entranceHit,
                1f,
                filter))
            {
                continue;
            }

            bool hasPath = NavMesh.CalculatePath(
                hit.position,
                entranceHit.position,
                filter,
                path
            );

            if (!hasPath ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            selectedPoint = point;
            spawnPosition = hit.position;

            return true;
        }

        return false;
    }

    // Kiem tra khu vuc co NPC khac hay khong
    private bool IsAreaClear(
        Vector3 position,
        float radius)
    {
        foreach (CustomerAI customer in activeCustomers)
        {
            if (customer == null)
                continue;

            Vector3 difference =
                customer.transform.position - position;

            difference.y = 0f;

            if (difference.sqrMagnitude < radius * radius)
            {
                return false;
            }
        }

        return true;
    }

    // Xoa NPC da hoan thanh hoac gap loi
    private void CleanupCustomers()
    {
        for (int i = activeCustomers.Count - 1;
             i >= 0;
             i--)
        {
            CustomerAI customer = activeCustomers[i];

            if (customer == null)
            {
                activeCustomers.RemoveAt(i);
                continue;
            }

            if (customer.IsFinished)
            {
                totalFinishedCustomers++;

                Debug.Log(
                    customer.name +
                    " da hoan thanh mua sam va roi cua hang.",
                    customer
                );
            }
            else if (customer.IsFailed)
            {
                totalFailedCustomers++;
                lastSpawnStatus = "NPC gap loi: " + customer.LastError;

                Debug.LogWarning(
                    customer.name +
                    " gap loi va duoc loai khoi he thong.",
                    customer
                );
            }
            else
            {
                continue;
            }

            activeCustomers.RemoveAt(i);

            customer.gameObject.SetActive(false);

            Destroy(customer.gameObject);
        }

        currentActiveCustomers =
            activeCustomers.Count;
    }

    // Kiem tra cau hinh Inspector
    private bool ValidateConfiguration()
    {
        if (customerPrefab == null)
        {
            Debug.LogError("Chua gan Customer Prefab!", this);
            return false;
        }

        CustomerAI prefabAI =
            customerPrefab.GetComponent<CustomerAI>();

        prefabAgent =
            customerPrefab.GetComponent<NavMeshAgent>();

        if (prefabAI == null ||
            prefabAgent == null ||
            !prefabAI.enabled ||
            !prefabAgent.enabled ||
            !customerPrefab.activeSelf)
        {
            Debug.LogError(
                "Customer Prefab thieu component hoac chua duoc bat!",
                this
            );

            return false;
        }

        if (spawnPoints == null ||
            spawnPoints.Count == 0)
        {
            Debug.LogError("Chua gan SpawnPoints!", this);
            return false;
        }

        if (entrancePoint == null ||
            checkoutPoint == null ||
            exitPoint == null)
        {
            Debug.LogError(
                "Chua gan du cac diem den bat buoc!",
                this
            );

            return false;
        }

        return true;
    }

    [ContextMenu("Spawn One Customer")]
    private void SpawnOneCustomer()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning(
                "Hay bat Play Mode truoc!",
                this
            );

            return;
        }

        TrySpawnCustomer();
    }

    private void OnDisable()
    {
        StopSpawning();
    }
}
