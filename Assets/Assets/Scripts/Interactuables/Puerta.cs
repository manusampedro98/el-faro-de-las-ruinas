using UnityEngine;

public class Puerta : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private string idNecesario;

    public bool TryOpen(PlayerInventory inventory)
    {
        if (inventory == null)
        {
            // Debug.LogWarning($"[Puerta] No hay inventario para intentar abrir {name}.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(idNecesario))
        {
            // Debug.LogWarning($"[Puerta] idNecesario vacío en: {name}. No se abrirá por seguridad.");
            return false;
        }

        if (inventory.TieneObjeto(idNecesario))
        {
            // Debug.Log("Puerta abierta");
            Destroy(gameObject);
            return true;
        }

        // Debug.Log("Necesitas: " + idNecesario + " | Inventario: " + inventory.Debug_ListaObjetos());
        return false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerInventory inventory))
        {
            if (TryOpen(inventory))
            {
                return;
            }

            if (inventory.TieneObjeto(idNecesario))
            {
                // Debug.Log("Puerta abierta");
                Destroy(gameObject);
            }
            else
            {
                // Debug.Log("Necesitas: " + idNecesario);
            }
        }
    }
}
