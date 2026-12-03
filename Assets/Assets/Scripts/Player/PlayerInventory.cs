using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    private HashSet<string> objetosRecogidos = new HashSet<string>();

    public void AñadirObjeto(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            // Debug.LogWarning($"[PlayerInventory] Se intentó añadir un id vacío en {name}. Ignorado.");
            return;
        }

        if (!objetosRecogidos.Contains(id))
        {
            objetosRecogidos.Add(id);
            // Debug.Log("Objeto añadido: " + id);
        }
    }

    public bool TieneObjeto(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return false;
        }

        return objetosRecogidos.Contains(id);
    }

    public string Debug_ListaObjetos()
    {
        return string.Join(", ", objetosRecogidos);
    }
}
