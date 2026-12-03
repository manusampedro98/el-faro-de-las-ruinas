using UnityEngine;

public class CoinSpawner : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CoinPool pool;

    [Header("Spawn")]
    [SerializeField] private float spawnInterval = 0.5f;
    [SerializeField] private int maxAlive = 20;

    [Header("Área (local)")]
    [SerializeField] private Vector2 areaSize = new Vector2(6f, 3f);

    private float timer;
    private int aliveCount;

    private void Awake()
    {
        if (pool == null)
        {
            pool = FindFirstObjectByType<CoinPool>();
        }

        if (pool == null)
        {
            // Debug.LogError("[CoinSpawner] No se encontró CoinPool en escena.");
        }
    }

    private void Update()
    {
        if (pool == null)
        {
            return;
        }

        timer += Time.deltaTime;

        if (timer >= spawnInterval)
        {
            timer = 0f;

            if (aliveCount < maxAlive)
            {
                SpawnOne();
            }
        }
    }

    private void SpawnOne()
    {
        Vector3 pos = GetRandomPointInArea();
        GameObject go = pool.Get(pos, Quaternion.identity);

        if (go == null)
        {
            return;
        }

        aliveCount++;

        PooledCoin pooled = go.GetComponent<PooledCoin>();

        if (pooled != null)
        {
            PooledCoinHook hook = go.GetComponent<PooledCoinHook>();

            if (hook == null)
            {
                hook = go.AddComponent<PooledCoinHook>();
            }

            hook.SetOwner(this);
        }
    }

    private Vector3 GetRandomPointInArea()
    {
        Vector2 half = areaSize * 0.5f;

        float x = Random.Range(-half.x, half.x);
        float y = Random.Range(-half.y, half.y);

        return transform.TransformPoint(new Vector3(x, y, 0f));
    }

    public void NotifyCoinReturned()
    {
        aliveCount = Mathf.Max(0, aliveCount - 1);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(areaSize.x, areaSize.y, 0f));
    }
}