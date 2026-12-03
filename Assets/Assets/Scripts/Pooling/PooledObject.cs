using UnityEngine;

public class PooledObject : MonoBehaviour
{
    public GameObject PrefabKey { get; private set; }

    public void SetPrefabKey(GameObject prefabKey)
    {
        PrefabKey = prefabKey;
    }

    public bool IsPooled()
    {
        return PrefabKey != null && PoolManager.Instance != null;
    }

    public void ReturnToPool()
    {
        if (PoolManager.Instance == null || PrefabKey == null)
        {
            Destroy(gameObject);
            return;
        }

        PoolManager.Instance.Despawn(gameObject);
    }
}
