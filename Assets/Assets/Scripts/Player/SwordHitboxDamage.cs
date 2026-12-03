using System.Collections.Generic;
using UnityEngine;

public class SwordHitboxDamage : MonoBehaviour
{
    [Header("Daño")]
    [SerializeField] private int damage = 1;

    [Header("Filtrado")]
    [SerializeField] private LayerMask enemyLayer;

    [Header("Opcional")]
    [SerializeField] private Transform attacker;

    private readonly HashSet<int> hitIdsThisSwing = new HashSet<int>();

    private void Awake()
    {
        if (attacker == null)
        {
            attacker = transform.root;
        }
    }

    private void OnEnable()
    {
        hitIdsThisSwing.Clear();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (enemyLayer.value != 0)
        {
            if ((enemyLayer.value & (1 << other.gameObject.layer)) == 0)
            {
                return;
            }
        }

        EnemyHealth health = other.GetComponentInParent<EnemyHealth>();

        if (health == null)
        {
            return;
        }

        int id = health.gameObject.GetInstanceID();

        if (hitIdsThisSwing.Contains(id))
        {
            return;
        }

        hitIdsThisSwing.Add(id);
        health.TakeDamage(damage, attacker);
    }
}
