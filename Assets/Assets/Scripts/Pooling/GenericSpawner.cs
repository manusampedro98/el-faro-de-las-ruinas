using UnityEngine;

public class GenericSpawner : MonoBehaviour
{
    [Header("Qué spawneo")]
    [SerializeField] private GameObject prefab;

    [Header("Spawn")]
    [SerializeField] private float interval = 0.5f;
    [SerializeField] private int maxAlive = 20;

    [Header("Área (local)")]
    [SerializeField] private Vector2 areaSize = new Vector2(6f, 3f);

    private float timer;
    private int alive;

    private void Update()
    {
        if (prefab == null || PoolManager.Instance == null)
        {
            return;
        }

        timer += Time.deltaTime;

        if (timer >= interval)
        {
            timer = 0f;

            if (alive < maxAlive)
            {
                SpawnOne();
            }
        }
    }

    private void SpawnOne()
    {
        GameObject go = PoolManager.Instance.Spawn(prefab, RandomPoint(), Quaternion.identity);

        if (go == null)
        {
            return;
        }

        alive++;

        AliveHook hook = go.GetComponent<AliveHook>();

        if (hook == null)
        {
            hook = go.AddComponent<AliveHook>();
        }

        hook.SetOwner(this);
    }

    private Vector3 RandomPoint()
    {
        Vector2 half = areaSize * 0.5f;

        float x = Random.Range(-half.x, half.x);
        float y = Random.Range(-half.y, half.y);

        return transform.TransformPoint(new Vector3(x, y, 0f));
    }

    public void NotifyReturned()
    {
        alive = Mathf.Max(0, alive - 1);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(areaSize.x, areaSize.y, 0f));
    }
}

public class AliveHook : MonoBehaviour
{
    private GenericSpawner owner;

    public void SetOwner(GenericSpawner spawner)
    {
        owner = spawner;
    }

    private void OnDisable()
    {
        if (owner != null)
        {
            owner.NotifyReturned();
        }
    }
}
