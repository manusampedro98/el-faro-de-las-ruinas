using UnityEngine;

public class SwordDamage : MonoBehaviour
{
    [Header("Daño")]
    [SerializeField] private int damage = 1;

    [Header("Filtrar capa Enemy")]
    [SerializeField] private LayerMask enemyLayer;

    [SerializeField] private Transform attacker;

    private void Awake()
    {
        if (attacker == null)
            attacker = transform.root;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Filtrar por layer Enemy
        if (enemyLayer.value != 0)
        {
            if ((enemyLayer.value & (1 << other.gameObject.layer)) == 0)
                return;
        }

        var enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy == null) return;

        enemy.TakeDamage(damage, attacker);
    }
}
