using UnityEngine;

public class PooledCoin : MonoBehaviour
{
    private CoinPool pool;

    public void SetPool(CoinPool p)
    {
        pool = p;
    }

    public bool HasPool()
    {
        return pool != null;
    }

    public void ReturnToPool()
    {
        if (pool == null)
        {
            Destroy(gameObject);
            return;
        }

        pool.Release(gameObject);
    }
}
