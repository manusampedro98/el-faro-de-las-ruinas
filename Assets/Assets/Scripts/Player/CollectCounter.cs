using UnityEngine;

public class CollectCounter : MonoBehaviour
{
    [SerializeField] private int objetivo = 5;
    [SerializeField] private int recogidos = 0;

    [SerializeField] private LayerMask collectibleLayer;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if ((collectibleLayer.value & (1 << other.gameObject.layer)) > 0)
        {
            recogidos++;
            Destroy(other.gameObject);

            Debug.Log("Recogidos: " + recogidos);

            if (recogidos >= objetivo)
            {
                Debug.Log("Objetivo alcanzado!");

            }
        }
    }
}

