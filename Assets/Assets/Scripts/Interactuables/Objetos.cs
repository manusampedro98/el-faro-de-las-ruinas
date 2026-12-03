using UnityEngine;

public class Objetos : MonoBehaviour
{
    public void Interactuar()
    {
        Debug.Log($" Interactuable destruido: {name}");
        Destroy(gameObject);
    }
}
