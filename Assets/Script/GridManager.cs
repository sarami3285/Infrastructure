using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class GridManager : UdonSharpBehaviour
{
    public int currentSelectedBuildingType = 1;

    [SerializeField] private ResourceManager resourceManager;

    private const int GRID_SIZE = 7;

    [UdonSynced]
    public int[] gridStates = new int[GRID_SIZE * GRID_SIZE];

    // 【新規追加】既に生成された建物オブジェクトを追跡する配列
    private GameObject[] spawnedBuildings;

    [SerializeField] private GameObject[] buildingPrefabs;
    [SerializeField] private GameObject gridTriggerPrefab;
    [SerializeField] private Transform buildingParent;

    [SerializeField] private float moneyUpdateInterval = 5f;
    [SerializeField] private float houseBaseRevenue = 10f;
    [SerializeField] private float electricBonus = 5f;
    [SerializeField] private float satisfactionPenalty = 3f;

    private const float CELL_WIDTH = 1.5f;
    private float lastMoneyUpdateTime = 0f;

    void Start()
    {
        int gridSizeSquared = GRID_SIZE * GRID_SIZE;

        // 【新規追加】追跡配列の初期化
        spawnedBuildings = new GameObject[gridSizeSquared];

        if (resourceManager != null)
        {
            resourceManager.Initialize(gridSizeSquared);
        }
        else
        {
            Debug.LogError("[GridManager] ResourceManagerが設定されていません！");
            return;
        }

        // 冗長なチェックを削除済み

        for (int x = 0; x < GRID_SIZE; x++)
        {
            for (int z = 0; z < GRID_SIZE; z++)
            {
                int index = x * GRID_SIZE + z;
                Vector3 position = new Vector3(x * CELL_WIDTH + CELL_WIDTH / 2f, 0f, z * CELL_WIDTH + CELL_WIDTH / 2f);

                GameObject trigger = VRCInstantiate(gridTriggerPrefab);
                trigger.transform.SetParent(this.transform);
                trigger.transform.localPosition = position;

                GridTrigger gridTriggerScript = (GridTrigger)trigger.GetComponent(typeof(UdonBehaviour));
                if (gridTriggerScript != null)
                {
                    gridTriggerScript.gridManager = this;
                    gridTriggerScript.gridIndex = index;
                }
            }
        }

        for (int i = 0; i < gridStates.Length; i++)
        {
            gridStates[i] = 0;
        }

        lastMoneyUpdateTime = Time.time;
    }

    public void SelectHouse()
    {
        currentSelectedBuildingType = 1;
        Debug.Log("選択: 家");
    }

    public void SelectPowerPlant()
    {
        currentSelectedBuildingType = 2;
        Debug.Log("選択: 火力発電所");
    }

    public void Update()
    {
        if (Networking.IsOwner(gameObject) && Time.time > lastMoneyUpdateTime + moneyUpdateInterval)
        {
            CalculatePowerPlantEffect();
            CalculateRevenue();
            lastMoneyUpdateTime = Time.time;
        }
    }

    public void CalculateRevenue()
    {
        float totalRevenue = 0f;

        float[] electricLevels = resourceManager.electricLevels;
        float[] satisfactionLevels = resourceManager.satisfactionLevels;

        for (int i = 0; i < gridStates.Length; i++)
        {
            if (gridStates[i] == 1)
            {
                float revenue = houseBaseRevenue;

                revenue += (electricLevels[i] / 100f) * electricBonus;
                revenue -= ((100f - satisfactionLevels[i]) / 100f) * satisfactionPenalty;

                totalRevenue += revenue;
            }
        }

        resourceManager.AddMoney(totalRevenue);
    }

    public void RequestBuild(int index, int buildingType)
    {
        float cost = (buildingType == 1) ? 100f : 500f;

        if (!resourceManager.CanAfford(cost))
        {
            Debug.Log("資金が足りません！");
            return;
        }

        if (!Networking.IsOwner(gameObject))
        {
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        }

        if (gridStates[index] == 0)
        {
            resourceManager.AddMoney(-cost);
            gridStates[index] = buildingType;
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(SynchronizeBuild));
        }
    }

    public void SynchronizeBuild()
    {
        for (int i = 0; i < gridStates.Length; i++)
        {
            int buildingType = gridStates[i];

            // 【修正】建物が存在する場合の処理
            if (buildingType > 0)
            {
                // 既に建物が生成され、追跡配列に格納されているかチェック
                if (spawnedBuildings[i] != null)
                {
                    continue; // 既に存在する場合はスキップ
                }

                int x = i / GRID_SIZE;
                int z = i % GRID_SIZE;
                Vector3 spawnPosition = new Vector3(
                    x * CELL_WIDTH + CELL_WIDTH / 2f,
                    0f,
                    z * CELL_WIDTH + CELL_WIDTH / 2f
                );

                int prefabIndex = buildingType - 1;
                if (prefabIndex >= 0 && prefabIndex < buildingPrefabs.Length)
                {
                    GameObject newBuilding = VRCInstantiate(buildingPrefabs[prefabIndex]);
                    newBuilding.transform.SetParent(buildingParent);
                    newBuilding.transform.localPosition = spawnPosition;

                    // 【新規追加】生成した建物を追跡配列に格納
                    spawnedBuildings[i] = newBuilding;
                }
            }
        }

        CalculatePowerPlantEffect();
    }

    private void CalculatePowerPlantEffect()
    {
        float[] electricLevels = resourceManager.electricLevels;
        float[] satisfactionLevels = resourceManager.satisfactionLevels;

        for (int i = 0; i < gridStates.Length; i++)
        {
            electricLevels[i] = 0f;
            satisfactionLevels[i] = 100f;
        }

        for (int i = 0; i < gridStates.Length; i++)
        {
            if (gridStates[i] == 2)
            {
                int x = i / GRID_SIZE;
                int z = i % GRID_SIZE;

                int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
                int[] dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

                for (int k = 0; k < dx.Length; k++)
                {
                    int nx = x + dx[k];
                    int nz = z + dz[k];

                    if (nx >= 0 && nx < GRID_SIZE && nz >= 0 && nz < GRID_SIZE)
                    {
                        int neighborIndex = nx * GRID_SIZE + nz;

                        // 🚨 修正箇所: neighborIndexが配列の有効範囲内かチェックを追加
                        if (neighborIndex >= 0 && neighborIndex < gridStates.Length)
                        {
                            if (gridStates[neighborIndex] == 1) // 139行目
                            {
                                electricLevels[neighborIndex] += 50f;
                                satisfactionLevels[neighborIndex] -= 20f;

                                electricLevels[neighborIndex] = Mathf.Clamp(electricLevels[neighborIndex], 0f, 100f);
                                satisfactionLevels[neighborIndex] = Mathf.Clamp(satisfactionLevels[neighborIndex], 0f, 100f);
                            }
                        }
                    }
                }
            }
        }
    }
}