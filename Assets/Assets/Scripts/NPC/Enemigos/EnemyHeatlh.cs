using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private int maxHP = 3;
    [SerializeField] private int currentHP;

    [Header("Knockback")]
    [SerializeField] private bool useKnockback = true;
    [SerializeField] private float knockbackForceX = 5f;
    [SerializeField] private float knockbackForceY = 2f;

    [Header("Muerte")]
    [SerializeField] private bool despawnAfterDeath = true;
    [SerializeField] private float deathDespawnDelay = 0.6f;
    [SerializeField] private bool disableCollidersOnDeath = true;

    [Header("Referencias")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;

    private bool isDead;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (currentHP <= 0) currentHP = maxHP;
    }

    private void OnEnable()
    {
        // Cuando vuelve del pool, reseteamos vida y estado
        currentHP = maxHP;
        isDead = false;

        // Por si se habían desactivado colliders en la muerte
        if (disableCollidersOnDeath)
        {
            var cols = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
                cols[i].enabled = true;
        }
    }

    public void TakeDamage(int amount, Transform attacker = null)
    {
        if (isDead) return;
        if (amount <= 0) return;

        currentHP -= amount;

        // Hurt trigger
        if (animator != null)
            animator.SetTrigger("Hurt");

        if (useKnockback && rb != null)
        {
            float dir = 0f;

            if (attacker != null)
                dir = Mathf.Sign(transform.position.x - attacker.position.x);
            else
                dir = 1f;

            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            rb.AddForce(new Vector2(dir * knockbackForceX, knockbackForceY), ForceMode2D.Impulse);
        }

        if (currentHP <= 0)
            Die();
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        //  Die trigger
        if (animator != null)
            animator.SetTrigger("Die");

        if (disableCollidersOnDeath)
        {
            var cols = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
                cols[i].enabled = false;
        }

        if (despawnAfterDeath)
            StartCoroutine(DespawnAfterDelay());
    }

    private IEnumerator DespawnAfterDelay()
    {
        yield return new WaitForSeconds(deathDespawnDelay);

        var pooled = GetComponent<PooledObject>();
        if (pooled != null && pooled.IsPooled())
        {
            pooled.ReturnToPool();
            yield break;
        }

        Destroy(gameObject);
    }
}
