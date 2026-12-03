using UnityEngine;

public class EmpujeEspada : MonoBehaviour
{
    [Header("Empuje")]
    [SerializeField] private float empuje = 2.5f;
    [SerializeField] private float empujeVertical = 0.2f;
    [SerializeField] private float cooldown = 0.05f;

    private float _lastHitTime;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.time - _lastHitTime < cooldown) return;

        //Enwmy Rb
        Rigidbody2D rb = other.attachedRigidbody;
        if (rb == null) rb = other.GetComponentInParent<Rigidbody2D>();
        if (rb == null) return;

        // Dirección de empuje
        Vector2 dir = (rb.position - (Vector2)transform.position).normalized;
        Vector2 force = new Vector2(dir.x * empuje, empujeVertical);

        //KnockBack
        rb.AddForce(force, ForceMode2D.Impulse);

        _lastHitTime = Time.time;

        Debug.Log($" Empuje aplicado a {rb.name} force={force}");
    }
}
