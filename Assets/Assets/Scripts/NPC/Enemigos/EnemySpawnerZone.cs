using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EnemySpawnerZone : MonoBehaviour
{
    [Header("Prefab enemigo")]
    [SerializeField] private GameObject enemyPrefab;

    [Header("Spawn")]
    [SerializeField] private int spawnCount = 3;
    [SerializeField] private Vector2 areaSize = new Vector2(6f, 3f);
    [SerializeField] private int maxTriesPerEnemy = 25;

    [Header("Evitar paredes")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float checkRadius = 0.25f;

    [Header("Reglas")]
    [SerializeField] private bool spawnOnlyOnce = true;

    [Header("Roguelite")]
    [SerializeField] private bool preventRespawnWhileAlive = true;
    [SerializeField] private float respawnCooldown = 0f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private bool hasSpawned;
    private bool playerInside;
    private int aliveCount;
    private float lastSpawnTime;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();

        if (col != null && !col.isTrigger)
        {
            col.isTrigger = true;

            // if (debugLogs) { Debug.Log($"[EnemySpawnerZone] '{name}' no era Trigger. Lo he puesto en Trigger automáticamente."); }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // if (debugLogs) { Debug.Log($"[EnemySpawnerZone] Enter: {other.name} | Tag={other.tag}"); }

        if (spawnOnlyOnce && hasSpawned)
        {
            // if (debugLogs) { Debug.Log("[EnemySpawnerZone] spawnOnlyOnce activo y ya se spawneó. No hago nada."); }
            return;
        }

        if (!other.CompareTag("Player"))
        {
            // if (debugLogs) { Debug.Log("[EnemySpawnerZone] El que entra no tiene tag Player. No hago nada."); }
            return;
        }

        if (playerInside)
        {
            // if (debugLogs) { Debug.Log("[EnemySpawnerZone] Player ya estaba dentro. No repito spawn."); }
            return;
        }

        playerInside = true;

        if (respawnCooldown > 0f && Time.time < lastSpawnTime + respawnCooldown)
        {
            // if (debugLogs) { Debug.Log("[EnemySpawnerZone] En cooldown. No spawneo aún."); }
            return;
        }

        if (preventRespawnWhileAlive && aliveCount > 0)
        {
            // if (debugLogs) { Debug.Log($"[EnemySpawnerZone] Aún quedan enemigos vivos ({aliveCount}). No spawneo otra oleada."); }
            return;
        }

        SpawnWave();

        hasSpawned = true;
        lastSpawnTime = Time.time;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        playerInside = false;

        // if (debugLogs) { Debug.Log("[EnemySpawnerZone] Player salió. Al reentrar podrá spawnear otra vez."); }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!debugLogs)
        {
            return;
        }

        if (other.CompareTag("Player"))
        {
            // Debug.Log("[EnemySpawnerZone] Player está DENTRO del trigger (OnTriggerStay2D).");
        }
    }

    private void SpawnWave()
    {
        if (enemyPrefab == null)
        {
            // Debug.LogError("[EnemySpawnerZone] enemyPrefab no asignado.");
            return;
        }

        int spawned = 0;

        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 pos;

            if (!FindValidPoint(out pos))
            {
                continue;
            }

            GameObject enemy = null;

            if (PoolManager.Instance != null)
            {
                enemy = PoolManager.Instance.Spawn(enemyPrefab, pos, Quaternion.identity);
            }
            else
            {
                enemy = Instantiate(enemyPrefab, pos, Quaternion.identity);
            }

            if (enemy != null)
            {
                spawned++;
                aliveCount++;

                SpawnerAliveHook hook = enemy.GetComponent<SpawnerAliveHook>();

                if (hook == null)
                {
                    hook = enemy.AddComponent<SpawnerAliveHook>();
                }

                hook.SetOwner(this);
            }
        }

        // if (debugLogs) { Debug.Log($"[EnemySpawnerZone] Oleada: {spawned}/{spawnCount} | Alive={aliveCount}"); }
    }

    private bool FindValidPoint(out Vector3 point)
    {
        for (int i = 0; i < maxTriesPerEnemy; i++)
        {
            Vector3 candidate = RandomPoint();

            if (obstacleMask.value != 0)
            {
                Collider2D hit = Physics2D.OverlapCircle(candidate, checkRadius, obstacleMask);

                if (hit != null)
                {
                    continue;
                }
            }

            point = candidate;
            return true;
        }

        point = transform.position;
        return false;
    }

    private Vector3 RandomPoint()
    {
        Vector2 half = areaSize * 0.5f;

        float x = Random.Range(-half.x, half.x);
        float y = Random.Range(-half.y, half.y);

        return transform.TransformPoint(new Vector3(x, y, 0f));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(areaSize.x, areaSize.y, 0f));
    }

    public void NotifyEnemyGone()
    {
        aliveCount = Mathf.Max(0, aliveCount - 1);

        // if (debugLogs) { Debug.Log($"[EnemySpawnerZone] Enemy gone. Alive={aliveCount}"); }
    }
}

public class SpawnerAliveHook : MonoBehaviour
{
    private EnemySpawnerZone owner;
    private bool notified;

    public void SetOwner(EnemySpawnerZone spawner)
    {
        owner = spawner;
        notified = false;
    }

    private void OnDisable()
    {
        NotifyOnce();
    }

    private void OnDestroy()
    {
        NotifyOnce();
    }

    private void NotifyOnce()
    {
        if (notified)
        {
            return;
        }

        notified = true;

        if (owner != null)
        {
            owner.NotifyEnemyGone();
        }
    }
}
