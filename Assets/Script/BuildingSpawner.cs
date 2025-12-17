using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class BuildingSpawner : UdonSharpBehaviour
{
    // インスペクターで設定するプレハブの配列
    [SerializeField]
    private GameObject[] prefabs;

    // 生成地点のTransformの配列
    [SerializeField]
    private Transform[] spawnPoints;

    // 🌟 【新規】生成されたオブジェクトを格納する配列
    // nullであれば、その地点にはまだオブジェクトがないことを示します。
    private GameObject[] spawnedObjects;


    void Start()
    {
        // 🌟 Startで一度だけ、スポーンするオブジェクトの追跡配列を初期化します。
        int spawnCount = Mathf.Min(prefabs.Length, spawnPoints.Length);
        spawnedObjects = new GameObject[spawnCount];

        // 🌟 Startでは Spawn() を呼び出し、最初の生成を行います。
        Spawn();
    }

    // ❌ 【削除】Update() で毎フレーム Spawn() を呼ぶのは危険なため削除します。
    // private void Update()
    // {
    //     Spawn();
    // }

    // 🌟 Updateの代わりに、短い間隔でチェックを行う関数を定義します。
    // Udonでは標準のInvokeRepeatingは使えないため、
    // UdonSharpBehaviourのSendCustomEventDelayedSecondsを使用します。
    private void OnEnable()
    {
        // 🌟 5秒ごとにチェックイベントを繰り返し呼び出します（必要に応じて秒数を調整）。
        SendCustomEventDelayedSeconds(nameof(_CheckAndRespawns), 5.0f);
    }

    // UdonSharpBehaviourのカスタムイベントとして定義
    public void _CheckAndRespawns()
    {
        // 🌟 チェックを行い、オブジェクトがなくなっていたら再生成を試みます。
        Spawn();

        // 🌟 再度タイマーを設定し、イベントを繰り返します。
        SendCustomEventDelayedSeconds(nameof(_CheckAndRespawns), 5.0f);
    }


    void Spawn()
    {
        if (!Networking.IsMaster)
        {
            return;
        }

        int spawnCount = Mathf.Min(prefabs.Length, spawnPoints.Length);

        if (spawnCount == 0)
        {
            Debug.LogWarning("BuildingSpawner: prefabs配列またはspawnPoints配列が空です。");
            return;
        }

        for (int i = 0; i < spawnCount; i++)
        {
            // 🌟 【追跡チェック】
            // i番目の地点に、まだオブジェクトが存在するかどうかを確認します。
            // 配列のi番目がnull、または参照しているGameObjectが破棄されていたら再生成します。
            if (spawnedObjects[i] == null)
            {
                GameObject prefabToSpawn = prefabs[i];
                Transform spawnLocation = spawnPoints[i];

                if (prefabToSpawn != null && spawnLocation != null)
                {
                    GameObject spawnedObject = Instantiate(
                        prefabToSpawn,
                        spawnLocation.position,
                        spawnLocation.rotation
                    );

                    // 🌟 【更新】生成したオブジェクトを配列に格納して追跡します。
                    spawnedObjects[i] = spawnedObject;

                    Debug.Log($"BuildingSpawner: 地点 {i} に {prefabToSpawn.name} を生成しました。");
                }
                else
                {
                    Debug.LogWarning($"BuildingSpawner: 配列のインデックス {i} のプレハブまたは生成地点がヌルです。スキップします。");
                }
            }
        }
    }
}