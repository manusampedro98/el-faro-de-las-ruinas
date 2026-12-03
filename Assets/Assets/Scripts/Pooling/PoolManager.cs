using System.Collections.Generic;
using UnityEngine;

public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    [System.Serializable]
    public class PoolConfig
    {
        public GameObject prefab;
        public int prewarm = 20;
        public bool canGrow = true;
    }

    [Header("Pools configurados (opcional)")]
    [SerializeField] private List<PoolConfig> pools = new List<PoolConfig>();

    private readonly Dictionary<GameObject, Queue<GameObject>> poolMap = new Dictionary<GameObject, Queue<GameObject>>();
    private readonly Dictionary<GameObject, PoolConfig> configMap = new Dictionary<GameObject, PoolConfig>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        RegisterConfiguredPools();
    }

    private void RegisterConfiguredPools()
    {
        for (int i = 0; i < pools.Count; i++)
        {
            PoolConfig cfg = pools[i];

            if (cfg == null || cfg.prefab == null)
            {
                continue;
            }

            if (!configMap.ContainsKey(cfg.prefab))
            {
                configMap.Add(cfg.prefab, cfg);
            }

            EnsurePool(cfg.prefab);
            Prewarm(cfg.prefab, cfg.prewarm);
        }
    }

    private void EnsurePool(GameObject prefab)
    {
        if (!poolMap.ContainsKey(prefab))
        {
            poolMap.Add(prefab, new Queue<GameObject>());
        }
    }

    private void Prewarm(GameObject prefab, int amount)
    {
        if (prefab == null || amount <= 0)
        {
            return;
        }

        EnsurePool(prefab);

        for (int i = 0; i < amount; i++)
        {
            GameObject go = CreateNew(prefab);
            go.SetActive(false);
            poolMap[prefab].Enqueue(go);
        }
    }

    private GameObject CreateNew(GameObject prefab)
    {
        GameObject go = Instantiate(prefab, transform);

        PooledObject pooled = go.GetComponent<PooledObject>();

        if (pooled == null)
        {
            pooled = go.AddComponent<PooledObject>();
        }

        pooled.SetPrefabKey(prefab);

        return go;
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            // Debug.LogError("[PoolManager] Spawn() llamado con prefab null.");
            return null;
        }

        EnsurePool(prefab);

        GameObject go = null;

        if (poolMap[prefab].Count > 0)
        {
            go = poolMap[prefab].Dequeue();
        }
        else
        {
            bool canGrowLocal = true;

            if (configMap.TryGetValue(prefab, out PoolConfig cfg))
            {
                canGrowLocal = cfg.canGrow;
            }

            if (!canGrowLocal)
            {
                return null;
            }

            go = CreateNew(prefab);
        }

        go.transform.SetPositionAndRotation(position, rotation);
        go.SetActive(true);

        return go;
    }

    public void Despawn(GameObject go)
    {
        if (go == null)
        {
            return;
        }

        PooledObject pooled = go.GetComponent<PooledObject>();

        if (pooled == null || pooled.PrefabKey == null)
        {
            Destroy(go);
            return;
        }

        GameObject prefab = pooled.PrefabKey;

        EnsurePool(prefab);

        go.SetActive(false);
        go.transform.SetParent(transform);
        poolMap[prefab].Enqueue(go);
    }

    public void Despawn(PooledObject pooled)
    {
        if (pooled == null)
        {
            return;
        }

        Despawn(pooled.gameObject);
    }
}
