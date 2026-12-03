using System.Collections.Generic;
using UnityEngine;

public class CoinPool : MonoBehaviour
{
    [Header("Pool")]
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private int prewarm = 50;
    [SerializeField] private bool canGrow = true;

    private readonly Queue<GameObject> pool = new Queue<GameObject>();

    private void Awake()
    {
        Prewarm();
    }

    private void Prewarm()
    {
        if (coinPrefab == null)
        {
            // Debug.LogError("[CoinPool] coinPrefab no asignado.");
            return;
        }

        for (int i = 0; i < prewarm; i++)
        {
            GameObject go = Instantiate(coinPrefab, transform);
            go.SetActive(false);

            PooledCoin pooled = go.GetComponent<PooledCoin>();

            if (pooled == null)
            {
                pooled = go.AddComponent<PooledCoin>();
            }

            pooled.SetPool(this);

            pool.Enqueue(go);
        }
    }

    public GameObject Get(Vector3 position, Quaternion rotation)
    {
        GameObject go = null;

        if (pool.Count > 0)
        {
            go = pool.Dequeue();
        }
        else if (canGrow && coinPrefab != null)
        {
            go = Instantiate(coinPrefab, transform);

            PooledCoin pooled = go.GetComponent<PooledCoin>();

            if (pooled == null)
            {
                pooled = go.AddComponent<PooledCoin>();
            }

            pooled.SetPool(this);
        }

        if (go == null)
        {
            return null;
        }

        go.transform.SetPositionAndRotation(position, rotation);
        go.SetActive(true);

        return go;
    }

    public void Release(GameObject go)
    {
        if (go == null)
        {
            return;
        }

        go.SetActive(false);
        go.transform.SetParent(transform);

        pool.Enqueue(go);
    }
}
