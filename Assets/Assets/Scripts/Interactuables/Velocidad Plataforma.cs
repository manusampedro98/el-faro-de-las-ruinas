using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class VelocidadPlataforma : MonoBehaviour
{
    public Vector2 Velocity { get; private set; }
    Rigidbody2D rb;
    Vector2 lastPos;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        lastPos = rb.position;
    }

    private void FixedUpdate()
    {
        Velocity = (rb.position - lastPos) / Time.fixedDeltaTime;
        lastPos = rb.position;
    }
}
