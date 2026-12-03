using UnityEngine;

public class EnemyAI2D : MonoBehaviour
{
    public enum State { Patrol, Chase }

    [Header("Estado")]
    [SerializeField] private State state = State.Patrol;

    [Header("Movimiento")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 3.5f;

    [Header("Patrulla (puntos)")]
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField] private float arriveDistance = 0.1f;
    [SerializeField] private bool startGoingToB = true;

    [Header("Detección Player")]
    [SerializeField] private Transform player;
    [SerializeField] private float detectionRadius = 5f;
    [SerializeField] private float loseRadius = 6.5f;

    [Header("Referencias")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;

    private Transform currentTarget;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (animator == null) animator = GetComponent<Animator>();

        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        currentTarget = startGoingToB ? pointB : pointA;
    }

    private void FixedUpdate()
    {
        if (player != null)
        {
            float d = Vector2.Distance(transform.position, player.position);

            if (state == State.Patrol && d <= detectionRadius)
                state = State.Chase;

            if (state == State.Chase && d >= loseRadius)
                state = State.Patrol;
        }

        if (state == State.Chase && player != null)
        {
            MoveTowards(player.position, chaseSpeed);
        }
        else
        {
            Patrol();
        }
    }

    private void Patrol()
    {
        if (pointA == null || pointB == null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (currentTarget == null)
            currentTarget = pointA;

        float dist = Vector2.Distance(transform.position, currentTarget.position);
        if (dist <= arriveDistance)
        {
            currentTarget = (currentTarget == pointA) ? pointB : pointA;
        }

        MoveTowards(currentTarget.position, patrolSpeed);
    }

    private void MoveTowards(Vector3 targetPos, float speed)
    {
        float dir = Mathf.Sign(targetPos.x - transform.position.x);

        rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y);

        // Flip sprite
        if (spriteRenderer != null)
        {
            if (dir > 0.01f) spriteRenderer.flipX = false;
            else if (dir < -0.01f) spriteRenderer.flipX = true;
        }

        // Anim
        if (animator != null)
            animator.SetFloat("Horizontal", Mathf.Abs(rb.linearVelocity.x));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.DrawWireSphere(transform.position, loseRadius);

        if (pointA != null) Gizmos.DrawSphere(pointA.position, 0.08f);
        if (pointB != null) Gizmos.DrawSphere(pointB.position, 0.08f);
    }
}
