using UnityEngine;

//Movimiento entre 2 puntos necesitaremos 2 GameObjects  vacios para las referencias
public class PlataformaMove : MonoBehaviour
{
    [Header("Puntos(vacios en escena)")]
    public Transform pointA;
    public Transform pointB;

    [Header("Movimiento")]
    public float travelTime = 2.0f; //tiempo de A a B
    public float waitTime = 0.25f; //pausa en los extremos
    public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    Rigidbody2D rb;
    float t;
    bool goingToB = true;
    float waitTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if(!rb) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    private void FixedUpdate()
    {
        if (!pointA || !pointB) return;

        //Pausa en extremos
        if(waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        t += Time.fixedDeltaTime / Mathf.Max(0.0001f, travelTime);
        float easedT = ease.Evaluate(Mathf.Clamp01(t));

        //Segun el valor de la booleana from y to adquieren un valor de inicio de recorrido
        //o fin de recorrido, lo que permite invertir el movimiento y hacerlo ciclico.
        //El valor se cambia en la linea 60.

        Vector2 from = goingToB ? pointA.position : pointB.position;
        Vector2 to = goingToB ? pointB.position : pointA.position;

        Vector2 target = Vector2.Lerp(from, to, easedT); //Mueve la plataforma
        rb.MovePosition(target);

        if(t>= 1f)
        {
            t = 0f;
            goingToB = !goingToB; //Invierte el valor de la booleana
            waitTimer = waitTime;
        }
    }

    //El siguiente metodo no influye en el movimiento, simplemente dibuja
    //la trayectoria en el editor (escena), o sea, nos faicilita ver el recorrido
    //de la plataforma, pero para ello tiene que estar seleccionada

    private void OnDrawGizmosSelected()
    {
        if (!pointA || !
            pointB) return;
        Gizmos.DrawLine(pointA.position, pointB.position);
        Gizmos.DrawSphere(pointA.position, 0.08f);
        Gizmos.DrawSphere(pointB.position, 0.08f);
    }
}
